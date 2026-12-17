import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { Tone } from '../tone';

/** Pastille d'icône colorée (catégorie, état, tâche). Décorative : le texte voisin porte le sens. */
@Component({
  selector: 'app-icon-tile',
  standalone: false,
  template: `<svg [lucideIcon]="icon()" aria-hidden="true"></svg>`,
  styleUrl: './icon-tile.scss',
  host: { '[attr.data-tone]': 'tone()', '[attr.data-size]': 'size()' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class IconTile {
  /** Nom Lucide en kebab-case (`users`, `book-open`), enregistré dans shared/icons.ts. */
  readonly icon = input.required<string>();
  readonly tone = input<Tone>('violet');
  readonly size = input<'sm' | 'md' | 'lg'>('md');
}
