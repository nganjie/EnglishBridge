import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Titre de page, sous-titre et actions projetées à droite. */
@Component({
  selector: 'app-page-header',
  standalone: false,
  template: `
    <div class="header__text">
      <h1 class="header__title">{{ heading() }}</h1>
      @if (subtitle(); as subtitle) {
        <p class="header__subtitle">{{ subtitle }}</p>
      }
    </div>
    <div class="header__actions"><ng-content /></div>
  `,
  styleUrl: './page-header.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PageHeader {
  readonly heading = input.required<string>();
  readonly subtitle = input<string | null>(null);
}
