import { TestBed } from '@angular/core/testing';
import { AccentService } from './accent-service';
import { SPEECH_PLATFORM } from './speech-platform';
import { SLOW_RATE, SpeechService, pickVoice } from './speech-service';
import { FakeSpeechPlatform } from './speech-testing';

describe('SpeechService', () => {
  let platform: FakeSpeechPlatform;

  function create(voices?: Partial<SpeechSynthesisVoice>[]): SpeechService {
    localStorage.clear();
    platform = new FakeSpeechPlatform(voices);
    TestBed.configureTestingModule({ providers: [{ provide: SPEECH_PLATFORM, useValue: platform }] });
    return TestBed.inject(SpeechService);
  }

  it("lit avec la voix de l'accent choisi, à vitesse normale ou ralentie", () => {
    const speech = create([
      { name: 'Samantha', lang: 'en-US' },
      { name: 'Daniel', lang: 'en-GB' },
    ]);

    speech.play('a', 'mother');
    expect(platform.spoken[0].voice?.name).toBe('Daniel');
    expect(platform.spoken[0].rate).toBe(1);

    TestBed.inject(AccentService).set('en-US');
    speech.play('b', 'mother', { slow: true });
    expect(platform.spoken[1].voice?.name).toBe('Samantha');
    expect(platform.spoken[1].rate).toBe(SLOW_RATE);
  });

  it("signale la lecture en cours, puis l'efface à la fin", () => {
    const speech = create();

    speech.play('a', 'mother');
    expect(speech.playing()).toBe('a');

    platform.endSpeech();
    expect(speech.playing()).toBeNull();
  });

  it("coupe la lecture précédente, et s'arrête sur la même clé", () => {
    const speech = create();
    speech.play('a', 'mother');
    const first = platform.spoken[0];
    const cancelledBefore = platform.cancelled;

    speech.play('b', 'father');
    expect(platform.cancelled).toBe(cancelledBefore + 1);
    first.onend?.({} as SpeechSynthesisEvent);
    expect(speech.playing()).toBe('b');

    speech.play('b', 'father');
    expect(speech.playing()).toBeNull();
    expect(platform.spoken.length).toBe(2);
  });

  it("joue l'enregistrement humain en normal, la synthèse en ralenti", () => {
    const speech = create();
    const url = 'https://upload.wikimedia.org/x/En-uk-mother.ogg';

    speech.play('a', 'mother', { humanAudioUrl: url });
    expect(platform.audios[0].src).toBe(url);
    expect(platform.spoken.length).toBe(0);
    platform.audios[0].emit('ended');
    expect(speech.playing()).toBeNull();

    speech.play('a', 'mother', { humanAudioUrl: url, slow: true });
    expect(platform.audios.length).toBe(1);
    expect(platform.spoken[0].rate).toBe(SLOW_RATE);
  });

  it("passe à la synthèse si l'enregistrement échoue", () => {
    const speech = create();

    speech.play('a', 'mother', { humanAudioUrl: 'https://upload.wikimedia.org/x/missing.ogg' });
    platform.audios[0].emit('error');

    expect(platform.spoken[0].text).toBe('mother');
    expect(speech.playing()).toBe('a');
  });

  it('say : lit en français ou en anglais et dit si la lecture est allée au bout', async () => {
    const speech = create([
      { name: 'Daniel', lang: 'en-GB' },
      { name: 'Thomas', lang: 'fr-FR' },
    ]);

    const french = speech.say('pomme', { lang: 'fr' });
    expect(platform.spoken[0].voice?.name).toBe('Thomas');
    expect(platform.spoken[0].lang).toBe('fr-FR');
    platform.endSpeech();
    await expect(french).resolves.toBe(true);

    const english = speech.say('apple');
    expect(platform.spoken[1].voice?.name).toBe('Daniel');
    speech.stop();
    await expect(english).resolves.toBe(false);
    expect(speech.playing()).toBeNull();
  });

  it('say en français sans voix française : indique seulement la langue', () => {
    const speech = create([{ name: 'Daniel', lang: 'en-GB' }]);

    void speech.say('pomme', { lang: 'fr' });
    expect(platform.spoken[0].lang).toBe('fr-FR');
    expect(platform.spoken[0].voice).toBeUndefined();
  });

  it('indisponible sans voix anglaise, disponible quand les voix arrivent', () => {
    const speech = create([{ name: 'Thomas', lang: 'fr-FR' }]);
    expect(speech.available()).toBe(false);

    platform.setVoices([{ name: 'Karen', lang: 'en_AU' }]);
    expect(speech.available()).toBe(true);
  });
});

describe('pickVoice', () => {
  const voices = [
    { name: 'Daniel', lang: 'en-GB' },
    { name: 'Google UK English Female', lang: 'en-GB' },
    { name: 'Karen', lang: 'en-AU' },
  ] as SpeechSynthesisVoice[];

  it("préfère la voix la plus naturelle de l'accent", () => {
    expect(pickVoice(voices, 'en-GB')?.name).toBe('Google UK English Female');
  });

  it('se rabat sur une autre voix anglaise', () => {
    expect(pickVoice(voices.slice(2), 'en-US')?.name).toBe('Karen');
  });

  it('renvoie null sans voix anglaise', () => {
    expect(pickVoice([], 'en-GB')).toBeNull();
  });
});
