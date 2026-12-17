import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { Tone } from '../tone';

/** État d'apprentissage d'un mot pour l'apprenant. */
export type LearningState = 'new' | 'learning' | 'acquired' | 'mastered' | 'to_review';

const STATES: Record<LearningState, { label: string; tone: Tone }> = {
  new: { label: 'Nouveau', tone: 'neutral' },
  learning: { label: 'En apprentissage', tone: 'sun' },
  acquired: { label: 'Acquis', tone: 'mint' },
  mastered: { label: 'Maîtrisé', tone: 'violet' },
  to_review: { label: 'À revoir', tone: 'coral' },
};

/** Puce d'état : toujours un texte, jamais la couleur seule. */
@Component({
  selector: 'app-state-chip',
  standalone: false,
  template: `{{ info().label }}`,
  styleUrl: './state-chip.scss',
  host: { '[attr.data-tone]': 'info().tone' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StateChip {
  readonly state = input.required<LearningState>();
  protected readonly info = computed(() => STATES[this.state()]);
}
