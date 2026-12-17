import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { MascotMood } from '../mascot/mascot';

/**
 * État vide ou terminé : mascotte, titre, texte et action suivante projetés.
 * <app-empty-state heading="…" mood="cheer"><p>…</p><a …>Action</a></app-empty-state>
 */
@Component({
  selector: 'app-empty-state',
  standalone: false,
  template: `
    <app-mascot [size]="compact() ? 88 : 128" [mood]="mood()" />
    <h2 class="empty__heading">{{ heading() }}</h2>
    <div class="empty__body"><ng-content /></div>
  `,
  styleUrl: './empty-state.scss',
  host: { '[attr.data-compact]': 'compact() || null' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EmptyState {
  readonly heading = input.required<string>();
  readonly mood = input<MascotMood>('happy');
  readonly compact = input(false);
}
