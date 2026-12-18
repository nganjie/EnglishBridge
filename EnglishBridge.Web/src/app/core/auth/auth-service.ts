import { DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { Router } from '@angular/router';
import { Observable, catchError, finalize, firstValueFrom, map, of, shareReplay, tap } from 'rxjs';
import { ApiError } from '../api/api-error';
import { AccountApi } from './account-api';
import { ChangePasswordRequest, LoginRequest, ProfileDto, RegisterRequest, SessionDto, UpdateProfileRequest } from './account-models';

/** Le jeton (2 jours) est renouvelé quand il lui reste moins d'un jour. */
export const RENEW_BEFORE_MS = 24 * 3600 * 1000;

/** Clé du jeton dans le stockage du navigateur. */
export const SESSION_KEY = 'eb_session';

/**
 * Session de l'utilisateur : le seul jeton JWT (spec session-jwt), gardé dans `localStorage` avec
 * « Rester connecté », sinon dans `sessionStorage`. Il est rétabli au démarrage s'il est encore valable,
 * et renouvelé automatiquement un jour avant son expiration. Des appels simultanés partagent un seul
 * renouvellement.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly api = inject(AccountApi);
  private readonly router = inject(Router);
  private readonly session = signal<SessionDto | null>(null);
  private storage: Storage = localStorage;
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

  /** Au démarrage : rétablit la session gardée si le jeton est encore valable, sans jamais échouer. */
  async restore(): Promise<void> {
    const stored = readStored(localStorage) ?? readStored(sessionStorage);
    if (stored === null) {
      clearStored();
      return;
    }

    this.storage = stored.storage;
    this.open(stored.session);
    if (msLeft(stored.session) < RENEW_BEFORE_MS) {
      await firstValueFrom(this.refresh());
    }
  }

  login(request: LoginRequest): Observable<ProfileDto> {
    const storage = request.remember_me ? localStorage : sessionStorage;
    return this.api.login({ email: request.email, password: request.password }).pipe(map((session) => this.start(session, storage)));
  }

  register(request: RegisterRequest): Observable<ProfileDto> {
    return this.api.register(request).pipe(map((session) => this.start(session, localStorage)));
  }

  changePassword(request: ChangePasswordRequest): Observable<ProfileDto> {
    return this.api.changePassword(request).pipe(map((session) => this.open(session)));
  }

  updateProfile(request: UpdateProfileRequest): Observable<ProfileDto> {
    return this.api.updateProfile(request).pipe(
      tap((profile) => {
        const current = this.session();
        if (current !== null) {
          this.open({ ...current, profile });
        }
      }),
    );
  }

  deleteAccount(password: string): Observable<void> {
    return this.api.deleteAccount(password).pipe(tap(() => this.end()));
  }

  /** Déconnexion : le serveur refuse désormais ce jeton ; il est effacé du navigateur. */
  logout(): Promise<void> {
    return firstValueFrom(this.api.logout().pipe(catchError(() => of(undefined)))).then(() => this.end());
  }

  /** Session refusée par l'API (401) : fermée, retour à la connexion avec la page d'origine. */
  expire(): void {
    this.close();
    void this.router.navigate(['/connexion'], { queryParams: { returnUrl: this.router.url } });
  }

  /**
   * Renouvelle le jeton avec le jeton courant. Émet le nouveau jeton ; si le serveur refuse (jeton
   * expiré ou révoqué), la session est fermée et `null` est émis. Une erreur réseau garde la session.
   */
  refresh(): Observable<string | null> {
    this.pendingRefresh ??= this.api.refresh().pipe(
      map((session) => {
        this.open(session);
        return session.access_token;
      }),
      catchError((error: unknown) => {
        if (isRefused(error)) {
          this.close();
          return of(null);
        }

        return of(this.accessToken());
      }),
      finalize(() => (this.pendingRefresh = null)),
      shareReplay({ bufferSize: 1, refCount: false }),
    );
    return this.pendingRefresh;
  }

  private start(session: SessionDto, storage: Storage): ProfileDto {
    clearStored();
    this.storage = storage;
    return this.open(session);
  }

  private open(session: SessionDto): ProfileDto {
    this.session.set(session);
    this.storage.setItem(SESSION_KEY, JSON.stringify(session));
    this.schedule(session);
    return session.profile;
  }

  private end(): void {
    this.close();
    void this.router.navigateByUrl('/connexion');
  }

  private close(): void {
    this.clearTimer();
    this.session.set(null);
    clearStored();
  }

  private schedule(session: SessionDto): void {
    this.clearTimer();
    const delay = Math.max(msLeft(session) - RENEW_BEFORE_MS, 0);
    this.timer = setTimeout(() => this.refresh().subscribe(), delay);
  }

  private clearTimer(): void {
    if (this.timer !== null) {
      clearTimeout(this.timer);
      this.timer = null;
    }
  }
}

function msLeft(session: SessionDto): number {
  return new Date(session.expires_at).getTime() - Date.now();
}

/** Jeton gardé dans ce stockage, s'il est lisible et encore valable. */
function readStored(storage: Storage): { session: SessionDto; storage: Storage } | null {
  try {
    const raw = storage.getItem(SESSION_KEY);
    if (raw === null) {
      return null;
    }

    const session = JSON.parse(raw) as SessionDto;
    return typeof session.access_token === 'string' && msLeft(session) > 0 ? { session, storage } : null;
  } catch {
    return null;
  }
}

function clearStored(): void {
  localStorage.removeItem(SESSION_KEY);
  sessionStorage.removeItem(SESSION_KEY);
}

function isRefused(error: unknown): boolean {
  const status = error instanceof ApiError ? error.status : error instanceof HttpErrorResponse ? error.status : 0;
  return status === 401 || status === 403;
}
