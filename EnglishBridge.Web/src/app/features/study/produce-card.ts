import { ChangeDetectionStrategy, Component, ElementRef, effect, inject, input, output, signal, viewChild } from '@angular/core';
import { FormControl } from '@angular/forms';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { StudyApi } from '../../core/api/study-api';
import { ReviewRating, StudyCardDto, StudyItemDto } from '../../core/api/study-models';

type Phase =
  | { kind: 'typing' }
  | { kind: 'checking' }
  | { kind: 'checked'; correct: boolean; expected: string; given: string };

/**
 * Carte « produire » : le français, l'apprenant tape l'anglais. Juste : Difficile, Bien (par défaut) ou Facile.
 * Faux : la bonne réponse, note À revoir, ou « J'avais bon » (Difficile) pour une faute de frappe.
 */
@Component({
  selector: 'app-produce-card',
  standalone: false,
  templateUrl: './produce-card.html',
  styleUrl: './study-card.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProduceCard {
  private readonly api = inject(StudyApi);

  readonly item = input.required<StudyItemDto>();
  readonly card = input.required<StudyCardDto>();
  readonly busy = input(false);
  readonly rate = output<ReviewRating>();

  protected readonly answer = new FormControl('', { nonNullable: true });
  protected readonly phase = signal<Phase>({ kind: 'typing' });
  protected readonly error = signal<string | null>(null);
  private readonly input = viewChild<ElementRef<HTMLInputElement>>('answerInput');

  constructor() {
    effect(() => {
      this.card();
      this.answer.setValue('');
      this.error.set(null);
      this.phase.set({ kind: 'typing' });
    });
    effect(() => {
      if (this.phase().kind === 'typing') {
        this.input()?.nativeElement.focus();
      }
    });
  }

  protected submit(): void {
    const given = this.answer.value.trim();
    if (this.phase().kind !== 'typing') {
      return;
    }

    if (!given) {
      this.giveUp();
      return;
    }

    this.phase.set({ kind: 'checking' });
    this.error.set(null);
    this.api.check(this.card().id, given).subscribe({
      next: (result) => this.phase.set({ kind: 'checked', correct: result.correct, expected: result.expected, given }),
      error: (e: unknown) => {
        this.error.set(errorMessage(ApiError.from(e).code));
        this.phase.set({ kind: 'typing' });
      },
    });
  }

  /** « Je ne sais pas » : la bonne réponse, sans vérification. */
  protected giveUp(): void {
    this.phase.set({ kind: 'checked', correct: false, expected: this.item().english, given: '' });
  }
}
