import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { PracticeCardDto, PracticeOptionsDto } from '../../core/api/practice-models';
import { SPEECH_PLATFORM } from '../../core/audio/speech-platform';
import { FakeSpeechPlatform } from '../../core/audio/speech-testing';
import { PracticeModule } from './practice-module';

const ok = <T>(data: T) => ({ success: true, error_code: null, error: null, message: null, data });

const OPTIONS: PracticeOptionsDto = {
  themes: [{ theme_id: 't1', theme_name: 'Nourriture', domain_name: 'Quotidien', level: 'a1', items: 2 }],
  levels: [{ level: 'a1', items: 2 }],
  mistakes: 0,
};

function entry(id: string, english: string, french: string, example = false, itemId = `i-${id}`): PracticeCardDto {
  return {
    item: {
      id: itemId, theme_id: 't1', theme_name: 'Nourriture', level: 'a1', type: 'word', english, french, phonetic: null, human_audio_url: null,
      examples: example ? [{ english: `I like ${english}.`, french: `J'aime ${french}.` }] : [],
    },
    card: { id, skill: 'recognize', state: 'review', reps: 2, intervals: [] },
  };
}

describe('AudioPage', () => {
  let http: HttpTestingController;
  let harness: RouterTestingHarness;
  let platform: FakeSpeechPlatform;
  let root: HTMLElement;

  beforeEach(async () => {
    localStorage.clear();
    platform = new FakeSpeechPlatform([{ name: 'Daniel', lang: 'en-GB' }, { name: 'Thomas', lang: 'fr-FR' }]);
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'reviser', loadChildren: () => PracticeModule }]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: SPEECH_PLATFORM, useValue: platform },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    harness = await RouterTestingHarness.create();
  });

  afterEach(() => {
    vi.useRealTimers();
    http.verify();
  });

  async function go(url: string): Promise<void> {
    await harness.navigateByUrl(url);
    root = harness.routeNativeElement!;
  }

  const stable = () => harness.fixture.whenStable();
  const text = (selector: string) => root.querySelector(selector)?.textContent?.trim() ?? '';
  const said = () => platform.spoken.map((u) => u.text);
  /** Avec les minuteries simulées : laisse les promesses avancer, puis redessine. */
  async function settle(): Promise<void> {
    await vi.advanceTimersByTimeAsync(0);
    harness.fixture.detectChanges();
  }
  async function endSpeech(): Promise<void> {
    platform.endSpeech();
    await settle();
  }

  it('reprend les choix de « Réviser », menant au mode audio', async () => {
    await go('/reviser/audio');
    http.expectOne('/api/practice/options').flush(ok(OPTIONS));
    await stable();

    expect(text('h1')).toBe('Mode audio');
    expect(root.querySelector('.level')?.getAttribute('href')).toBe('/reviser/audio?scope=level&level=a1');
    expect(root.querySelector('.audio')).toBeNull();
  });

  it('pose la question en français, laisse le temps de répondre, puis donne la réponse et l’exemple', async () => {
    await go('/reviser/audio?scope=level&level=a1');
    http.expectOne('/api/practice/sessions').flush(ok({ cards: [entry('c1', 'apple', 'pomme', true), entry('c2', 'apple', 'pomme', true, 'i-c1'), entry('c3', 'bread', 'pain')] }));
    await stable();
    expect(text('.audio__count')).toBe('1 / 2');
    expect(text('.player__prompt')).toBe('pomme');
    vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] });

    root.querySelector<HTMLButtonElement>('.controls__play')!.click();
    await settle();
    expect(said()).toEqual(['pomme']);
    expect(platform.spoken[0].lang).toBe('fr-FR');

    await endSpeech();
    expect(text('.player__wait')).toBe('À toi…');
    expect(root.querySelector('.player__answer')).toBeNull();

    await vi.advanceTimersByTimeAsync(5000);
    await settle();
    expect(said().at(-1)).toBe('apple');
    expect(text('.player__answer')).toBe('apple');

    await endSpeech();
    await vi.advanceTimersByTimeAsync(700);
    expect(platform.spoken.at(-1)?.rate).toBeLessThan(1);
    await endSpeech();
    await vi.advanceTimersByTimeAsync(700);
    await settle();
    expect(said().at(-1)).toBe('I like apple.');
    expect(text('.player__example')).toBe('I like apple.');

    await endSpeech();
    await vi.advanceTimersByTimeAsync(1500);
    await settle();
    expect(text('.audio__count')).toBe('2 / 2');
    expect(said().at(-1)).toBe('pain');
  });

  it('pause, élément suivant et réglages gardés', async () => {
    await go('/reviser/audio?scope=level&level=a1');
    http.expectOne('/api/practice/sessions').flush(ok({ cards: [entry('c1', 'apple', 'pomme'), entry('c2', 'bread', 'pain')] }));
    await stable();

    const pressed = (label: string) => Array.from(root.querySelectorAll<HTMLButtonElement>('.settings button')).find((b) => b.textContent?.trim() === label)!;
    pressed('EN → FR').click();
    pressed('8 s').click();
    await stable();
    expect(text('.player__kicker')).toBe('Que veut dire…');
    expect(text('.player__prompt')).toBe('apple');
    expect(JSON.parse(localStorage.getItem('eb_audio_mode')!)).toEqual({ direction: 'en-fr', pause: 8 });

    root.querySelector<HTMLButtonElement>('.controls__play')!.click();
    await stable();
    expect(said()).toEqual(['apple']);
    expect(root.querySelector('.controls__play')?.getAttribute('aria-label')).toBe('Arrêter');

    root.querySelector<HTMLButtonElement>('[aria-label="Élément suivant"]')!.click();
    await stable();
    expect(text('.player__prompt')).toBe('bread');
    expect(said().at(-1)).toBe('bread');

    root.querySelector<HTMLButtonElement>('.controls__play')!.click();
    await stable();
    expect(root.querySelector('.controls__play')?.getAttribute('aria-label')).toBe('Écouter');
    expect(platform.cancelled).toBeGreaterThan(0);
  });

  it('rien de vu : invite à faire d’autres choix', async () => {
    await go('/reviser/audio?scope=mistakes');
    http.expectOne('/api/practice/sessions').flush(ok({ cards: [] }));
    await stable();

    expect(root.querySelector('app-empty-state')?.textContent).toContain('Rien à écouter');
  });
});
