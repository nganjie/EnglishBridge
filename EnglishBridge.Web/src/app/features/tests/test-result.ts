import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { QuestionDto, QuestionResultDto, TestAttemptDto, answerLanguage, promptLanguage, questionInstruction } from '../../core/api/test-models';

interface Mistake {
  question: QuestionDto;
  result: QuestionResultDto;
  instruction: string;
  promptLang: string;
  answerLang: string;
}

/** Résultat d'un test terminé : note, réussite, puis chaque erreur avec la bonne réponse et l'explication. */
@Component({
  selector: 'app-test-result',
  standalone: false,
  templateUrl: './test-result.html',
  styleUrl: './test-result.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TestResultView {
  readonly attempt = input.required<TestAttemptDto>();
  readonly busy = input(false);
  readonly retake = output<void>();

  protected readonly score = computed(() => this.attempt().score ?? 0);
  protected readonly correct = computed(() => (this.attempt().results ?? []).filter((r) => r.correct).length);
  protected readonly mistakes = computed<Mistake[]>(() => {
    const attempt = this.attempt();
    return (attempt.results ?? [])
      .filter((r) => !r.correct)
      .map((result) => {
        const question = attempt.questions[result.index];
        return {
          question,
          result,
          instruction: questionInstruction(question),
          promptLang: promptLanguage(question),
          answerLang: answerLanguage(question),
        };
      });
  });
}
