import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { WritingApi } from '../../core/api/writing-api';
import { DictationResultDto, DictationSentenceDto } from '../../core/api/writing-models';

type DictationState =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'empty' }
  | { status: 'running'; sentences: DictationSentenceDto[]; index: number; result: DictationResultDto | null }
  | { status: 'done'; total: number };

/**
 * Dictée (spec dictee-ecriture, DE2 à DE4) : chaque phrase est écoutée puis tapée ; l'API corrige mot à mot
 * et renvoie la carte « écouter » en révision si la phrase est fausse.
 */
@Component({
  selector: 'app-dictation-panel',
  standalone: false,
  templateUrl: './dictation-panel.html',
  styleUrl: './dictation-panel.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DictationPanel {
  private readonly api = inject(WritingApi);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly state = signal<DictationState>({ status: 'loading' });
  protected readonly answer = signal('');
  protected readonly busy = signal(false);
  protected readonly correct = signal(0);
  protected readonly checkError = signal<string | null>(null);

  protected readonly current = computed(() => {
    const state = this.state();
    return state.status === 'running' ? state.sentences[state.index] : null;
  });

  protected readonly result = computed(() => {
    const state = this.state();
    return state.status === 'running' ? state.result : null;
  });

  protected readonly position = computed(() => {
    const state = this.state();
    return state.status === 'running' ? `${state.index + 1} / ${state.sentences.length}` : '';
  });

  protected readonly progress = computed(() => {
    const state = this.state();
    return state.status === 'running' ? Math.round((state.index / state.sentences.length) * 100) : 0;
  });

  constructor() {
    this.load();
  }

  protected load(): void {
    this.state.set({ status: 'loading' });
    this.correct.set(0);
    this.api
      .dictation()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (dictation) =>
          this.state.set(
            dictation.sentences.length === 0
              ? { status: 'empty' }
              : { status: 'running', sentences: dictation.sentences, index: 0, result: null },
          ),
        error: (e: unknown) => this.state.set({ status: 'error', message: errorMessage(ApiError.from(e).code) }),
      });
  }

  protected check(): void {
    const state = this.state();
    const sentence = this.current();
    if (state.status !== 'running' || !sentence || state.result || this.busy() || this.answer().trim().length === 0) {
      return;
    }

    this.busy.set(true);
    this.checkError.set(null);
    this.api
      .checkDictation({ item_id: sentence.item_id, example_index: sentence.example_index, answer: this.answer() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (result) => {
          this.busy.set(false);
          if (result.correct) {
            this.correct.update((n) => n + 1);
          }

          this.state.set({ ...state, result });
        },
        error: (e: unknown) => {
          this.busy.set(false);
          this.checkError.set(errorMessage(ApiError.from(e).code));
        },
      });
  }

  protected next(): void {
    const state = this.state();
    if (state.status !== 'running') {
      return;
    }

    this.answer.set('');
    this.state.set(
      state.index + 1 >= state.sentences.length
        ? { status: 'done', total: state.sentences.length }
        : { ...state, index: state.index + 1, result: null },
    );
  }
}
