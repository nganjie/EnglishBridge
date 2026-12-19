import { InjectionToken } from '@angular/core';

/** Ce que l'interface utilise de la reconnaissance vocale du navigateur (Web Speech API). */
export interface Recognizer {
  lang: string;
  maxAlternatives: number;
  interimResults: boolean;
  continuous: boolean;
  onresult: ((event: { results: ArrayLike<ArrayLike<{ transcript: string }>> }) => void) | null;
  onerror: ((event: { error: string }) => void) | null;
  onend: (() => void) | null;
  start(): void;
  stop(): void;
  abort(): void;
}

/** Fabrique de reconnaissances ; `null` si le navigateur n'en a pas. Remplacée par un faux dans les tests. */
export interface RecognitionPlatform {
  create(): Recognizer | null;
}

type RecognizerConstructor = new () => Recognizer;

export const RECOGNITION_PLATFORM = new InjectionToken<RecognitionPlatform>('RECOGNITION_PLATFORM', {
  providedIn: 'root',
  factory: () => {
    const scope = typeof window === 'undefined' ? undefined : (window as unknown as Record<string, RecognizerConstructor | undefined>);
    const ctor = scope?.['SpeechRecognition'] ?? scope?.['webkitSpeechRecognition'];
    return { create: () => (ctor ? new ctor() : null) };
  },
});
