import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, Validators } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { PASSWORD_MIN_LENGTH, samePasswords } from '../../core/auth/password-rules';
import { RecoveryApi } from './recovery-api';

type Mode = 'forgot' | 'reset';

/**
 * Mot de passe oublié (spec mot-de-passe-oublie) : demande du lien par e-mail (/mot-de-passe-oublie),
 * puis choix du nouveau mot de passe avec le jeton du lien (/reinitialiser-mot-de-passe?token=…).
 */
@Component({
  selector: 'app-recovery-page',
  standalone: false,
  templateUrl: './recovery-page.html',
  styleUrl: './password-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RecoveryPage {
  private readonly api = inject(RecoveryApi);
  private readonly route = inject(ActivatedRoute);
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly mode = (this.route.snapshot.data['mode'] as Mode | undefined) ?? 'forgot';
  protected readonly token = this.route.snapshot.queryParamMap.get('token') ?? '';
  protected readonly minLength = PASSWORD_MIN_LENGTH;

  protected readonly emailForm = this.fb.group({ email: ['', [Validators.required, Validators.email]] });
  protected readonly passwordForm = this.fb.group(
    {
      next: ['', [Validators.required, Validators.minLength(PASSWORD_MIN_LENGTH)]],
      confirm: ['', Validators.required],
    },
    { validators: samePasswords },
  );

  protected readonly submitting = signal(false);
  protected readonly submitted = signal(false);
  protected readonly done = signal(false);
  protected readonly serverError = signal<string | null>(null);

  protected requestLink(): void {
    this.submitted.set(true);
    this.serverError.set(null);
    if (this.emailForm.invalid || this.submitting()) {
      return;
    }

    this.submitting.set(true);
    this.api.forgotPassword(this.emailForm.getRawValue().email.trim()).subscribe({
      next: () => this.finish(),
      error: (error: unknown) => this.fail(error),
    });
  }

  protected reset(): void {
    this.submitted.set(true);
    this.serverError.set(null);
    if (this.passwordForm.invalid || this.submitting()) {
      return;
    }

    this.submitting.set(true);
    this.api.resetPassword(this.token, this.passwordForm.getRawValue().next).subscribe({
      next: () => this.finish(),
      error: (error: unknown) => this.fail(error),
    });
  }

  private finish(): void {
    this.submitting.set(false);
    this.done.set(true);
  }

  private fail(error: unknown): void {
    this.submitting.set(false);
    this.serverError.set(errorMessage(ApiError.from(error).code));
  }
}
