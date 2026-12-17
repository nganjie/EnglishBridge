import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { AuthService } from '../../core/auth/auth-service';

/**
 * Structure de l'espace apprenant : menu latéral sur ordinateur ;
 * en-tête et barre d'onglets en bas de l'écran sur téléphone.
 */
@Component({
  selector: 'app-shell',
  standalone: false,
  templateUrl: './shell.html',
  styleUrl: './shell.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Shell {
  protected readonly profile = inject(AuthService).profile;
}
