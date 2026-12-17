import { ChangeDetectionStrategy, Component } from '@angular/core';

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
export class Shell {}
