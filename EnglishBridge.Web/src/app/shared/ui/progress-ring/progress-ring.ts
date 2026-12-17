import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { Tone } from '../tone';

/** Anneau de progression avec la valeur au centre. */
@Component({
  selector: 'app-progress-ring',
  standalone: false,
  template: `
    <svg class="ring" viewBox="0 0 120 120" aria-hidden="true">
      <circle class="ring__track" cx="60" cy="60" r="50" />
      <circle class="ring__value" cx="60" cy="60" r="50" pathLength="100" [attr.stroke-dasharray]="dash()" />
    </svg>
    <span class="ring__label">{{ clamped() }}&nbsp;%</span>
  `,
  styleUrl: './progress-ring.scss',
  host: {
    role: 'progressbar',
    'aria-valuemin': '0',
    'aria-valuemax': '100',
    '[attr.aria-valuenow]': 'clamped()',
    '[attr.aria-label]': 'label()',
    '[attr.data-tone]': 'tone()',
    '[style.--size]': 'size() + "px"',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProgressRing {
  readonly value = input.required<number>();
  readonly label = input.required<string>();
  readonly tone = input<Tone>('violet');
  readonly size = input(72);

  protected readonly clamped = computed(() => Math.round(Math.min(100, Math.max(0, this.value()))));
  protected readonly dash = computed(() => `${this.clamped()} 100`);
}
