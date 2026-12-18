import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { isSessionRoute, opensSession } from './account-api';
import { AuthService } from './auth-service';

/**
 * Requêtes vers l'API : ajoute le jeton (`Authorization: Bearer`), sauf à la connexion et à l'inscription.
 * Sur un 401, la session est fermée et l'utilisateur revient à la connexion avec la page d'origine.
 */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith(environment.apiBaseUrl)) {
    return next(request);
  }

  const auth = inject(AuthService);
  const token = auth.accessToken();
  const authorized = token !== null && !opensSession(request.url)
    ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : request;

  return next(authorized).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse && error.status === 401 && !isSessionRoute(request.url) && auth.isAuthenticated()) {
        auth.expire();
      }

      return throwError(() => error);
    }),
  );
};
