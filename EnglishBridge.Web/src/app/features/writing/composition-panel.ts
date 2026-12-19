import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { forkJoin } from 'rxjs';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { WritingApi } from '../../core/api/writing-api';
import { WritingDto, WritingOptionsDto, WritingSummaryDto } from '../../core/api/writing-models';

/** Sujet libre : valeur du choix de sujet. */
export const FREE_TOPIC = 'libre';
const MIN_WORDS = 10;
const MAX_WORDS = 300;

type CompositionState =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'ready'; options: WritingOptionsDto; history: WritingSummaryDto[] };

/**
 * Rédaction (spec dictee-ecriture, DE5 à DE9) : un sujet du niveau ou un sujet libre, un texte de 10 à 300 mots,
 * corrigé par l'IA ; l'historique rouvre les corrections passées.
 */
@Component({
  selector: 'app-composition-panel',
  standalone: false,
  templateUrl: './composition-panel.html',
  styleUrl: './composition-panel.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CompositionPanel {
  private readonly api = inject(WritingApi);
  private readonly destroyRef = inject(DestroyRef);
  /** Sujet demandé par un défi de la semaine (`?sujet=`). */
  private readonly requested = inject(ActivatedRoute).snapshot.queryParamMap.get('sujet');

  protected readonly freeTopic = FREE_TOPIC;
  protected readonly dateFormat = new Intl.DateTimeFormat('fr-FR', { dateStyle: 'medium' });
  protected readonly state = signal<CompositionState>({ status: 'loading' });
  protected readonly promptId = signal<string>('');
  protected readonly topic = signal('');
  protected readonly text = signal('');
  protected readonly busy = signal(false);
  protected readonly submitError = signal<string | null>(null);
  /** Correction affichée : celle qui vient d'être faite, ou une correction rouverte depuis l'historique. */
  protected readonly opened = signal<WritingDto | null>(null);

  protected readonly prompt = computed(() => {
    const state = this.state();
    return state.status === 'ready' ? (state.options.prompts.find((p) => p.id === this.promptId()) ?? null) : null;
  });

  protected readonly wordCount = computed(() => this.text().trim().split(/\s+/).filter((w) => w.length > 0).length);

  protected readonly lengthHint = computed(() => {
    const prompt = this.prompt();
    return prompt ? `conseillé : ${prompt.min_words} à ${prompt.max_words}` : `${MIN_WORDS} à ${MAX_WORDS}`;
  });

  protected readonly canSubmit = computed(() => {
    const state = this.state();
    const count = this.wordCount();
    const hasTopic = this.promptId() === FREE_TOPIC ? this.topic().trim().length > 0 : this.prompt() !== null;
    return (
      state.status === 'ready' &&
      state.options.available &&
      state.options.remaining_today > 0 &&
      hasTopic &&
      count >= MIN_WORDS &&
      count <= MAX_WORDS &&
      !this.busy()
    );
  });

  constructor() {
    this.load();
  }

  protected load(): void {
    this.state.set({ status: 'loading' });
    forkJoin({ options: this.api.options(), history: this.api.history() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ options, history }) => {
          this.state.set({ status: 'ready', options, history });
          if (!this.promptId()) {
            const requested = options.prompts.find((p) => p.id === this.requested);
            this.promptId.set(requested?.id ?? options.prompts[0]?.id ?? FREE_TOPIC);
          }
        },
        error: (e: unknown) => this.state.set({ status: 'error', message: errorMessage(ApiError.from(e).code) }),
      });
  }

  protected submit(): void {
    if (!this.canSubmit()) {
      return;
    }

    const free = this.promptId() === FREE_TOPIC;
    this.busy.set(true);
    this.submitError.set(null);
    this.api
      .submit({ prompt_id: free ? null : this.promptId(), topic: free ? this.topic().trim() : null, text: this.text().trim() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (writing) => {
          this.busy.set(false);
          this.text.set('');
          this.opened.set(writing);
          this.state.update((state) =>
            state.status === 'ready'
              ? {
                  ...state,
                  options: { ...state.options, remaining_today: writing.remaining_today },
                  history: [
                    { id: writing.id, created_at: writing.created_at, topic: writing.topic, word_count: this.countWords(writing.text), mistake_count: writing.correction.mistakes.length },
                    ...state.history,
                  ],
                }
              : state,
          );
        },
        error: (e: unknown) => {
          this.busy.set(false);
          this.submitError.set(errorMessage(ApiError.from(e).code));
        },
      });
  }

  protected open(id: string): void {
    this.api
      .get(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (writing) => this.opened.set(writing),
        error: (e: unknown) => this.submitError.set(errorMessage(ApiError.from(e).code)),
      });
  }

  protected close(): void {
    this.opened.set(null);
  }

  protected toDate(value: string): Date {
    return new Date(value);
  }

  private countWords(text: string): number {
    return text.trim().split(/\s+/).filter((w) => w.length > 0).length;
  }
}
