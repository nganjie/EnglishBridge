import { Injectable, inject, signal } from '@angular/core';
import { AccentService } from './accent-service';
import { RECOGNITION_PLATFORM, Recognizer } from './recognition-platform';
import { SpeechService } from './speech-service';

/** Issue d'une écoute : les transcriptions proposées, ou la raison de l'échec. */
export type RecognitionOutcome =
  | { kind: 'heard'; transcripts: string[] }
  | { kind: 'silence' }
  | { kind: 'denied' }
  | { kind: 'failed' };

/** Transcriptions demandées au navigateur (vérifiées ensuite par l'API, spec prononciation, PR2). */
const ALTERNATIVES = 3;

/**
 * Reconnaissance vocale du navigateur, dans l'accent choisi (UK ou US). Une écoute à la fois ;
 * la lecture audio en cours est arrêtée avant d'écouter.
 */
@Injectable({ providedIn: 'root' })
export class RecognitionService {
  private readonly platform = inject(RECOGNITION_PLATFORM);
  private readonly accent = inject(AccentService);
  private readonly speech = inject(SpeechService);
  private current: Recognizer | null = null;

  /** Vrai pendant une écoute. */
  readonly listening = signal(false);

  /** Faux si le navigateur n'a pas de reconnaissance vocale (Firefox, par exemple). */
  get available(): boolean {
    return this.platform.create() !== null;
  }

  listen(): Promise<RecognitionOutcome> {
    this.cancel();
    const recognizer = this.platform.create();
    if (!recognizer) {
      return Promise.resolve({ kind: 'failed' });
    }

    this.speech.stop();
    recognizer.lang = this.accent.accent();
    recognizer.maxAlternatives = ALTERNATIVES;
    recognizer.interimResults = false;
    recognizer.continuous = false;
    this.current = recognizer;
    this.listening.set(true);

    return new Promise((resolve) => {
      let outcome: RecognitionOutcome = { kind: 'silence' };
      recognizer.onresult = (event) => {
        const first = event.results[0];
        const transcripts = first ? Array.from(first, (alternative) => alternative.transcript.trim()).filter((t) => t.length > 0) : [];
        outcome = transcripts.length > 0 ? { kind: 'heard', transcripts } : { kind: 'silence' };
      };
      recognizer.onerror = (event) => {
        outcome =
          event.error === 'not-allowed' || event.error === 'service-not-allowed'
            ? { kind: 'denied' }
            : event.error === 'no-speech' || event.error === 'aborted'
              ? { kind: 'silence' }
              : { kind: 'failed' };
      };
      recognizer.onend = () => {
        if (this.current === recognizer) {
          this.current = null;
          this.listening.set(false);
        }

        resolve(outcome);
      };
      try {
        recognizer.start();
      } catch {
        this.current = null;
        this.listening.set(false);
        resolve({ kind: 'failed' });
      }
    });
  }

  /** Termine l'écoute en cours : ce qui a été dit est transcrit. */
  stop(): void {
    this.current?.stop();
  }

  /** Abandonne l'écoute en cours, sans résultat. */
  cancel(): void {
    this.current?.abort();
  }
}
