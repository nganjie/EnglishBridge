import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable } from 'rxjs';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { TestApi } from '../../core/api/test-api';
import { QuestionResult, TestAttemptDto } from '../../core/api/test-models';

type Phase =
  | { kind: 'intro' }
  | { kind: 'question'; attempt: TestAttemptDto; index: number; result: QuestionResult | null; correct: number }
  | { kind: 'done'; attempt: TestAttemptDto };

/**
 * Mini-quiz du jour, en fin de session : « Commencer » ou « Passer », puis une question à la fois,
 * corrigée aussitôt, et un bilan. Il ne change pas les cartes de révision.
 */
@Component({
  selector: 'app-quiz-step',
  standalone: false,
  templateUrl: './quiz-step.html',
  styleUrl: './quiz-step.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class QuizStep {
  private readonly api = inject(TestApi);
  private readonly destroyRef = inject(DestroyRef);

  readonly busy = input(false);
  /** L'apprenant passe le mini-quiz. */
  readonly skip = output<void>();
  /** Mini-quiz terminé : la page relit la session. */
  readonly finished = output<void>();

  protected readonly phase = signal<Phase>({ kind: 'intro' });
  protected readonly working = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly question = computed(() => {
    const p = this.phase();
    return p.kind === 'question' ? p.attempt.questions[p.index] : null;
  });

  protected start(): void {
    this.call(this.api.startQuiz(), (attempt) => this.phase.set({ kind: 'question', attempt, index: 0, result: null, correct: 0 }));
  }

  protected answer(answer: string): void {
    const p = this.phase();
    if (p.kind !== 'question') {
      return;
    }

    this.call(this.api.answer(p.attempt.id, p.index, answer), (response) => {
      const result = response.result;
      this.phase.set({ ...p, result, correct: p.correct + (result?.correct ? 1 : 0) });
    });
  }

  protected next(): void {
    const p = this.phase();
    if (p.kind !== 'question') {
      return;
    }

    if (p.index < p.attempt.questions.length - 1) {
      this.phase.set({ ...p, index: p.index + 1, result: null });
      return;
    }

    this.call(this.api.finish(p.attempt.id), (attempt) => this.phase.set({ kind: 'done', attempt }));
  }

  private call<T>(request: Observable<T>, next: (value: T) => void): void {
    if (this.working()) {
      return;
    }

    this.working.set(true);
    this.error.set(null);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (value) => {
        this.working.set(false);
        next(value);
      },
      error: (e: unknown) => {
        this.working.set(false);
        this.error.set(errorMessage(ApiError.from(e).code));
      },
    });
  }
}
