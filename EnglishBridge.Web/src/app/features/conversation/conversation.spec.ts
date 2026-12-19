import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { ConversationDto, ConversationOptionsDto } from '../../core/api/conversation-models';
import { FakeRecognitionPlatform, provideFakeRecognition } from '../../core/audio/recognition-testing';
import { SPEECH_PLATFORM } from '../../core/audio/speech-platform';
import { FakeSpeechPlatform } from '../../core/audio/speech-testing';
import { ConversationModule } from './conversation-module';

const ok = <T>(data: T) => ({ success: true, error_code: null, error: null, message: null, data });

const OPTIONS: ConversationOptionsDto = {
  available: true,
  remaining_today: 60,
  level: 'a2',
  max_turns: 20,
  max_message_length: 500,
  scenarios: [
    { id: 'a1-1', level: 'a1', title: 'Se présenter', situation: 'Un voisin.' },
    { id: 'a2-1', level: 'a2', title: 'Demander son chemin', situation: 'Tu cherches la gare.' },
    { id: 'a2-2', level: 'a2', title: 'Réserver une chambre', situation: 'Tu appelles un hôtel.' },
  ],
};

const CONVERSATION: ConversationDto = {
  id: 'c1',
  scenario: OPTIONS.scenarios[1],
  level: 'a2',
  started_at: '2026-12-19T10:00:00Z',
  ended: false,
  learner_turns: 0,
  max_turns: 20,
  remaining_today: 60,
  messages: [{ speaker: 'assistant', text: 'You look a bit lost. Can I help you?', corrections: [], at: '2026-12-19T10:00:00Z' }],
};

describe('Conversations', () => {
  let http: HttpTestingController;
  let harness: RouterTestingHarness;
  let root: HTMLElement;
  let speech: FakeSpeechPlatform;
  let recognition: FakeRecognitionPlatform;

  beforeEach(async () => {
    speech = new FakeSpeechPlatform();
    recognition = new FakeRecognitionPlatform();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'parler', loadChildren: () => ConversationModule }]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: SPEECH_PLATFORM, useValue: speech },
        provideFakeRecognition(recognition),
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

  const all = (selector: string) => Array.from(root.querySelectorAll(selector)).map((e) => e.textContent?.replace(/\s+/g, ' ').trim());
  const button = (label: string) =>
    Array.from(root.querySelectorAll<HTMLButtonElement>('button')).find((b) => (b.textContent?.trim() ?? b.getAttribute('aria-label')).startsWith(label) || b.getAttribute('aria-label') === label)!;
  async function type(value: string): Promise<void> {
    const field = root.querySelector<HTMLTextAreaElement>('textarea')!;
    field.value = value;
    field.dispatchEvent(new Event('input'));
    await harness.fixture.whenStable();
  }

  it('liste les situations du niveau travaillé, puis démarre une conversation', async () => {
    await go('/parler');
    http.expectOne('/api/conversations/options').flush(ok(OPTIONS));
    await flush('/api/conversations', [
      { id: 'old', scenario_id: 'a1-1', title: 'Se présenter', level: 'a1', updated_at: '2026-12-18T10:00:00Z', ended: true, learner_turns: 4, correction_count: 2 },
    ]);

    expect(all('.scenario__title')).toEqual(['Demander son chemin', 'Réserver une chambre']);
    expect(all('.entry__meta')[0]).toContain('4 répliques · 2 erreurs');
    button('A1').click();
    await harness.fixture.whenStable();
    expect(all('.scenario__title')).toEqual(['Se présenter']);

    button('Se présenter').click();
    const start = http.expectOne('/api/conversations');
    expect(start.request.method).toBe('POST');
    expect(start.request.body).toEqual({ scenario_id: 'a1-1' });
    start.flush(ok({ ...CONVERSATION, id: 'c9' }));
    await harness.fixture.whenStable();
    http.expectOne('/api/conversations/c9');
  });

  it('envoie une réplique dictée, affiche la réponse et les corrections', async () => {
    await go('/parler/c1');
    await flush('/api/conversations/c1', CONVERSATION);

    expect(all('.bubble__text')).toEqual(['You look a bit lost. Can I help you?']);
    root.querySelector<HTMLButtonElement>('.listen__button')!.click();
    expect(speech.spoken.at(-1)?.text).toBe('You look a bit lost. Can I help you?');

    button('Dicter').click();
    await harness.fixture.whenStable();
    recognition.say('where is the station');
    await harness.fixture.whenStable();
    expect(root.querySelector('textarea')!.value).toBe('where is the station');
    await type('Yes, where is the station please, I search it');

    button('Envoyer').click();
    await harness.fixture.whenStable();
    expect(root.textContent).toContain('L’IA écrit…');
    const send = http.expectOne('/api/conversations/c1/messages');
    expect(send.request.body).toEqual({ text: 'Yes, where is the station please, I search it' });
    send.flush(
      ok({
        ...CONVERSATION,
        learner_turns: 1,
        remaining_today: 59,
        messages: [
          ...CONVERSATION.messages,
          {
            speaker: 'learner',
            text: 'Yes, where is the station please, I search it',
            corrections: [{ original: 'I search it', correction: "I'm looking for it", explanation: '« look for » = chercher.' }],
            at: '2026-12-19T10:01:00Z',
          },
          { speaker: 'assistant', text: 'Go straight on, it is on your left.', corrections: [], at: '2026-12-19T10:01:02Z' },
        ],
      }),
    );
    await harness.fixture.whenStable();

    expect(all('.bubble__text').length).toBe(3);
    expect(all('.fix__change')[0]).toContain('I search it');
    expect(all('.fix__change')[0]).toContain("I'm looking for it");
    expect(all('.fix__why')).toEqual(['« look for » = chercher.']);
    expect(all('.head__turns')).toEqual(['1 / 20']);
    expect(root.querySelector('textarea')!.value).toBe('');
  });

  it('garde la réplique si l’IA ne répond pas, et montre la fin de conversation', async () => {
    await go('/parler/c1');
    await flush('/api/conversations/c1', CONVERSATION);
    await type('Hello');

    button('Envoyer').click();
    http.expectOne('/api/conversations/c1/messages').flush({ success: false, error_code: 'conversation.reply_failed', error: null, message: null, data: null });
    await harness.fixture.whenStable();
    expect(root.textContent).toContain("L'IA n'a pas pu répondre");
    expect(root.querySelector('textarea')!.value).toBe('Hello');

    button('Terminer').click();
    await flush('/api/conversations/c1/end', { ...CONVERSATION, ended: true });
    expect(root.textContent).toContain('Conversation terminée');
    expect(root.querySelector('textarea')).toBeNull();
  });
});
