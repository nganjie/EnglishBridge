import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { SPEECH_PLATFORM } from '../../core/audio/speech-platform';
import { FakeSpeechPlatform } from '../../core/audio/speech-testing';
import { DictationResultDto, WritingDto, WritingOptionsDto } from '../../core/api/writing-models';
import { WritingModule } from './writing-module';
import { WritingPage } from './writing-page';

const ok = <T>(data: T) => ({ success: true, error_code: null, error: null, message: null, data });

const OPTIONS: WritingOptionsDto = {
  available: true,
  remaining_today: 3,
  level: 'a2',
  prompts: [
    { id: 'a2-1', level: 'a2', title: 'Ton dernier week-end', instructions: 'Raconte ton week-end.', min_words: 40, max_words: 100 },
    { id: 'a2-2', level: 'a2', title: 'Un message à un ami', instructions: 'Invite un ami.', min_words: 40, max_words: 100 },
  ],
};

const TEXT = 'Yesterday I goed to the park with my friends and we play football all the afternoon.';

const WRITING: WritingDto = {
  id: 'w1',
  created_at: '2026-12-19T10:00:00Z',
  topic: 'Ton dernier week-end',
  text: TEXT,
  remaining_today: 2,
  correction: {
    corrected: 'Yesterday I went to the park with my friends and we played football all afternoon.',
    natural: 'Yesterday I went to the park with friends and we played football all afternoon.',
    mistakes: [{ original: 'goed', correction: 'went', category: 'grammar', explanation: '« go » est irrégulier.' }],
    feedback: 'Bon récit, attention au passé.',
    estimated_level: 'a2',
  },
};

describe('WritingPage', () => {
  let http: HttpTestingController;
  let harness: RouterTestingHarness;
  let root: HTMLElement;
  let speech: FakeSpeechPlatform;

  beforeEach(async () => {
    speech = new FakeSpeechPlatform();
    TestBed.configureTestingModule({
      imports: [WritingModule],
      providers: [
        provideRouter([{ path: 'ecrire', component: WritingPage }]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: SPEECH_PLATFORM, useValue: speech },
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

  const text = (selector: string) => root.querySelector(selector)?.textContent?.replace(/\s+/g, ' ').trim() ?? '';
  const button = (label: string) =>
    Array.from(root.querySelectorAll<HTMLButtonElement>('button')).find((b) => b.textContent?.trim().startsWith(label))!;
  async function type(selector: string, value: string): Promise<void> {
    const field = root.querySelector<HTMLInputElement | HTMLTextAreaElement>(selector)!;
    field.value = value;
    field.dispatchEvent(new Event('input'));
    await harness.fixture.whenStable();
  }

  it('dicte une phrase sans l’afficher, puis surligne les mots manqués', async () => {
    await go('/ecrire');
    await flush('/api/writing/dictation', {
      sentences: [
        { item_id: 'i1', example_index: 0, text: 'I would like a cup of tea.' },
        { item_id: 'i2', example_index: 1, text: 'Good morning.' },
      ],
    });

    expect(root.textContent).not.toContain('I would like');
    expect(text('.dictation__count')).toBe('1 / 2');
    root.querySelector<HTMLButtonElement>('.listen__button')!.click();
    expect(speech.spoken.at(-1)?.text).toBe('I would like a cup of tea.');

    await type('textarea', 'I like a cup of tea');
    button('Vérifier').click();
    const check = http.expectOne('/api/writing/dictation/check');
    expect(check.request.body).toEqual({ item_id: 'i1', example_index: 0, answer: 'I like a cup of tea' });
    const result: DictationResultDto = {
      correct: false,
      sentence: 'I would like a cup of tea.',
      translation: 'Je voudrais une tasse de thé.',
      expected: [
        { text: 'I', status: 'ok' },
        { text: 'would', status: 'missing' },
        { text: 'like', status: 'ok' },
      ],
      given: [
        { text: 'I', status: 'ok' },
        { text: 'like', status: 'ok' },
      ],
    };
    check.flush(ok(result));
    await harness.fixture.whenStable();

    expect(root.querySelector('[data-status="missing"]')?.textContent).toBe('would');
    expect(text('.result__translation')).toBe('Je voudrais une tasse de thé.');

    button('Suivante').click();
    await harness.fixture.whenStable();
    expect(text('.dictation__count')).toBe('2 / 2');
    await type('textarea', 'good morning');
    button('Vérifier').click();
    await flush('/api/writing/dictation/check', { ...result, correct: true, expected: [], given: [] });
    button('Suivante').click();
    await harness.fixture.whenStable();

    expect(root.textContent).toContain('Dictée terminée');
    expect(root.textContent).toContain('1 phrase juste sur 2');
  });

  it('sans mot vu, renvoie vers la session', async () => {
    await go('/ecrire');
    await flush('/api/writing/dictation', { sentences: [] });

    expect(root.querySelector('a[href="/session"]')).not.toBeNull();
  });

  it('fait corriger une rédaction, puis l’ajoute à l’historique', async () => {
    await go('/ecrire?onglet=redaction');
    http.expectOne('/api/writing/options').flush(ok(OPTIONS));
    await flush('/api/writing', []);

    expect(text('.form__instructions')).toBe('Raconte ton week-end.');
    expect(text('.form__quota')).toBe('3 corrections restantes aujourd’hui');
    expect(button('Corriger').disabled).toBe(true);

    await type('textarea', TEXT);
    expect(text('.form__field small')).toBe('16 mots (conseillé : 40 à 100)');
    button('Corriger').click();
    const submit = http.expectOne('/api/writing');
    expect(submit.request.method).toBe('POST');
    expect(submit.request.body).toEqual({ prompt_id: 'a2-1', topic: null, text: TEXT });
    submit.flush(ok(WRITING));
    await harness.fixture.whenStable();

    expect(text('.summary__text p')).toBe('Bon récit, attention au passé.');
    expect(root.querySelector('.mistake__fix del')?.textContent).toBe('goed');
    expect(root.querySelector('.mistake__fix ins')?.textContent).toBe('went');
    expect(text('.mistake__category')).toBe('Grammaire');
    expect(root.textContent).toContain('Plus naturel');

    button('Nouvelle rédaction').click();
    await harness.fixture.whenStable();
    expect(text('.form__quota')).toBe('2 corrections restantes aujourd’hui');
    expect(text('.entry__meta')).toContain('19 déc. 2026 · 16 mots · 1 erreur');

    root.querySelector<HTMLButtonElement>('.entry')!.click();
    await flush('/api/writing/w1', WRITING);
    expect(text('.summary__text h2')).toBe('Ton dernier week-end');
  });

  it('ouvre le sujet demandé par un défi de la semaine', async () => {
    await go('/ecrire?onglet=redaction&sujet=a2-2');
    http.expectOne('/api/writing/options').flush(ok(OPTIONS));
    await flush('/api/writing', []);

    expect(text('.form__instructions')).toBe('Invite un ami.');
  });

  it('sujet libre ; sans clé, la correction est désactivée', async () => {
    await go('/ecrire?onglet=redaction');
    http.expectOne('/api/writing/options').flush(ok({ ...OPTIONS, available: false }));
    await flush('/api/writing', []);

    expect(root.textContent).toContain('La correction n’est pas activée sur ce serveur.');
    const select = root.querySelector<HTMLSelectElement>('select')!;
    select.value = 'libre';
    select.dispatchEvent(new Event('change'));
    await harness.fixture.whenStable();
    await type('input[type="text"]', 'My job');
    await type('textarea', TEXT);

    expect(button('Corriger').disabled).toBe(true);
  });
});
