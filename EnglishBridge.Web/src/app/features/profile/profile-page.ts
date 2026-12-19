import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, Validators } from '@angular/forms';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { CEFR_LEVEL_LABELS, CEFR_LEVELS, CefrLevel } from '../../core/api/content-models';
import { AccountApi } from '../../core/auth/account-api';
import { AuthService } from '../../core/auth/auth-service';
import { datedFileName, downloadJson } from '../../core/download';
import { PASSWORD_MIN_LENGTH, samePasswords } from '../../core/auth/password-rules';

type Feedback = { kind: 'success' | 'danger'; message: string } | null;

/** Profil : nom et niveau, mot de passe, déconnexion et suppression du compte (spec comptes, C9). */
@Component({
  selector: 'app-profile-page',
  standalone: false,
  templateUrl: './profile-page.html',
  styleUrl: './profile-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProfilePage {
  private readonly auth = inject(AuthService);
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly account = inject(AccountApi);

  protected readonly me = this.auth.profile;
  protected readonly isAdmin = this.auth.isAdmin;
  protected readonly levels = CEFR_LEVELS.map((code) => ({ code, label: CEFR_LEVEL_LABELS[code] }));
  protected readonly levelLabel = computed(() => {
    const level = this.me()?.starting_level;
    return level ? `Niveau ${level.toUpperCase()} · ${CEFR_LEVEL_LABELS[level]}` : '';
  });
  protected readonly minLength = PASSWORD_MIN_LENGTH;

  protected readonly profileForm = this.fb.group({
    displayName: [this.me()?.display_name ?? '', [Validators.required, Validators.maxLength(60)]],
    level: [this.me()?.starting_level ?? ('a1' as CefrLevel)],
  });
  protected readonly passwordForm = this.fb.group(
    {
      current: ['', Validators.required],
      next: ['', [Validators.required, Validators.minLength(PASSWORD_MIN_LENGTH)]],
      confirm: ['', Validators.required],
    },
    { validators: samePasswords },
  );
  protected readonly deleteForm = this.fb.group({ password: ['', Validators.required] });

  protected readonly profileFeedback = signal<Feedback>(null);
  protected readonly passwordFeedback = signal<Feedback>(null);
  protected readonly deleteError = signal<string | null>(null);
  protected readonly passwordSubmitted = signal(false);
  protected readonly confirmingDelete = signal(false);
  protected readonly busy = signal<'profile' | 'password' | 'delete' | 'export' | null>(null);
  protected readonly exportError = signal<string | null>(null);

  protected saveProfile(): void {
    this.profileFeedback.set(null);
    if (this.profileForm.invalid || this.busy()) {
      this.profileForm.markAllAsTouched();
      return;
    }

    const { displayName, level } = this.profileForm.getRawValue();
    this.busy.set('profile');
    this.auth.updateProfile({ display_name: displayName.trim(), starting_level: level }).subscribe({
      next: () => {
        this.busy.set(null);
        this.profileForm.markAsPristine();
        this.profileFeedback.set({ kind: 'success', message: 'Profil enregistré.' });
      },
      error: (error: unknown) => {
        this.busy.set(null);
        this.profileFeedback.set({ kind: 'danger', message: errorMessage(ApiError.from(error).code) });
      },
    });
  }

  protected changePassword(): void {
    this.passwordSubmitted.set(true);
    this.passwordFeedback.set(null);
    if (this.passwordForm.invalid || this.busy()) {
      return;
    }

    const { current, next } = this.passwordForm.getRawValue();
    this.busy.set('password');
    this.auth.changePassword({ current_password: current, new_password: next }).subscribe({
      next: () => {
        this.busy.set(null);
        this.passwordSubmitted.set(false);
        this.passwordForm.reset();
        this.passwordFeedback.set({ kind: 'success', message: 'Mot de passe changé. Tes autres appareils sont déconnectés.' });
      },
      error: (error: unknown) => {
        this.busy.set(null);
        this.passwordFeedback.set({ kind: 'danger', message: errorMessage(ApiError.from(error).code) });
      },
    });
  }

  protected exportData(): void {
    if (this.busy()) {
      return;
    }
    this.busy.set('export');
    this.exportError.set(null);
    this.account.exportData().subscribe({
      next: (data) => {
        this.busy.set(null);
        downloadJson(data, datedFileName('englishbridge-mes-donnees'));
      },
      error: (error: unknown) => {
        this.busy.set(null);
        this.exportError.set(errorMessage(ApiError.from(error).code));
      },
    });
  }

  protected logout(): void {
    void this.auth.logout();
  }

  protected cancelDelete(): void {
    this.confirmingDelete.set(false);
    this.deleteForm.reset();
    this.deleteError.set(null);
  }

  protected deleteAccount(): void {
    this.deleteError.set(null);
    if (this.deleteForm.invalid || this.busy()) {
      return;
    }

    this.busy.set('delete');
    this.auth.deleteAccount(this.deleteForm.getRawValue().password).subscribe({
      error: (error: unknown) => {
        this.busy.set(null);
        this.deleteError.set(errorMessage(ApiError.from(error).code));
      },
    });
  }
}
