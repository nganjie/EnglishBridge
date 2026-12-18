import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { ITEM_TYPE_LABELS } from '../../core/api/content-models';
import { StudyItemDto } from '../../core/api/study-models';

/** Première rencontre d'un élément : tout est montré, puis « Continuer » (Entrée). */
@Component({
  selector: 'app-present-step',
  standalone: false,
  templateUrl: './present-step.html',
  styleUrl: '../../shared/ui/review-card/review-card.scss',
  host: { '(document:keydown.enter)': 'onEnter($event)' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PresentStep {
  readonly item = input.required<StudyItemDto>();
  readonly busy = input(false);
  readonly continue = output<void>();

  protected readonly typeLabels = ITEM_TYPE_LABELS;

  protected next(): void {
    if (!this.busy()) {
      this.continue.emit();
    }
  }

  protected onEnter(event: Event): void {
    if (!event.defaultPrevented && !(event.target instanceof HTMLButtonElement)) {
      event.preventDefault();
      this.next();
    }
  }
}
