import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { ApiError, errorMessage } from '../../../core/api/api-error';
import { TestApi } from '../../../core/api/test-api';
import { LessonExerciseDto, QuestionResult } from '../../../core/api/test-models';

/**
 * Exercices de vérification d'un mini-cours : chaque réponse est corrigée aussitôt, sans rien enregistrer.
 * Utilisé sur la page d'un thème et dans l'étape « mini-cours » de la session.
 */
@Component({
  selector: 'app-lesson-check',
  standalone: false,
  templateUrl: './lesson-check.html',
  styleUrl: './lesson-check.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LessonCheck {
  private readonly api = inject(TestApi);

  readonly exercises = input.required<LessonExerciseDto[]>();

  protected readonly results = signal<ReadonlyMap<string, QuestionResult>>(new Map());
  protected readonly checking = signal<string | null>(null);
  protected readonly error = signal<string | null>(null);

  protected check(exercise: LessonExerciseDto, answer: string): void {
    if (this.checking()) {
      return;
    }

    this.checking.set(exercise.exercise_id);
    this.error.set(null);
    this.api.checkExercise(exercise.exercise_id, answer).subscribe({
      next: (result) => {
        this.results.update((map) => new Map(map).set(exercise.exercise_id, result));
        this.checking.set(null);
      },
      error: (e: unknown) => {
        this.error.set(errorMessage(ApiError.from(e).code));
        this.checking.set(null);
      },
    });
  }
}
