import { InjectionToken } from '@angular/core';

/** Ce que le navigateur fournit pour lire de l'audio ; remplacé par un faux dans les tests. */
export interface SpeechPlatform {
  /** `null` si le navigateur n'a pas de synthèse vocale. */
  readonly synthesis: SpeechSynthesis | null;
  createUtterance(text: string): SpeechSynthesisUtterance;
  createAudio(url: string): HTMLAudioElement;
}

export const SPEECH_PLATFORM = new InjectionToken<SpeechPlatform>('SPEECH_PLATFORM', {
  providedIn: 'root',
  factory: () => ({
    synthesis: typeof window !== 'undefined' && 'speechSynthesis' in window ? window.speechSynthesis : null,
    createUtterance: (text) => new SpeechSynthesisUtterance(text),
    createAudio: (url) => new Audio(url),
  }),
});
