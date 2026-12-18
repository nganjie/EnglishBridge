import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { ThemeTestStatusDto } from '../../core/api/test-models';

/** Test de fin de thème d'un niveau : pastille (réussi, validé, meilleure note) et bouton pour le passer. */
@Component({
  selector: 'app-theme-test',
  standalone: false,
  templateUrl: './theme-test.html',
  styleUrl: './theme-test.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ThemeTest {
  readonly status = input.required<ThemeTestStatusDto>();
  readonly busy = input(false);
  readonly error = input<string | null>(null);
  readonly take = output<void>();
}
