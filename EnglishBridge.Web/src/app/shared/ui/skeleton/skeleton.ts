import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

/** Bloc de chargement : lignes de texte, cercle ou bloc. */
@Component({
  selector: 'app-skeleton',
  standalone: false,
  template: `
    @for (line of rows(); track $index) {
      <span class="skeleton__item"></span>
    }
  `,
  styleUrl: './skeleton.scss',
  host: { 'aria-hidden': 'true', '[attr.data-variant]': 'variant()' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Skeleton {
  readonly variant = input<'line' | 'circle' | 'block'>('line');
  readonly lines = input(1);
  protected readonly rows = computed(() => Array.from({ length: this.variant() === 'line' ? this.lines() : 1 }));
}
