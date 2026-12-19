import { TestBed } from '@angular/core/testing';
import { AccentService } from './accent-service';
import { RecognitionService } from './recognition-service';
import { FakeRecognitionPlatform, provideFakeRecognition } from './recognition-testing';
import { SPEECH_PLATFORM } from './speech-platform';
import { FakeSpeechPlatform } from './speech-testing';

describe('RecognitionService', () => {
  function setup(supported = true) {
    const platform = new FakeRecognitionPlatform(supported);
    TestBed.configureTestingModule({ providers: [provideFakeRecognition(platform), { provide: SPEECH_PLATFORM, useValue: new FakeSpeechPlatform() }] });
    return { service: TestBed.inject(RecognitionService), platform };
  }

  it('écoute dans l’accent choisi et rend les transcriptions', async () => {
    const { service, platform } = setup();
    TestBed.inject(AccentService).accent.set('en-US');

    const outcome = service.listen();
    expect(service.listening()).toBe(true);
    expect(platform.last!.lang).toBe('en-US');
    expect(platform.last!.maxAlternatives).toBe(3);
    platform.say('I am hungry', ' ', 'I\'m hungry');

    expect(await outcome).toEqual({ kind: 'heard', transcripts: ['I am hungry', "I'm hungry"] });
    expect(service.listening()).toBe(false);
  });

  it('distingue le silence, le micro refusé et la panne', async () => {
    const { service, platform } = setup();

    let outcome = service.listen();
    platform.fail('no-speech');
    expect(await outcome).toEqual({ kind: 'silence' });

    outcome = service.listen();
    platform.fail('not-allowed');
    expect(await outcome).toEqual({ kind: 'denied' });

    outcome = service.listen();
    platform.fail('network');
    expect(await outcome).toEqual({ kind: 'failed' });
  });

  it('signale un navigateur sans reconnaissance', async () => {
    const { service } = setup(false);
    expect(service.available).toBe(false);
    expect(await service.listen()).toEqual({ kind: 'failed' });
  });
});
