import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiError } from '../api/api-error';
import { ApiResponse } from '../api/models';
import { ChangePasswordRequest, LoginRequest, ProfileDto, RegisterRequest, SessionDto, UpdateProfileRequest } from './account-models';

/** Routes `/api/account/*`. La session est le seul jeton JWT, envoyé par l'intercepteur. */
@Injectable({ providedIn: 'root' })
export class AccountApi {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/account`;

  register(request: RegisterRequest): Observable<SessionDto> {
    return unwrap(this.http.post<ApiResponse<SessionDto>>(`${this.base}/register`, request));
  }

  login(request: Omit<LoginRequest, 'remember_me'>): Observable<SessionDto> {
    return unwrap(this.http.post<ApiResponse<SessionDto>>(`${this.base}/login`, request));
  }

  refresh(): Observable<SessionDto> {
    return unwrap(this.http.post<ApiResponse<SessionDto>>(`${this.base}/refresh`, null));
  }

  logout(): Observable<void> {
    return unwrap(this.http.post<ApiResponse>(`${this.base}/logout`, null), true).pipe(map(() => undefined));
  }

  updateProfile(request: UpdateProfileRequest): Observable<ProfileDto> {
    return unwrap(this.http.put<ApiResponse<ProfileDto>>(`${this.base}/me`, request));
  }

  changePassword(request: ChangePasswordRequest): Observable<SessionDto> {
    return unwrap(this.http.put<ApiResponse<SessionDto>>(`${this.base}/password`, request));
  }

  /** Mes données en JSON lisible (spec export, EX4). */
  exportData(): Observable<unknown> {
    return unwrap(this.http.get<ApiResponse<unknown>>(`${this.base}/export`));
  }

  deleteAccount(password: string): Observable<void> {
    return unwrap(this.http.delete<ApiResponse>(`${this.base}/me`, { body: { password } }), true).pipe(map(() => undefined));
  }
}

/** Routes qui ouvrent une session : envoyées sans jeton. */
export function opensSession(url: string): boolean {
  return /\/api\/account\/(login|register)$/.test(url);
}

/** Routes de session : leur 401 est traité par `AuthService`, pas par l'intercepteur. */
export function isSessionRoute(url: string): boolean {
  return /\/api\/account\/(login|register|refresh|logout)$/.test(url);
}

function unwrap<T>(request: Observable<ApiResponse<T>>, allowEmpty = false): Observable<T> {
  return request.pipe(
    map((response) => {
      if (!response.success || (!allowEmpty && response.data == null)) {
        throw new ApiError(response.error_code ?? 'server.unexpected', 200);
      }

      return response.data as T;
    }),
    catchError((error: unknown) => throwError(() => ApiError.from(error))),
  );
}
