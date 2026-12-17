import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ThemeService } from './core/theme/theme-service';

@Component({
  selector: 'app-root',
  standalone: false,
  templateUrl: './app.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class App {
  constructor() {
    // Applique le thème choisi (data-theme sur <html>) dès le démarrage.
    inject(ThemeService);
  }
}
