import { ChangeDetectionStrategy, Component, computed, effect, input, signal } from '@angular/core';
import { environment } from '../../../../environments/environment';

export type ItemImageSize = 'sm' | 'md' | 'lg';

/**
 * Image d'un élément, d'un mini-cours ou d'un exercice, venue de Wikimedia Commons ou envoyée sur le serveur (specs images) : chargée à la demande, cadre de proportions fixes,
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

  /** Une image envoyée sur le serveur (`/api/media/…`) est servie par l'API, sur son propre domaine en production. */
  protected readonly src = computed(() => {
    const url = this.url();
    return url?.startsWith('/api/media/') ? `${environment.apiBaseUrl}${url.slice('/api'.length)}` : url;
  });

  constructor() {
    effect(() => {
      this.url();
      this.failed.set(false);
    });
  }
}
