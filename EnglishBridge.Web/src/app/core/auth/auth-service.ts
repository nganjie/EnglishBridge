import { DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, catchError, finalize, firstValueFrom, map, of, shareReplay, tap } from 'rxjs';
import { AccountApi } from './account-api';
import { ChangePasswordRequest, LoginRequest, ProfileDto, RegisterRequest, SessionDto, UpdateProfileRequest } from './account-models';

/** Marge avant l'expiration du jeton d'accès à laquelle il est renouvelé. */
export const REFRESH_MARGIN_MS = 5 * 60 * 1000;

/**
 * Session de l'utilisateur. Le jeton d'accès (2 jours) reste en mémoire ; il est renouvelé
 * automatiquement : au démarrage (le cookie de renouvellement rétablit la session), peu avant son
 * expiration, et sur un 401 (intercepteur). Des requêtes simultanées partagent un seul renouvellement.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly api = inject(AccountApi);
  private readonly router = inject(Router);
  private readonly session = signal<SessionDto | null>(null);
  private pendingRefresh: Observable<string | null> | null = null;
  private timer: ReturnType<typeof setTimeout> | null = null;

  readonly profile = computed<ProfileDto | null>(() => this.session()?.profile ?? null);
  readonly isAuthenticated = computed(() => this.session() !== null);
  readonly isAdmin = computed(() => this.profile()?.roles.includes('Admin') ?? false);

  constructor() {
    inject(DestroyRef).onDestroy(() => this.clearTimer());
  }

  /** Jeton d'accès courant, ou `null` sans session. */
  accessToken(): string | null {
    return this.session()?.access_token ?? null;
  }

  /** Au démarrage de l'application : tente de rétablir la session, sans jamais échouer. */
  restore(): Promise<void> {
    return firstValueFrom(this.refresh()).then(() => undefined);
  }

  login(request: LoginRequest): Observable<ProfileDto> {
    return this.api.login(request).pipe(map((session) => this.open(session)));
  }

  register(request: RegisterRequest): Observable<ProfileDto> {
    return this.api.register(request).pipe(map((session) => this.open(session)));
  }

  changePassword(request: ChangePasswordRequest): Observable<ProfileDto> {
    return this.api.changePassword(request).pipe(map((session) => this.open(session)));
  }

  updateProfile(request: UpdateProfileRequest): Observable<ProfileDto> {
    return this.api.updateProfile(request).pipe(
      tap((profile) => this.session.update((s) => (s ? { ...s, profile } : s))),
    );
  }

  deleteAccount(password: string): Observable<void> {
    return this.api.deleteAccount(password).pipe(tap(() => this.end()));
  }

  /** Ferme la session (cookie révoqué côté serveur) et revient à la connexion. */
  logout(): Promise<void> {
    return firstValueFrom(this.api.logout().pipe(catchError(() => of(undefined)))).then(() => this.end());
  }

  /**
   * Renouvelle le jeton d'accès avec le cookie. Émet le nouveau jeton, ou `null` si la session
   * ne peut pas être rétablie (elle est alors fermée). Un seul appel à la fois.
   */
  refresh(): Observable<string | null> {
    this.pendingRefresh ??= this.api.refresh().pipe(
      map((session) => {
        this.open(session);
        return session.access_token;
      }),
      catchError(() => {
        this.close();
        return of(null);
      }),
      finalize(() => (this.pendingRefresh = null)),
      shareReplay({ bufferSize: 1, refCount: false }),
    );
    return this.pendingRefresh;
  }

  private open(session: SessionDto): ProfileDto {
    this.session.set(session);
    this.schedule(session.expires_at);
    return session.profile;
  }

  private end(): void {
    this.close();
    void this.router.navigateByUrl('/connexion');
  }

  private close(): void {
    this.clearTimer();
    this.session.set(null);
  }

  private schedule(expiresAt: string): void {
    this.clearTimer();
    const delay = Math.max(new Date(expiresAt).getTime() - Date.now() - REFRESH_MARGIN_MS, 0);
    this.timer = setTimeout(() => this.refresh().subscribe(), delay);
  }

  private clearTimer(): void {
    if (this.timer !== null) {
      clearTimeout(this.timer);
      this.timer = null;
    }
  }
}
