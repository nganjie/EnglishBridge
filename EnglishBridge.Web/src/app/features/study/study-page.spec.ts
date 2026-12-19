import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { FakeRecognitionPlatform, provideFakeRecognition } from '../../core/audio/recognition-testing';
import { SPEECH_PLATFORM } from '../../core/audio/speech-platform';
import { FakeSpeechPlatform } from '../../core/audio/speech-testing';
import { StudyCountsDto, StudyItemDto, StudySessionDto, StudyStepDto } from '../../core/api/study-models';
import { formatInterval } from '../../shared/ui/review-card/format-interval';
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
const card = (skill: 'recognize' | 'produce' | 'listen' | 'speak', reps = 0): StudyStepDto => ({
  kind: 'card',
  item: ITEM,
  card: { id: `c-${skill}`, skill, state: 'learning', reps, intervals: [...INTERVALS] },
  lesson: null,
});

describe('StudyPage', () => {
  let http: HttpTestingController;
  let harness: RouterTestingHarness;
  let root: HTMLElement;
  let platform: FakeSpeechPlatform;
  let recognition: FakeRecognitionPlatform;

  beforeEach(async () => {
    platform = new FakeSpeechPlatform();
    recognition = new FakeRecognitionPlatform();
    TestBed.configureTestingModule({
      imports: [StudyModule],
      providers: [
        provideRouter([{ path: 'session', component: StudyPage }]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: SPEECH_PLATFORM, useValue: platform },
        provideFakeRecognition(recognition),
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

  it('montre l’image de l’élément et son crédit quand il en a une', async () => {
    const url = 'https://upload.wikimedia.org/wikipedia/commons/a/a1/Apple.jpg';
    await open(session({ ...present(), item: { ...ITEM, image_url: url, image_credit: 'Jane Doe, CC BY-SA 4.0' } }));

    expect(root.querySelector('app-item-image img')?.getAttribute('src')).toBe(url);
    expect(text('figcaption')).toBe('Jane Doe, CC BY-SA 4.0');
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

  it('carte écouter : lit l’audio sans montrer le texte, puis corrige la réponse tapée', async () => {
    await open(session(card('listen')));

    expect(platform.spoken.map((u) => u.text)).toEqual(["I'm hungry"]);
    expect(root.textContent).not.toContain("I'm hungry");
    expect(root.textContent).not.toContain("J'ai faim");
    expect(root.querySelector('.listen__button')?.getAttribute('aria-label')).toBe('Écouter');

    const input = root.querySelector<HTMLInputElement>('#produce-answer')!;
    input.value = 'im hungry';
    input.dispatchEvent(new Event('input'));
    button('Vérifier').click();
    http.expectOne('/api/study/cards/c-listen/check').flush(ok({ correct: true, expected: "I'm hungry" }));
    await harness.fixture.whenStable();

    expect(text('.card__word')).toBe("I'm hungry");
    expect(text('.card__meaning')).toBe("J'ai faim");
    await key('Enter');
    expect(http.expectOne((r) => r.url === '/api/study/cards/c-listen/answer').request.body.rating).toBe('good');
  });

  it('carte écouter sans aucune voix sur l’appareil : posée comme une carte produire', async () => {
    platform.setVoices([]);
    await open(session(card('listen')));

    expect(text('.card__prompt')).toBe("J'ai faim");
    expect(platform.spoken).toHaveLength(0);
  });

  it('carte dire : écoute au micro, vérifie les transcriptions et propose Bien', async () => {
    await open(session(card('speak')));
    expect(text('.card__prompt')).toBe("I'm hungry");
    expect(text('.card__meaning')).toBe("J'ai faim");

    button('Parler').click();
    await harness.fixture.whenStable();
    expect(button('J’ai fini').getAttribute('aria-pressed')).toBe('true');
    recognition.say('I am hungry', "I'm hungry");
    await harness.fixture.whenStable();

    const check = http.expectOne('/api/study/cards/c-speak/check');
    expect(check.request.body).toEqual({ answer: 'I am hungry', alternatives: ["I'm hungry"] });
    check.flush(ok({ correct: true, expected: "I'm hungry" }));
    await harness.fixture.whenStable();

    expect(text('.card__verdict')).toBe('Compris');
    await key('Enter');
    expect(http.expectOne((r) => r.url === '/api/study/cards/c-speak/answer').request.body.rating).toBe('good');
  });

  it('carte dire : pas compris, montre ce qui a été entendu et permet de réessayer', async () => {
    await open(session(card('speak')));

    button('Parler').click();
    await harness.fixture.whenStable();
    recognition.say('time hungry');
    await harness.fixture.whenStable();
    http.expectOne('/api/study/cards/c-speak/check').flush(ok({ correct: false, expected: "I'm hungry" }));
    await harness.fixture.whenStable();

    expect(text('.card__given')).toBe('time hungry');
    button('Réessayer').click();
    await harness.fixture.whenStable();
    expect(button('Parler')).toBeTruthy();
  });

  it('carte dire sans reconnaissance vocale ou micro refusé : auto-évaluation', async () => {
    await open(session(card('speak')));
    button('Parler').click();
    await harness.fixture.whenStable();
    recognition.fail('not-allowed');
    await new Promise((resolve) => setTimeout(resolve));
    await harness.fixture.whenStable();

    expect(text('.card__error')).toContain('Le micro n’est pas autorisé');
    expect(text('.card__label')).toBe('Répète à voix haute, puis note-toi.');
    expect(root.querySelectorAll('app-rating-buttons button')).toHaveLength(3);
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

  it('présente un mini-cours avec ses exercices, puis le marque comme vu', async () => {
    const lesson: StudyStepDto = {
      kind: 'lesson',
      item: null,
      card: null,
      lesson: {
        lesson: {
          id: 'l1',
          theme_id: 't1',
          level: 'a1',
          title: 'Le verbe to be',
          summary_en: 'Use am, is, are.',
          summary_fr: 'Am, is, are.',
          explanation_en: 'Explanation.',
          explanation_fr: 'Explication.',
          examples: [],
          pitfalls: [],
          status: 'validated',
          source: 'manual',
          version: 1,
          updated_at: '2026-12-18T00:00:00Z',
        },
        exercises: [
          {
            exercise_id: 'e1',
            question: { index: 0, format: 'choice', source: 'exercise', prompt: 'She ___ a teacher.', hint: null, options: ['am', 'is', 'are'], exercise_type: 'multiple_choice', direction: null },
          },
        ],
      },
    };
    await open(session(lesson));

    expect(root.querySelector('app-lesson-preview')?.textContent).toContain('Le verbe to be');
    root.querySelectorAll<HTMLButtonElement>('.question__option')[1].click();
    await harness.fixture.whenStable();
    root.querySelector<HTMLButtonElement>('.question__submit')!.click();
    http.expectOne('/api/exercises/e1/check').flush(ok({ correct: true, expected: 'is', explanation: null }));
    await harness.fixture.whenStable();
    expect(text('.question__verdict')).toContain('Bonne réponse');

    root.querySelector<HTMLButtonElement>('.lesson__continue')!.click();
    const seen = http.expectOne((r) => r.url === '/api/study/lessons/l1/seen' && r.params.has('tz'));
    expect(seen.request.method).toBe('POST');
    await respond(seen, session(present()));
    expect(text('.card__word')).toBe("I'm hungry");
  });

  it('mini-quiz : une question à la fois corrigée aussitôt, puis le bilan', async () => {
    await open(session({ kind: 'quiz', item: null, card: null, lesson: null }));
    expect(text('.quiz__title')).toBe('Mini-quiz du jour');

    button('Commencer').click();
    http.expectOne((r) => r.url === '/api/study/quiz' && r.params.has('tz')).flush(
      ok({
        id: 'q1',
        kind: 'session_quiz',
        theme_id: null,
        theme_name: null,
        level: null,
        questions: [{ index: 0, format: 'typed', source: 'item_produce', prompt: "J'ai faim", hint: null, options: [], exercise_type: null, direction: null }],
        answers: [null],
        started_at: '2026-12-18T10:00:00Z',
        completed_at: null,
        score: null,
        passed: false,
        results: null,
      }),
    );
    await harness.fixture.whenStable();

    const input = root.querySelector('input')!;
    input.value = "I'm hungry";
    input.dispatchEvent(new Event('input'));
    await harness.fixture.whenStable();
    root.querySelector<HTMLButtonElement>('.question__submit')!.click();
    http.expectOne('/api/tests/q1/answers/0').flush(ok({ index: 0, result: { index: 0, answer: "I'm hungry", correct: true, expected: "I'm hungry", explanation: null } }));
    await harness.fixture.whenStable();
    expect(text('.question__verdict')).toContain('Bonne réponse');

    button('Voir le bilan').click();
    http.expectOne('/api/tests/q1/finish').flush(ok({ id: 'q1', score: 100, completed_at: '2026-12-18T10:01:00Z', questions: [], answers: [], passed: true }));
    await harness.fixture.whenStable();
    expect(text('.quiz__title')).toBe('Mini-quiz terminé');

    button('Continuer').click();
    await respond(
      http.expectOne((r) => r.url === '/api/study/session'),
      session({ kind: 'done', item: null, card: null, lesson: null }, { reviewed: 4, correct: 3 }),
    );
    expect(root.querySelector('app-session-summary')).not.toBeNull();
  });

  it('mini-quiz : « Passer » le clôt et renvoie la session', async () => {
    await open(session({ kind: 'quiz', item: null, card: null, lesson: null }));
    button('Passer').click();
    const skip = http.expectOne((r) => r.url === '/api/study/quiz/skip' && r.params.has('tz'));
    expect(skip.request.method).toBe('POST');
    await respond(skip, session({ kind: 'done', item: null, card: null, lesson: null }, { reviewed: 4 }));
    expect(root.querySelector('app-quiz-step')).toBeNull();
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
