import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { SPEECH_PLATFORM } from '../../core/audio/speech-platform';
import { FakeSpeechPlatform } from '../../core/audio/speech-testing';
import { StudyCountsDto, StudyItemDto, StudySessionDto, StudyStepDto } from '../../core/api/study-models';
import { formatInterval } from './format-interval';
import { StudyModule } from './study-module';
import { StudyPage } from './study-page';

const ok = <T>(data: T) => ({ success: true, error_code: null, error: null, message: null, data });

const ITEM: StudyItemDto = {
  id: 'i1',
  theme_id: 't1',
  theme_name: 'Nourriture',
  level: 'a1',
  type: 'expression',
  english: "I'm hungry",
  french: "J'ai faim",
  phonetic: '/aɪm ˈhʌŋɡri/',
  human_audio_url: null,
  examples: [{ english: "I'm hungry, let's eat.", french: "J'ai faim, mangeons." }],
};

const INTERVALS = [
  { rating: 'again', seconds: 60 },
  { rating: 'hard', seconds: 330 },
  { rating: 'good', seconds: 600 },
  { rating: 'easy', seconds: 8 * 86400 },
] as const;

const COUNTS: StudyCountsDto = { due: 1, new_remaining: 1, reviewed: 0, correct: 0, new_seen: 0 };

function session(step: StudyStepDto, counts: Partial<StudyCountsDto> = {}): StudySessionDto {
  return { counts: { ...COUNTS, ...counts }, step };
}

const present = (): StudyStepDto => ({ kind: 'present', item: ITEM, card: null, lesson: null });
const card = (skill: 'recognize' | 'produce', reps = 0): StudyStepDto => ({
  kind: 'card',
  item: ITEM,
  card: { id: `c-${skill}`, skill, state: 'learning', reps, intervals: [...INTERVALS] },
  lesson: null,
});

describe('StudyPage', () => {
  let http: HttpTestingController;
  let harness: RouterTestingHarness;
  let root: HTMLElement;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      imports: [StudyModule],
      providers: [
        provideRouter([{ path: 'session', component: StudyPage }]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: SPEECH_PLATFORM, useValue: new FakeSpeechPlatform() },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    harness = await RouterTestingHarness.create();
  });

  afterEach(() => http.verify());

  async function open(first: StudySessionDto): Promise<void> {
    await harness.navigateByUrl('/session');
    await respond(http.expectOne((r) => r.url === '/api/study/session'), first);
    root = harness.routeNativeElement!;
  }

  async function respond(request: TestRequest, body: StudySessionDto): Promise<void> {
    request.flush(ok(body));
    await harness.fixture.whenStable();
  }

  const text = (selector: string) => root.querySelector(selector)?.textContent?.trim() ?? '';
  const button = (label: string) =>
    Array.from(root.querySelectorAll<HTMLButtonElement>('button')).find((b) => b.textContent?.trim().startsWith(label))!;
  const key = async (k: string) => {
    document.dispatchEvent(new KeyboardEvent('keydown', { key: k, bubbles: true, cancelable: true }));
    await harness.fixture.whenStable();
  };

  it('présente un élément nouveau, puis l’envoie comme vu', async () => {
    await open(session(present()));

    expect(text('.card__word')).toBe("I'm hungry");
    expect(text('.card__meaning')).toBe("J'ai faim");
    expect(root.querySelectorAll('.card__example')).toHaveLength(1);

    button('Continuer').click();
    const request = http.expectOne((r) => r.url === '/api/study/items/i1/seen');
    expect(request.request.method).toBe('POST');
    await respond(request, session(card('recognize')));
    expect(text('.card__kicker')).toBe('Que veut dire…');
  });

  it('carte reconnaître : réponse cachée, Entrée la montre, puis les notes avec leur intervalle', async () => {
    await open(session(card('recognize', 3)));

    expect(root.querySelector('.card__meaning')).toBeNull();
    await key('Enter');
    expect(text('.card__meaning')).toBe("J'ai faim");
    expect(Array.from(root.querySelectorAll('.ratings__button')).map((b) => `${b.querySelector('.ratings__label')?.textContent} ${b.querySelector('.ratings__interval')?.textContent}`)).toEqual([
      'À revoir 1 min',
      'Difficile 6 min',
      'Bien 10 min',
      'Facile 8 j',
    ]);

    await key('3');
    const request = http.expectOne((r) => r.url === '/api/study/cards/c-recognize/answer');
    expect(request.request.body).toEqual(expect.objectContaining({ rating: 'good', reps: 3 }));
    await respond(request, session({ kind: 'done', item: null, card: null, lesson: null }, { reviewed: 4, correct: 3, new_seen: 1 }));

    expect(text('h2')).toBe('Session terminée');
    expect(text('.summary__stats li:last-child .stat__value')).toBe('75 %');
  });

  it('carte produire juste : Bien par défaut avec Entrée', async () => {
    await open(session(card('produce')));

    const input = root.querySelector<HTMLInputElement>('#produce-answer')!;
    input.value = 'i am hungry';
    input.dispatchEvent(new Event('input'));
    button('Vérifier').click();
    const check = http.expectOne('/api/study/cards/c-produce/check');
    expect(check.request.body).toEqual({ answer: 'i am hungry' });
    check.flush(ok({ correct: true, expected: "I'm hungry" }));
    await harness.fixture.whenStable();

    expect(text('.card__verdict')).toContain('Bonne réponse');
    expect(Array.from(root.querySelectorAll('.ratings__button')).map((b) => b.getAttribute('data-rating'))).toEqual(['hard', 'good', 'easy']);
    await key('Enter');
    expect(http.expectOne((r) => r.url === '/api/study/cards/c-produce/answer').request.body.rating).toBe('good');
  });

  it('carte produire fausse : la bonne réponse, À revoir, ou « J’avais bon » qui note Difficile', async () => {
    await open(session(card('produce')));

    const input = root.querySelector<HTMLInputElement>('#produce-answer')!;
    input.value = 'I was hungry';
    input.dispatchEvent(new Event('input'));
    button('Vérifier').click();
    http.expectOne('/api/study/cards/c-produce/check').flush(ok({ correct: false, expected: "I'm hungry" }));
    await harness.fixture.whenStable();

    expect(text('.card__verdict')).toContain('La bonne réponse');
    expect(text('.card__given')).toBe('I was hungry');
    expect(Array.from(root.querySelectorAll('.ratings__button')).map((b) => b.getAttribute('data-rating'))).toEqual(['again']);

    button("J'avais bon").click();
    expect(http.expectOne((r) => r.url === '/api/study/cards/c-produce/answer').request.body.rating).toBe('hard');
  });

  it('« Je ne sais pas » montre la réponse sans la vérifier', async () => {
    await open(session(card('produce')));

    button('Je ne sais pas').click();
    await harness.fixture.whenStable();

    expect(text('.card__word')).toBe("I'm hungry");
    expect(root.querySelector('.card__secondary')).toBeNull();
  });

  it('carte déjà notée ailleurs (409) : recharge simplement l’étape suivante', async () => {
    await open(session(card('recognize')));

    await key('Enter');
    await key('1');
    http
      .expectOne((r) => r.url === '/api/study/cards/c-recognize/answer')
      .flush({ success: false, error_code: 'study.card_not_due' }, { status: 409, statusText: 'Conflict' });
    await harness.fixture.whenStable();
    await respond(http.expectOne((r) => r.url === '/api/study/session'), session(present()));

    expect(text('.card__kicker')).toContain('Nouveau');
  });

  it('rien à faire aujourd’hui : invite à choisir un thème', async () => {
    await open(session({ kind: 'done', item: null, card: null, lesson: null }, { due: 0, new_remaining: 0 }));

    expect(text('h2')).toBe("Rien à réviser aujourd'hui");
  });
});

describe('formatInterval', () => {
  it('donne une durée courte et lisible', () => {
    expect([60, 330, 600, 3 * 3600, 86400, 12 * 86400, 70 * 86400, 400 * 86400, 1000 * 86400].map(formatInterval)).toEqual([
      '1 min',
      '6 min',
      '10 min',
      '3 h',
      '1 j',
      '12 j',
      '2 mois',
      '1,1 an',
      '2,7 ans',
    ]);
  });
});
