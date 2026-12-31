import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiError } from '../../core/api/api-error';
import { ApiResponse } from '../../core/api/models';

/** Mot de passe oublié (spec mot-de-passe-oublie) : chargé avec AccountModule, hors du bundle initial. */
@Injectable({ providedIn: 'root' })
export class RecoveryApi {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/account`;

  /** Demande un lien de réinitialisation par e-mail ; même réponse que le compte existe ou non. */
  forgotPassword(email: string): Observable<void> {
    return this.send(`${this.base}/forgot-password`, { email });
  }

  /** Nouveau mot de passe avec le jeton du lien reçu par e-mail. */
  resetPassword(token: string, newPassword: string): Observable<void> {
    return this.send(`${this.base}/reset-password`, { token, new_password: newPassword });
  }

  private send(url: string, body: object): Observable<void> {
    return this.http.post<ApiResponse>(url, body).pipe(
      map(() => undefined),
      catchError((error: unknown) => throwError(() => ApiError.from(error))),
    );
  }
}
