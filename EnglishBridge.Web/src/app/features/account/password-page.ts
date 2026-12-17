import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { AbstractControl, NonNullableFormBuilder, ValidationErrors, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { AuthService } from '../../core/auth/auth-service';
import { PASSWORD_MIN_LENGTH } from './auth-page';

/** Mot de passe temporaire donné par un admin : il doit être remplacé avant d'aller plus loin. */
@Component({
  selector: 'app-password-page',
  standalone: false,
  templateUrl: './password-page.html',
  styleUrl: './password-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PasswordPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly minLength = PASSWORD_MIN_LENGTH;
  protected readonly form = inject(NonNullableFormBuilder).group(
    {
      current: ['', Validators.required],
      next: ['', [Validators.required, Validators.minLength(PASSWORD_MIN_LENGTH)]],
      confirm: ['', Validators.required],
    },
    { validators: samePasswords },
  );

  protected readonly submitting = signal(false);
  protected readonly submitted = signal(false);
  protected readonly serverError = signal<string | null>(null);

  protected submit(): void {
    this.submitted.set(true);
    this.serverError.set(null);
    if (this.form.invalid || this.submitting()) {
      return;
    }

    const { current, next } = this.form.getRawValue();
    this.submitting.set(true);
    this.auth.changePassword({ current_password: current, new_password: next }).subscribe({
      next: () => void this.router.navigateByUrl('/'),
      error: (error: unknown) => {
        this.submitting.set(false);
        this.serverError.set(errorMessage(ApiError.from(error).code));
      },
    });
  }

  protected logout(): void {
    void this.auth.logout();
  }
}

export function samePasswords(group: AbstractControl): ValidationErrors | null {
  return group.get('next')?.value === group.get('confirm')?.value ? null : { mismatch: true };
}
