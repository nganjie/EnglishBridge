import { Injectable, computed, inject, signal } from '@angular/core';
import { Accent, AccentService } from './accent-service';
import { SPEECH_PLATFORM } from './speech-platform';

/** Vitesse de la lecture ralentie (spec consultation-audio, A3). */
export const SLOW_RATE = 0.7;

export interface PlayOptions {
  slow?: boolean;
  /** Enregistrement d'un locuteur natif, joué à vitesse normale à la place de la synthèse. */
  humanAudioUrl?: string | null;
}

/**
 * Seul point d'accès à l'audio : synthèse vocale du navigateur et enregistrements humains.
 * Une seule lecture à la fois ; `playing` donne la clé de la lecture en cours.
 */
@Injectable({ providedIn: 'root' })
export class SpeechService {
  private readonly platform = inject(SPEECH_PLATFORM);
  private readonly accent = inject(AccentService).accent;
  private readonly voices = signal<SpeechSynthesisVoice[]>([]);
  private audio: HTMLAudioElement | null = null;
  private run = 0;

  readonly voice = computed(() => pickVoice(this.voices(), this.accent()));
  /** Une voix anglaise existe sur l'appareil. */
  readonly available = computed(() => this.voice() !== null);
  readonly playing = signal<string | null>(null);

  constructor() {
    const synthesis = this.platform.synthesis;
    if (synthesis) {
      // Chrome charge les voix après coup : la liste arrive avec « voiceschanged ».
      this.voices.set(synthesis.getVoices());
      synthesis.addEventListener('voiceschanged', () => this.voices.set(synthesis.getVoices()));
    }
  }

  /** Lit `text` ; relancer la lecture en cours l'arrête. */
  play(key: string, text: string, options: PlayOptions = {}): void {
    if (this.playing() === key) {
      this.stop();
      return;
    }

    this.stop();
    const run = this.run;
    this.playing.set(key);
    if (options.humanAudioUrl && !options.slow) {
      this.playRecording(run, options.humanAudioUrl, text);
    } else {
      this.speak(run, text, options.slow ? SLOW_RATE : 1);
    }
  }

  stop(): void {
    this.run++;
    this.platform.synthesis?.cancel();
    if (this.audio) {
      this.audio.pause();
      this.audio = null;
    }
    this.playing.set(null);
  }

  private playRecording(run: number, url: string, fallbackText: string): void {
    const audio = this.platform.createAudio(url);
    this.audio = audio;
    // Enregistrement introuvable ou illisible : la synthèse prend le relais, sans message.
    const fallback = () => {
      if (run === this.run) {
        this.audio = null;
        this.speak(run, fallbackText, 1);
      }
    };
    audio.addEventListener('ended', () => this.finish(run));
    audio.addEventListener('error', fallback);
    audio.play().catch(fallback);
  }

  private speak(run: number, text: string, rate: number): void {
    const voice = this.voice();
    const synthesis = this.platform.synthesis;
    if (!synthesis || !voice) {
      this.finish(run);
      return;
    }

    const utterance = this.platform.createUtterance(text);
    utterance.voice = voice;
    utterance.lang = voice.lang;
    utterance.rate = rate;
    utterance.onend = () => this.finish(run);
    utterance.onerror = () => this.finish(run);
    synthesis.speak(utterance);
  }

  private finish(run: number): void {
    if (run === this.run) {
      this.audio = null;
      this.playing.set(null);
    }
  }
}

const QUALITY_HINT = /natural|neural|premium|enhanced|google/i;

/** Voix de l'accent demandé (les plus naturelles d'abord), sinon toute voix anglaise. */
export function pickVoice(voices: readonly SpeechSynthesisVoice[], accent: Accent): SpeechSynthesisVoice | null {
  const english = voices.filter((v) => normalizeLang(v.lang).startsWith('en-'));
  const exact = english.filter((v) => normalizeLang(v.lang) === accent.toLowerCase());
  const pool = exact.length > 0 ? exact : english;
  return pool.find((v) => QUALITY_HINT.test(v.name)) ?? pool[0] ?? null;
}

function normalizeLang(lang: string): string {
  return lang.replace('_', '-').toLowerCase();
}
