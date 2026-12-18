import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { Tone } from '../tone';

/** Chiffre clé : pastille, valeur, libellé et variation éventuelle. */
@Component({
  selector: 'app-stat-card',
  standalone: false,
  template: `
    <app-icon-tile [icon]="icon()" [tone]="tone()" />
    <span class="stat">
      <strong class="stat__value">{{ value() }}</strong>
      <span class="stat__label">{{ label() }}</span>
    </span>
    @if (delta(); as delta) {
      <span class="stat__delta" [attr.data-tone]="deltaTone()">{{ delta }}</span>
    }
  `,
  styleUrl: './stat-card.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StatCard {
  readonly value = input.required<string | number>();
  readonly label = input.required<string>();
  readonly icon = input.required<string>();
  readonly tone = input<Tone>('violet');
  readonly delta = input<string | null>(null);
  /** Ton de la variation : vert par défaut, neutre quand elle baisse sans être une mauvaise nouvelle. */
  readonly deltaTone = input<Tone>('mint');
}
