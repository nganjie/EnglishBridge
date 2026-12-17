import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { ContentStatus, STATUS_LABELS } from '../../../core/api/content-models';

/** Statut d'un contenu : texte et couleur, jamais la couleur seule. */
@Component({
  selector: 'app-status-badge',
  standalone: false,
  template: `{{ label() }}`,
  host: { '[attr.data-status]': 'status()' },
  styleUrl: './status-badge.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StatusBadge {
  readonly status = input.required<ContentStatus>();
  protected readonly label = computed(() => STATUS_LABELS[this.status()]);
}
