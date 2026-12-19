import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { AdminSettingsService, PlatformSettingsDto } from '../services/admin-settings-service';

/** Réglages de la plateforme : accès de l'IA (spec acces-ia). */
@Component({
  selector: 'app-settings-page',
  standalone: false,
  templateUrl: './settings-page.html',
  styleUrl: './settings-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SettingsPage {
  private readonly service = inject(AdminSettingsService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly settings = signal<PlatformSettingsDto | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly busy = signal(false);
  private readonly dateFormat = new Intl.DateTimeFormat('fr-FR', { dateStyle: 'short', timeStyle: 'short' });

  constructor() {
    this.service
      .get()
      .pipe(takeUntilDestroyed())
      .subscribe({
        next: (settings) => this.settings.set(settings),
        error: (e: unknown) => this.error.set(errorMessage(ApiError.from(e).code)),
      });
  }

  protected setAiAccess(input: HTMLInputElement): void {
    const enabled = input.checked;
    this.busy.set(true);
    this.error.set(null);
    this.service
      .setAiAccess(enabled)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (settings) => {
          this.busy.set(false);
          this.settings.set(settings);
        },
        error: (e: unknown) => {
          this.busy.set(false);
          input.checked = !enabled;
          this.error.set(errorMessage(ApiError.from(e).code));
        },
      });
  }

  protected aiStatus(settings: PlatformSettingsDto): string {
    const state = settings.ai_access_enabled ? 'Ouvert' : 'Coupé';
    return settings.updated_at ? `${state} depuis le ${this.dateFormat.format(new Date(settings.updated_at))}` : state;
  }
}
