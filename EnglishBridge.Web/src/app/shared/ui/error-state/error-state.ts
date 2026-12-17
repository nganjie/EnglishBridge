import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

/** Erreur de chargement avec bouton « Réessayer ». */
@Component({
  selector: 'app-error-state',
  standalone: false,
  template: `
    <app-icon-tile icon="triangle-alert" tone="coral" size="lg" />
    <h2 class="error__heading">{{ heading() }}</h2>
    <p class="error__message">{{ message() }}</p>
    <button class="error__retry" type="button" (click)="retry.emit()">
      <svg lucideRefreshCw aria-hidden="true"></svg>Réessayer
    </button>
  `,
  styleUrl: './error-state.scss',
  host: { role: 'alert' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ErrorState {
  readonly heading = input('Le chargement a échoué');
  readonly message = input('Le serveur ne répond pas. Réessaie dans un instant.');
  readonly retry = output<void>();
}
