import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { Tone } from '../shared/ui/tone';

/** Vitrine : contrôles natifs et mixins de contrôle (champs, cases, segmenté, puces, alertes). */
@Component({
  selector: 'app-design-controls',
  standalone: false,
  templateUrl: './design-controls.html',
  styleUrl: './design-controls.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DesignControls {
  protected readonly tones: Tone[] = ['violet', 'sun', 'coral', 'mint', 'sky', 'neutral'];
  protected readonly alerts = [
    { kind: 'info', text: 'Une nouvelle leçon est disponible.' },
    { kind: 'success', text: 'Import terminé.' },
    { kind: 'warning', text: 'Prononciation à vérifier.' },
    { kind: 'danger', text: 'Le serveur ne répond pas.' },
  ];
  protected readonly level = signal('A1');
  protected readonly notifications = signal(true);
}
