import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { AuthService } from '../../core/auth/auth-service';
import { ADMIN_NAV_ITEM, LEARNER_NAV, PROFILE_NAV_ITEM } from '../nav-items';

/**
 * Navigation principale : menu latéral sur ordinateur (variant="sidebar"),
 * barre d'onglets en bas de l'écran sur téléphone (variant="tabs"), où le profil a son onglet.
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
  protected readonly profile = PROFILE_NAV_ITEM;
  /** L'entrée Administration n'est montrée qu'à un admin. */
  protected readonly isAdmin = inject(AuthService).isAdmin;
}
