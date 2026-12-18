import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { SPEECH_PLATFORM } from '../../core/audio/speech-platform';
import { FakeSpeechPlatform } from '../../core/audio/speech-testing';
import { PracticeCardDto, PracticeOptionsDto } from '../../core/api/practice-models';
import { Skill } from '../../core/api/study-models';
import { PracticeModule } from './practice-module';
import { PracticePage } from './practice-page';

const ok = <T>(data: T) => ({ success: true, error_code: null, error: null, message: null, data });

const OPTIONS: PracticeOptionsDto = {
  themes: [{ theme_id: 't1', theme_name: 'Nourriture', domain_name: 'Quotidien', level: 'a1', items: 12 }],
  levels: [{ level: 'a1', items: 12 }],
  mistakes: 3,
};

function entry(id: string, english: string, skill: Skill = 'recognize', reps = 2): PracticeCardDto {
  return {
    item: { id: `i-${id}`, theme_id: 't1', theme_name: 'Nourriture', level: 'a1', type: 'word', english, french: `fr ${english}`, phonetic: null, human_audio_url: null, examples: [] },
    card: { id, skill, state: 'review', reps, intervals: [{ rating: 'again', seconds: 60 }, { rating: 'hard', seconds: 86400 }, { rating: 'good', seconds: 172800 }, { rating: 'easy', seconds: 432000 }] },
  };
}

describe('PracticePage', () => {
  let http: HttpTestingController;
  let harness: RouterTestingHarness;
  let root: HTMLElement;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      imports: [PracticeModule],
      providers: [
        provideRouter([{ path: 'reviser', component: PracticePage }]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: SPEECH_PLATFORM, useValue: new FakeSpeechPlatform() },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    harness = await RouterTestingHarness.create();
  });

  afterEach(() => http.verify());

  async function go(url: string): Promise<void> {
    await harness.navigateByUrl(url);
    root = harness.routeNativeElement!;
  }

  async function flush(url: string, data: unknown): Promise<void> {
    http.expectOne(url).flush(ok(data));
    await harness.fixture.whenStable();
  }

  const text = (selector: string) => root.querySelector(selector)?.textContent?.trim() ?? '';
  const button = (label: string) =>
    Array.from(root.querySelectorAll<HTMLButtonElement>('button')).find((b) => b.textContent?.trim().startsWith(label))!;
  const key = async (k: string) => {
    document.dispatchEvent(new KeyboardEvent('keydown', { key: k, bubbles: true, cancelable: true }));
    await harness.fixture.whenStable();
  };

  it('propose les erreurs, les niveaux et les thèmes commencés', async () => {
    await go('/reviser');
    await flush('/api/practice/options', OPTIONS);

    expect(text('.mistakes__count')).toBe('3 cartes à reprendre');
    expect(root.querySelector('.mistakes')?.getAttribute('href')).toBe('/reviser?scope=mistakes');
    expect(root.querySelector('.level')?.getAttribute('href')).toBe('/reviser?scope=level&level=a1');
    expect(text('.level__name')).toBe('Débutant');
    expect(root.querySelector('.theme')?.getAttribute('href')).toBe('/reviser?scope=theme&theme=t1&level=a1');
    expect(text('.theme__meta')).toBe('Quotidien · 12 éléments');
  });

  it('sans rien de commencé, renvoie vers la session ; sans erreur, le choix est inactif', async () => {
    await go('/reviser');
    await flush('/api/practice/options', { themes: [], levels: [], mistakes: 0 });
    expect(root.querySelector('a[href="/session"]')).not.toBeNull();

    await go('/reviser?refresh=1');
    await flush('/api/practice/options', { ...OPTIONS, mistakes: 0 });
    expect(root.querySelector('.mistakes')?.tagName).toBe('P');
    expect(text('.mistakes__count')).toBe('Aucune erreur à reprendre');
  });

  it('enchaîne les cartes d’un thème, note hors session du jour, puis donne le bilan', async () => {
    await go('/reviser?scope=theme&theme=t1&level=a1');
    const start = http.expectOne('/api/practice/sessions');
    expect(start.request.body).toEqual({ scope: 'theme', theme_id: 't1', level: 'a1' });
    start.flush(ok({ cards: [entry('c1', 'bread'), entry('c2', 'salt')] }));
    await harness.fixture.whenStable();

    expect(text('.practice__title')).toBe('Nourriture · A1');
    expect(text('.practice__count')).toBe('1 / 2');
    expect(text('.card__word')).toBe('bread');

    await key('Enter');
    await key('1');
    const first = http.expectOne('/api/practice/cards/c1/answer');
    expect(first.request.body).toEqual(expect.objectContaining({ rating: 'again', reps: 2 }));
    first.flush(ok({ state: 'relearning', due: '2026-03-10T10:01:00Z' }));
    await harness.fixture.whenStable();

    expect(text('.practice__count')).toBe('2 / 2');
    expect(text('.card__word')).toBe('salt');
    await key('Enter');
    await key('3');
    await flush('/api/practice/cards/c2/answer', { state: 'review', due: '2026-03-12T10:00:00Z' });

    const stats = Array.from(root.querySelectorAll('app-stat-card')).map((c) => c.textContent?.replace(/\s+/g, ' ').trim());
    expect(stats).toEqual([expect.stringContaining('2'), expect.stringContaining('50 %')]);

    button('Recommencer').click();
    await flush('/api/practice/sessions', { cards: [] });
    expect(root.textContent).toContain("Rien à réviser ici pour l'instant");
  });

  it('une carte déjà notée ailleurs (409) passe simplement à la suivante', async () => {
    await go('/reviser?scope=mistakes');
    await flush('/api/practice/sessions', { cards: [entry('c1', 'bread', 'produce'), entry('c2', 'salt')] });

    button('Je ne sais pas').click();
    await harness.fixture.whenStable();
    await key('Enter');
    http.expectOne('/api/practice/cards/c1/answer').flush(
      { success: false, error_code: 'study.card_not_due' },
      { status: 409, statusText: 'Conflict' },
    );
    await harness.fixture.whenStable();

    expect(text('.practice__title')).toBe('Mes erreurs récentes');
    expect(text('.card__word')).toBe('salt');
  });
});
