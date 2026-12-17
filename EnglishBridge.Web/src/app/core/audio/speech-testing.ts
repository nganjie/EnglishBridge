import { SpeechPlatform } from './speech-platform';

/** Faux moteur audio pour les tests : enregistre les lectures et permet de les terminer. */
export class FakeSpeechPlatform implements SpeechPlatform {
  readonly spoken: SpeechSynthesisUtterance[] = [];
  readonly audios: FakeAudio[] = [];
  cancelled = 0;
  private voices: SpeechSynthesisVoice[];
  private voicesListener: (() => void) | null = null;

  readonly synthesis = {
    getVoices: () => this.voices,
    addEventListener: (_: string, listener: () => void) => (this.voicesListener = listener),
    speak: (utterance: SpeechSynthesisUtterance) => this.spoken.push(utterance),
    cancel: () => this.cancelled++,
  } as unknown as SpeechSynthesis;

  constructor(voices: Partial<SpeechSynthesisVoice>[] = [{ name: 'Daniel', lang: 'en-GB' }]) {
    this.voices = voices as SpeechSynthesisVoice[];
  }

  setVoices(voices: Partial<SpeechSynthesisVoice>[]): void {
    this.voices = voices as SpeechSynthesisVoice[];
    this.voicesListener?.();
  }

  createUtterance(text: string): SpeechSynthesisUtterance {
    return { text } as SpeechSynthesisUtterance;
  }

  createAudio(url: string): HTMLAudioElement {
    const audio = new FakeAudio(url);
    this.audios.push(audio);
    return audio as unknown as HTMLAudioElement;
  }

  /** Termine la dernière phrase lue. */
  endSpeech(): void {
    const last = this.spoken.at(-1);
    last?.onend?.({} as SpeechSynthesisEvent);
  }
}

export class FakeAudio {
  paused = false;
  private readonly listeners = new Map<string, () => void>();

  constructor(readonly src: string) {}

  addEventListener(type: string, listener: () => void): void {
    this.listeners.set(type, listener);
  }

  play(): Promise<void> {
    return Promise.resolve();
  }

  pause(): void {
    this.paused = true;
  }

  emit(type: 'ended' | 'error'): void {
    this.listeners.get(type)?.();
  }
}
