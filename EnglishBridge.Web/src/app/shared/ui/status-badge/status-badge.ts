import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { ContentStatus, STATUS_LABELS } from '../../../core/api/content-models';

/** Statut d'un contenu : texte et couleur, jamais la couleur seule. */
@Component({
  selector: 'app-status-badge',
  standalone: false,
  template: `<span class="badge" [class]="'badge badge--' + status()">{{ label() }}</span>`,
  styles: `
    .badge {
      display: inline-block;
      padding: 0 var(--space-2);
      border: 1px solid currentColor;
      border-radius: var(--radius-sm);
      font-size: var(--font-size-sm);
      line-height: 1.5rem;
      white-space: nowrap;
    }
    .badge--validated { color: var(--color-success); }
    .badge--pending_review { color: var(--color-warning); }
    .badge--rejected { color: var(--color-danger); }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StatusBadge {
  readonly status = input.required<ContentStatus>();
  protected readonly label = computed(() => STATUS_LABELS[this.status()]);
}
