import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { Accent, AccentService } from '../../core/audio/accent-service';
import { ThemePreference, ThemeService } from '../../core/theme/theme-service';

/** Réglages rapides : accent de lecture (UK / US) et thème (clair, sombre, système). */
@Component({
  selector: 'app-preferences',
  standalone: false,
  templateUrl: './preferences.html',
  styleUrl: './preferences.scss',
  host: { '[attr.data-compact]': 'compact() || null' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Preferences {
  /** Version compacte (en-tête mobile) : sans libellés de section. */
  readonly compact = input(false);

  private readonly accents = inject(AccentService);
  private readonly themes = inject(ThemeService);

  protected readonly accent = this.accents.accent;
  protected readonly theme = this.themes.preference;

  protected readonly themeOptions: Array<{ value: ThemePreference; label: string }> = [
    { value: 'light', label: 'Thème clair' },
    { value: 'dark', label: 'Thème sombre' },
    { value: 'system', label: 'Thème de l’appareil' },
  ];

  protected setAccent(accent: Accent): void {
    this.accents.set(accent);
  }

  protected setTheme(theme: ThemePreference): void {
    this.themes.set(theme);
  }
}
