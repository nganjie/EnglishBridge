import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, ParamMap } from '@angular/router';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { PracticeApi } from '../../core/api/practice-api';
import { PracticeOptionsDto, StartPracticeRequest } from '../../core/api/practice-models';
import { StudyItemDto } from '../../core/api/study-models';
import { SpeechLanguage, SpeechService } from '../../core/audio/speech-service';
import { titleOf, toRequest } from './practice-page';

/** Sens de la question : on entend le français et on dit l'anglais, ou l'inverse. */
export type AudioDirection = 'fr-en' | 'en-fr';

/** Moment de l'écoute d'un élément. */
export type AudioPhase = 'prompt' | 'waiting' | 'answer' | 'example';

export interface AudioSettings {
  direction: AudioDirection;
  /** Temps laissé pour répondre, en secondes. */
  pause: number;
}

export const AUDIO_PAUSES = [3, 5, 8] as const;
const SETTINGS_KEY = 'eb_audio_mode';
const DEFAULT_SETTINGS: AudioSettings = { direction: 'fr-en', pause: 5 };
const BETWEEN_READINGS_MS = 700;
const BETWEEN_ITEMS_MS = 1500;

type AudioState =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'choosing'; options: PracticeOptionsDto }
  | { status: 'running'; items: StudyItemDto[] }
  | { status: 'done'; empty: boolean; count: number };

/**
 * Mode audio (spec mode-audio) : sans écran, pendant un trajet. Pour chaque élément déjà vu, l'audio pose la
 * question, laisse le temps de répondre à voix haute, puis donne la réponse et un exemple. L'écoute ne note
 * aucune carte. Mêmes choix que « Réviser » (`scope`, `level`, `theme`).
 */
@Component({
  selector: 'app-audio-page',
  standalone: false,
  templateUrl: './audio-page.html',
  styleUrl: './audio-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AudioPage {
  private readonly api = inject(PracticeApi);
  private readonly speech = inject(SpeechService);
  private readonly destroyRef = inject(DestroyRef);
  private request: StartPracticeRequest | null = null;
  /** Chaque lancement ou arrêt change le numéro : une boucle dépassée s'arrête d'elle-même. */
  private run = 0;
  private timer: ReturnType<typeof setTimeout> | null = null;
  private wakeLock: { release(): Promise<void> } | null = null;

  protected readonly state = signal<AudioState>({ status: 'loading' });
  protected readonly index = signal(0);
  protected readonly phase = signal<AudioPhase>('prompt');
  protected readonly playing = signal(false);
  protected readonly settings = signal<AudioSettings>(loadSettings());
  protected readonly title = signal('');
  protected readonly pauses = AUDIO_PAUSES;
  protected readonly available = this.speech.available;

  protected readonly current = computed(() => {
    const state = this.state();
    return state.status === 'running' ? (state.items[this.index()] ?? null) : null;
  });

  protected readonly total = computed(() => {
    const state = this.state();
    return state.status === 'running' ? state.items.length : 0;
  });

  protected readonly progress = computed(() => (this.total() === 0 ? 0 : Math.round((this.index() / this.total()) * 100)));

  /** Ce qui s'affiche pour qui jette un œil à l'écran. */
  protected readonly prompt = computed(() => {
    const item = this.current();
    return item ? (this.settings().direction === 'fr-en' ? item.french : item.english) : '';
  });

  protected readonly answer = computed(() => {
    const item = this.current();
    return item ? (this.settings().direction === 'fr-en' ? item.english : item.french) : '';
  });

  protected readonly revealed = computed(() => this.phase() === 'answer' || this.phase() === 'example');

  constructor() {
    inject(ActivatedRoute)
      .queryParamMap.pipe(takeUntilDestroyed())
      .subscribe((params) => this.open(params));
    this.destroyRef.onDestroy(() => this.halt());
  }

  protected retry(): void {
    if (this.request) {
      this.start(this.request);
    } else {
      this.loadOptions();
    }
  }

  protected toggle(): void {
    if (this.playing()) {
      this.halt();
    } else {
      this.play();
    }
  }

  protected skip(step: 1 | -1): void {
    const target = this.index() + step;
    if (target < 0 || target >= this.total()) {
      return;
    }

    const wasPlaying = this.playing();
    this.halt();
    this.index.set(target);
    this.phase.set('prompt');
    if (wasPlaying) {
      this.play();
    }
  }

  protected restart(): void {
    if (this.request) {
      this.start(this.request);
    }
  }

  protected setDirection(direction: AudioDirection): void {
    this.update({ direction });
  }

  protected setPause(pause: number): void {
    this.update({ pause });
  }

  private update(changes: Partial<AudioSettings>): void {
    const wasPlaying = this.playing();
    this.halt();
    this.settings.update((s) => ({ ...s, ...changes }));
    localStorage.setItem(SETTINGS_KEY, JSON.stringify(this.settings()));
    this.phase.set('prompt');
    if (wasPlaying) {
      this.play();
    }
  }

  private open(params: ParamMap): void {
    this.halt();
    const request = toRequest(params);
    this.request = request;
    if (request) {
      this.start(request);
    } else {
      this.loadOptions();
    }
  }

  private loadOptions(): void {
    this.state.set({ status: 'loading' });
    this.api
      .options()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (options) => this.state.set({ status: 'choosing', options }),
        error: (e: unknown) => this.state.set({ status: 'error', message: errorMessage(ApiError.from(e).code) }),
      });
  }

  private start(request: StartPracticeRequest): void {
    this.halt();
    this.state.set({ status: 'loading' });
    this.api
      .start(request)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ cards }) => {
          const items = uniqueItems(cards.map((c) => c.item));
          this.title.set(titleOf(request, cards));
          this.index.set(0);
          this.phase.set('prompt');
          this.state.set(items.length === 0 ? { status: 'done', empty: true, count: 0 } : { status: 'running', items });
        },
        error: (e: unknown) => this.state.set({ status: 'error', message: errorMessage(ApiError.from(e).code) }),
      });
  }

  private play(): void {
    if (!this.current()) {
      return;
    }

    this.playing.set(true);
    this.keepScreenOn();
    void this.loop(++this.run);
  }

  /** Arrête la lecture en cours ; l'élément reprendra depuis sa question. */
  private halt(): void {
    this.run++;
    if (this.timer) {
      clearTimeout(this.timer);
      this.timer = null;
    }

    this.speech.stop();
    this.playing.set(false);
    void this.wakeLock?.release().catch(() => undefined);
    this.wakeLock = null;
  }

  private async loop(run: number): Promise<void> {
    while (run === this.run) {
      const item = this.current();
      if (!item) {
        return;
      }

      if (!(await this.listen(item, run))) {
        return;
      }

      if (this.index() + 1 >= this.total()) {
        this.halt();
        this.state.set({ status: 'done', empty: false, count: this.total() });
        return;
      }

      this.index.update((i) => i + 1);
    }
  }

  /** Question, silence, réponse (deux fois en anglais), exemple. `false` si la lecture a été interrompue. */
  private async listen(item: StudyItemDto, run: number): Promise<boolean> {
    const { direction, pause } = this.settings();
    const english = { lang: 'en' as SpeechLanguage, humanAudioUrl: item.human_audio_url };
    const steps: (() => Promise<boolean>)[] = [
      () => this.step(run, 'prompt', () => (direction === 'fr-en' ? this.speech.say(item.french, { lang: 'fr' }) : this.speech.say(item.english, english))),
      () => this.step(run, 'waiting', () => this.wait(pause * 1000, run)),
      () => this.step(run, 'answer', () => (direction === 'fr-en' ? this.speech.say(item.english, english) : this.speech.say(item.french, { lang: 'fr' }))),
      () => this.wait(BETWEEN_READINGS_MS, run),
      () => this.step(run, 'answer', () => this.speech.say(item.english, { slow: true })),
    ];
    const example = item.examples[0];
    if (example) {
      steps.push(
        () => this.wait(BETWEEN_READINGS_MS, run),
        () => this.step(run, 'example', () => this.speech.say(example.english)),
      );
    }

    steps.push(() => this.wait(BETWEEN_ITEMS_MS, run));
    for (const step of steps) {
      if (run !== this.run || !(await step())) {
        return false;
      }
    }

    return run === this.run;
  }

  private step(run: number, phase: AudioPhase, action: () => Promise<boolean>): Promise<boolean> {
    if (run !== this.run) {
      return Promise.resolve(false);
    }

    this.phase.set(phase);
    return action();
  }

  private wait(ms: number, run: number): Promise<boolean> {
    return new Promise((resolve) => {
      this.timer = setTimeout(() => {
        this.timer = null;
        resolve(run === this.run);
      }, ms);
    });
  }

  /** Garde l'écran allumé pendant l'écoute quand le navigateur le permet (sinon la lecture peut s'arrêter). */
  private keepScreenOn(): void {
    const wakeLock = (navigator as Navigator & { wakeLock?: { request(type: 'screen'): Promise<{ release(): Promise<void> }> } }).wakeLock;
    const run = this.run;
    wakeLock
      ?.request('screen')
      .then((lock) => {
        if (run === this.run) {
          this.wakeLock = lock;
        } else {
          void lock.release();
        }
      })
      .catch(() => undefined);
  }
}

function uniqueItems(items: StudyItemDto[]): StudyItemDto[] {
  const seen = new Set<string>();
  return items.filter((item) => !seen.has(item.id) && seen.add(item.id));
}

function loadSettings(): AudioSettings {
  try {
    const saved = JSON.parse(localStorage.getItem(SETTINGS_KEY) ?? 'null') as Partial<AudioSettings> | null;
    return {
      direction: saved?.direction === 'en-fr' ? 'en-fr' : 'fr-en',
      pause: AUDIO_PAUSES.includes(saved?.pause as (typeof AUDIO_PAUSES)[number]) ? saved!.pause! : DEFAULT_SETTINGS.pause,
    };
  } catch {
    return DEFAULT_SETTINGS;
  }
}
