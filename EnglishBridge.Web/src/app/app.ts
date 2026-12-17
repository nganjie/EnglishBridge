import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Accent, AccentService } from './core/audio/accent-service';

@Component({
  selector: 'app-root',
  standalone: false,
  templateUrl: './app.html',
  styleUrl: './app.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class App {
  private readonly accents = inject(AccentService);

  protected readonly accent = this.accents.accent;

  protected setAccent(accent: Accent): void {
    this.accents.set(accent);
  }
}
