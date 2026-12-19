import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, ParamMap } from '@angular/router';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { CEFR_LEVELS, CEFR_LEVEL_LABELS, CefrLevel } from '../../core/api/content-models';
import { PracticeApi } from '../../core/api/practice-api';
import { PracticeCardDto, PracticeOptionsDto, StartPracticeRequest } from '../../core/api/practice-models';
import { ReviewRating } from '../../core/api/study-models';

type PracticeState =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'choosing'; options: PracticeOptionsDto }
  | { status: 'running'; cards: PracticeCardDto[]; index: number }
  | { status: 'done'; empty: boolean };

/**
 * Révision à la demande (spec revision-a-la-demande) : sans paramètre, les choix ; avec `scope`
 * (`mistakes`, `level` + `level`, `theme` + `theme` + `level`), une séance, puis son bilan.
 */
@Component({
  selector: 'app-practice-page',
  standalone: false,
  templateUrl: './practice-page.html',
  styleUrl: './practice-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PracticePage {
  private readonly api = inject(PracticeApi);
  private readonly destroyRef = inject(DestroyRef);
  /** Séance demandée, pour « Recommencer » ; null sur la page des choix. */
  private request: StartPracticeRequest | null = null;
  private stepStartedAt = performance.now();

  protected readonly state = signal<PracticeState>({ status: 'loading' });
  protected readonly busy = signal(false);
  protected readonly reviewed = signal(0);
  protected readonly correct = signal(0);
  protected readonly title = signal('');

  protected readonly current = computed(() => {
    const state = this.state();
    return state.status === 'running' ? state.cards[state.index] : null;
  });

  protected readonly progress = computed(() => {
    const state = this.state();
    return state.status === 'running' ? Math.round((state.index / state.cards.length) * 100) : 0;
  });

  protected readonly position = computed(() => {
    const state = this.state();
    return state.status === 'running' ? `${state.index + 1} / ${state.cards.length}` : '';
  });

  protected readonly successRate = computed(() =>
    this.reviewed() === 0 ? 0 : Math.round((this.correct() / this.reviewed()) * 100),
  );

  constructor() {
    inject(ActivatedRoute)
      .queryParamMap.pipe(takeUntilDestroyed())
      .subscribe((params) => this.open(params));
  }

  protected retry(): void {
    if (this.request) {
      this.start(this.request);
    } else {
      this.loadOptions();
    }
  }

  protected rate(rating: ReviewRating): void {
    const state = this.state();
    const entry = this.current();
    if (state.status !== 'running' || !entry || this.busy()) {
      return;
    }

    this.busy.set(true);
    const duration = Math.round(performance.now() - this.stepStartedAt);
    this.api
      .answer(entry.card.id, rating, entry.card.reps, duration)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.reviewed.update((n) => n + 1);
          if (rating !== 'again') {
            this.correct.update((n) => n + 1);
          }

          this.next();
        },
        error: (e: unknown) => {
          const error = ApiError.from(e);
          // Carte déjà notée ailleurs ou retirée : on passe simplement à la suivante.
          if (error.code === 'study.card_not_due' || error.code === 'study.card_not_found') {
            this.next();
            return;
          }

          this.busy.set(false);
          this.state.set({ status: 'error', message: errorMessage(error.code) });
        },
      });
  }

  private open(params: ParamMap): void {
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
    this.state.set({ status: 'loading' });
    this.reviewed.set(0);
    this.correct.set(0);
    this.api
      .start(request)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ cards }) => {
          this.busy.set(false);
          this.title.set(titleOf(request, cards));
          this.stepStartedAt = performance.now();
          this.state.set(cards.length === 0 ? { status: 'done', empty: true } : { status: 'running', cards, index: 0 });
        },
        error: (e: unknown) => {
          this.busy.set(false);
          this.state.set({ status: 'error', message: errorMessage(ApiError.from(e).code) });
        },
      });
  }

  private next(): void {
    this.busy.set(false);
    this.stepStartedAt = performance.now();
    this.state.update((state) =>
      state.status !== 'running'
        ? state
        : state.index + 1 < state.cards.length
          ? { ...state, index: state.index + 1 }
          : { status: 'done', empty: false },
    );
  }
}

export function toRequest(params: ParamMap): StartPracticeRequest | null {
  const level = params.get('level');
  const validLevel = CEFR_LEVELS.includes(level as CefrLevel) ? (level as CefrLevel) : null;
  switch (params.get('scope')) {
    case 'mistakes':
      return { scope: 'mistakes' };
    case 'level':
      return validLevel ? { scope: 'level', level: validLevel } : null;
    case 'theme': {
      const theme = params.get('theme');
      return theme && validLevel ? { scope: 'theme', theme_id: theme, level: validLevel } : null;
    }
    default:
      return null;
  }
}

export function titleOf(request: StartPracticeRequest, cards: PracticeCardDto[]): string {
  switch (request.scope) {
    case 'mistakes':
      return 'Mes erreurs récentes';
    case 'level':
      return `Niveau ${request.level!.toUpperCase()} · ${CEFR_LEVEL_LABELS[request.level!]}`;
    default:
      return cards[0] ? `${cards[0].item.theme_name} · ${request.level!.toUpperCase()}` : `Niveau ${request.level!.toUpperCase()}`;
  }
}
