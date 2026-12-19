import { Provider } from '@angular/core';
import { RECOGNITION_PLATFORM, RecognitionPlatform, Recognizer } from './recognition-platform';

/** Reconnaissance simulée : chaque écoute démarrée attend {@link FakeRecognitionPlatform.say} ou une erreur. */
export class FakeRecognitionPlatform implements RecognitionPlatform {
  readonly started: FakeRecognizer[] = [];

  constructor(public supported = true) {}

  create(): Recognizer | null {
    return this.supported ? new FakeRecognizer(this) : null;
  }

  get last(): FakeRecognizer | undefined {
    return this.started.at(-1);
  }

  /** La dernière écoute entend ces transcriptions, puis se termine. */
  say(...transcripts: string[]): void {
    const recognizer = this.last!;
    recognizer.onresult?.({ results: [transcripts.map((transcript) => ({ transcript }))] });
    recognizer.onend?.();
  }

  /** La dernière écoute échoue avec cette erreur du navigateur (not-allowed, no-speech, network…). */
  fail(error: string): void {
    const recognizer = this.last!;
    recognizer.onerror?.({ error });
    recognizer.onend?.();
  }
}

export class FakeRecognizer implements Recognizer {
  lang = '';
  maxAlternatives = 1;
  interimResults = true;
  continuous = true;
  onresult: Recognizer['onresult'] = null;
  onerror: Recognizer['onerror'] = null;
  onend: Recognizer['onend'] = null;
  stopped = false;
  aborted = false;

  constructor(private readonly platform: FakeRecognitionPlatform) {}

  start(): void {
    this.platform.started.push(this);
  }

  stop(): void {
    this.stopped = true;
  }

  abort(): void {
    this.aborted = true;
  }
}

export function provideFakeRecognition(fake = new FakeRecognitionPlatform()): Provider[] {
  return [{ provide: FakeRecognitionPlatform, useValue: fake }, { provide: RECOGNITION_PLATFORM, useValue: fake }];
}
