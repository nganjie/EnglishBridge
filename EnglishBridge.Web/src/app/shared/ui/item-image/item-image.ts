import { ChangeDetectionStrategy, Component, effect, input, signal } from '@angular/core';

export type ItemImageSize = 'sm' | 'md' | 'lg';

/**
 * Image d'un élément, venue de Wikimedia Commons (spec images) : chargée à la demande, cadre de proportions fixes,
 * crédit sous l'image (ou en infobulle sur une vignette). Une image qui ne se charge pas disparaît.
 */
@Component({
  selector: 'app-item-image',
  standalone: false,
  templateUrl: './item-image.html',
  styleUrl: './item-image.scss',
  host: { '[attr.data-size]': 'size()', '[hidden]': 'failed() || !url()' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ItemImage {
  readonly url = input<string | null | undefined>(null);
  readonly credit = input<string | null | undefined>(null);
  /** Texte de remplacement : le mot anglais. */
  readonly alt = input.required<string>();
  readonly size = input<ItemImageSize>('md');

  protected readonly failed = signal(false);

  constructor() {
    effect(() => {
      this.url();
      this.failed.set(false);
    });
  }
}
