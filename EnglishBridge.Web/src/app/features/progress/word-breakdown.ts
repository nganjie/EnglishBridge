import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { WordCountsDto } from '../../core/api/progress-models';

const PARTS: { key: keyof WordCountsDto; label: string }[] = [
  { key: 'mastered', label: 'Maîtrisés' },
  { key: 'acquired', label: 'Acquis' },
  { key: 'learning', label: 'En apprentissage' },
  { key: 'due', label: 'À revoir' },
  { key: 'new', label: 'Nouveaux' },
];

/** Répartition des mots par état : barre segmentée, légende avec les nombres (T6). */
@Component({
  selector: 'app-word-breakdown',
  standalone: false,
  templateUrl: './word-breakdown.html',
  styleUrl: './word-breakdown.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class WordBreakdown {
  readonly words = input.required<WordCountsDto>();

  protected readonly total = computed(() => PARTS.reduce((sum, part) => sum + this.words()[part.key], 0));
  protected readonly parts = computed(() => PARTS.map((part) => ({ ...part, count: this.words()[part.key] })));
}
