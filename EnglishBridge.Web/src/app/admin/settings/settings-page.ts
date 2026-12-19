import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, Validators } from '@angular/forms';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { AdminSettingsService, PlatformLimits, PlatformSettingsDto } from '../services/admin-settings-service';

type LimitField = Exclude<keyof PlatformLimits, 'default_accent'>;

/** Réglages de la plateforme : accès de l'IA (spec acces-ia) et limites (spec reglages-plateforme). */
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
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly settings = signal<PlatformSettingsDto | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly saved = signal(false);
  protected readonly busy = signal<'ai' | 'limits' | null>(null);
  private readonly dateFormat = new Intl.DateTimeFormat('fr-FR', { dateStyle: 'short', timeStyle: 'short' });

  protected readonly form = this.fb.group({
    new_items_per_day: [10, [Validators.required, Validators.min(1), Validators.max(50)]],
    max_reviews_per_day: [100, [Validators.required, Validators.min(10), Validators.max(1000)]],
    daily_corrections: [10, [Validators.required, Validators.min(0), Validators.max(100)]],
    daily_conversation_messages: [60, [Validators.required, Validators.min(0), Validators.max(500)]],
    default_accent: ['en-GB' as PlatformLimits['default_accent']],
  });

  protected readonly fields: readonly { name: LimitField; label: string; min: number; max: number }[] = [
    { name: 'new_items_per_day', label: 'Nouveaux mots par jour', min: 1, max: 50 },
    { name: 'max_reviews_per_day', label: 'Révisions par jour au plus', min: 10, max: 1000 },
    { name: 'daily_corrections', label: 'Corrections d’écrits par jour', min: 0, max: 100 },
    { name: 'daily_conversation_messages', label: 'Répliques de conversation par jour', min: 0, max: 500 },
  ];

  constructor() {
    this.service
      .get()
      .pipe(takeUntilDestroyed())
      .subscribe({
        next: (settings) => this.show(settings),
        error: (e: unknown) => this.error.set(errorMessage(ApiError.from(e).code)),
      });
  }

  protected setAiAccess(input: HTMLInputElement): void {
    const enabled = input.checked;
    this.busy.set('ai');
    this.error.set(null);
    this.service
      .setAiAccess(enabled)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (settings) => {
          this.busy.set(null);
          this.settings.set(settings);
        },
        error: (e: unknown) => {
          this.busy.set(null);
          input.checked = !enabled;
          this.error.set(errorMessage(ApiError.from(e).code));
        },
      });
  }

  protected setAccent(accent: PlatformLimits['default_accent']): void {
    this.form.controls.default_accent.setValue(accent);
    this.form.markAsDirty();
    this.saved.set(false);
  }

  protected resetToDefaults(): void {
    const defaults = this.settings()?.defaults;
    if (defaults) {
      this.form.setValue(defaults);
      this.form.markAsDirty();
      this.saved.set(false);
    }
  }

  protected saveLimits(): void {
    if (this.form.invalid || this.busy()) {
      this.form.markAllAsTouched();
      return;
    }

    this.busy.set('limits');
    this.error.set(null);
    this.saved.set(false);
    this.service
      .saveLimits(this.form.getRawValue())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (settings) => {
          this.busy.set(null);
          this.show(settings);
          this.saved.set(true);
        },
        error: (e: unknown) => {
          this.busy.set(null);
          this.error.set(errorMessage(ApiError.from(e).code));
        },
      });
  }

  protected aiStatus(settings: PlatformSettingsDto): string {
    const state = settings.ai_access_enabled ? 'Ouvert' : 'Coupé';
    return settings.updated_at ? `${state} depuis le ${this.dateFormat.format(new Date(settings.updated_at))}` : state;
  }

  protected invalid(name: LimitField): boolean {
    const control = this.form.controls[name];
    return control.invalid && control.touched;
  }

  private show(settings: PlatformSettingsDto): void {
    this.settings.set(settings);
    this.form.setValue(settings.limits);
    this.form.markAsPristine();
  }
}
