import { ChangeDetectionStrategy, Component, effect, input, output, signal } from '@angular/core';
import { ReviewRating, StudyCardDto, StudyItemDto } from '../../../core/api/study-models';

/** Carte « reconnaître » : l'anglais, puis « Voir la réponse » (Entrée), puis la note (1 à 4). */
@Component({
  selector: 'app-recognize-card',
  standalone: false,
  templateUrl: './recognize-card.html',
  styleUrl: './review-card.scss',
  host: { '(document:keydown.enter)': 'onEnter($event)' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RecognizeCard {
  readonly item = input.required<StudyItemDto>();
  readonly card = input.required<StudyCardDto>();
  readonly busy = input(false);
  readonly rate = output<ReviewRating>();

  protected readonly revealed = signal(false);

  constructor() {
    // Nouvelle carte : la réponse est de nouveau cachée.
    effect(() => {
      this.card();
      this.revealed.set(false);
    });
  }

  protected reveal(): void {
    this.revealed.set(true);
  }

  protected onEnter(event: Event): void {
    if (!this.revealed() && !event.defaultPrevented && !(event.target instanceof HTMLButtonElement)) {
      event.preventDefault();
      this.reveal();
    }
  }
}
