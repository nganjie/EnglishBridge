import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { CEFR_LEVEL_LABELS, CEFR_LEVELS, CefrLevel } from '../../core/api/content-models';
import { AuthService } from '../../core/auth/auth-service';
import { PASSWORD_MIN_LENGTH } from '../../core/auth/password-rules';

export type AuthMode = 'login' | 'register';


/** Connexion et inscription (même écran, deux onglets). Après succès : retour à la page demandée. */
@Component({
  selector: 'app-auth-page',
  standalone: false,
  templateUrl: './auth-page.html',
  styleUrl: './auth-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AuthPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly mode: AuthMode = this.route.snapshot.data['mode'] === 'register' ? 'register' : 'login';
  protected readonly returnUrl = safeReturnUrl(this.route.snapshot.queryParamMap.get('returnUrl'));
  protected readonly levels = CEFR_LEVELS.map((code) => ({ code, label: CEFR_LEVEL_LABELS[code] }));
  protected readonly minLength = PASSWORD_MIN_LENGTH;

  protected readonly form = this.fb.group({
    displayName: ['', this.mode === 'register' ? [Validators.required, Validators.maxLength(60)] : []],
    email: ['', [Validators.required, Validators.email]],
    password: ['', this.mode === 'register' ? [Validators.required, Validators.minLength(PASSWORD_MIN_LENGTH)] : [Validators.required]],
    level: ['a1' as CefrLevel],
    rememberMe: [true],
  });

  protected readonly submitting = signal(false);
  protected readonly serverError = signal<string | null>(null);
  protected readonly submitted = signal(false);

  protected readonly heading = this.mode === 'register' ? 'Crée ton compte' : 'Bon retour !';
  protected readonly sub =
    this.mode === 'register' ? 'Quelques secondes, et ta première révision t’attend.' : 'Connecte-toi pour reprendre où tu t’es arrêté.';
  protected readonly cta = computed(() =>
    this.submitting() ? 'Un instant…' : this.mode === 'register' ? 'Créer mon compte' : 'Se connecter',
  );

  protected showError(control: 'displayName' | 'email' | 'password'): boolean {
    const c = this.form.controls[control];
    return c.invalid && (c.touched || this.submitted());
  }

  protected submit(): void {
    this.submitted.set(true);
    this.serverError.set(null);
    if (this.form.invalid || this.submitting()) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const request =
      this.mode === 'register'
        ? this.auth.register({ email: value.email.trim(), display_name: value.displayName.trim(), password: value.password, starting_level: value.level })
        : this.auth.login({ email: value.email.trim(), password: value.password, remember_me: value.rememberMe });

    this.submitting.set(true);
    request.subscribe({
      next: (profile) => {
        // Après l'inscription sans page demandée, le test de positionnement est proposé (spec tests-positionnement-niveau, P1).
        const welcome = this.mode === 'register' && this.returnUrl === '/';
        const target = profile.must_change_password ? '/nouveau-mot-de-passe' : welcome ? '/tests/positionnement?bienvenue=1' : this.returnUrl;
        void this.router.navigateByUrl(target);
      },
      error: (error: unknown) => {
        this.submitting.set(false);
        this.serverError.set(errorMessage(ApiError.from(error).code));
      },
    });
  }
}

/** N'accepte qu'un chemin interne : pas de redirection vers un autre site après connexion. */
export function safeReturnUrl(value: string | null): string {
  return value && value.startsWith('/') && !value.startsWith('//') ? value : '/';
}
