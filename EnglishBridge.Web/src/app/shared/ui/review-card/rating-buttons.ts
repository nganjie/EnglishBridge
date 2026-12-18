import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { RATING_LABELS, RatingIntervalDto, ReviewRating } from '../../../core/api/study-models';
import { formatInterval } from './format-interval';

const KEYS: Readonly<Record<ReviewRating, string>> = { again: '1', hard: '2', good: '3', easy: '4' };

/** Les notes proposées, chacune avec l'intervalle qu'elle produira ; touches 1 à 4. */
@Component({
  selector: 'app-rating-buttons',
  standalone: false,
  templateUrl: './rating-buttons.html',
  styleUrl: './rating-buttons.scss',
  host: { '(document:keydown)': 'onKey($event)' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RatingButtons {
  readonly intervals = input.required<RatingIntervalDto[]>();
  /** Notes affichées (par défaut toutes). */
  readonly ratings = input<ReviewRating[]>(['again', 'hard', 'good', 'easy']);
  /** Note mise en avant, validée par Entrée. */
  readonly preferred = input<ReviewRating | null>(null);
  readonly disabled = input(false);
  readonly rate = output<ReviewRating>();

  protected readonly options = computed(() =>
    this.ratings().map((rating) => ({
      rating,
      label: RATING_LABELS[rating],
      key: KEYS[rating],
      interval: formatInterval(this.intervals().find((i) => i.rating === rating)?.seconds ?? 0),
    })),
  );

  protected choose(rating: ReviewRating): void {
    if (!this.disabled()) {
      this.rate.emit(rating);
    }
  }

  protected onKey(event: KeyboardEvent): void {
    if (event.defaultPrevented || event.altKey || event.ctrlKey || event.metaKey || isTyping(event.target)) {
      return;
    }

    // Entrée sur un bouton : son propre clic suffit.
    if (event.key === 'Enter' && event.target instanceof HTMLButtonElement) {
      return;
    }

    const preferred = this.preferred();
    const match = this.options().find((o) => o.key === event.key) ?? (event.key === 'Enter' && preferred ? { rating: preferred } : null);
    if (match) {
      event.preventDefault();
      this.choose(match.rating);
    }
  }
}

function isTyping(target: EventTarget | null): boolean {
  return target instanceof HTMLInputElement || target instanceof HTMLTextAreaElement;
}
