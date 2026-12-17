import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { ADMIN_NAV_ITEM, LEARNER_NAV } from '../nav-items';

/**
 * Navigation principale : menu latéral sur ordinateur (variant="sidebar"),
 * barre d'onglets en bas de l'écran sur téléphone (variant="tabs").
 */
@Component({
  selector: 'app-nav',
  standalone: false,
  templateUrl: './nav.html',
  styleUrl: './nav.scss',
  host: { '[attr.data-variant]': 'variant()' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Nav {
  readonly variant = input.required<'sidebar' | 'tabs'>();
  protected readonly learner = LEARNER_NAV;
  protected readonly admin = ADMIN_NAV_ITEM;
}
