import { HttpErrorResponse, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, switchMap, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { isSessionRoute } from './account-api';
import { AuthService } from './auth-service';

/**
 * Requêtes vers l'API : ajoute le jeton d'accès et `X-Requested-With` (exigé par les routes à cookie), et
 * envoie les cookies (`withCredentials`), l'API pouvant être sur un autre sous-domaine que l'application.
 * Sur un 401, renouvelle le jeton une fois (renouvellement partagé) et rejoue la requête ;
 * si la session est perdue, renvoie vers la connexion avec la page d'origine.
 */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith(environment.apiBaseUrl)) {
    return next(request);
  }

  const auth = inject(AuthService);
  const router = inject(Router);
  const send = (token: string | null) => next(withHeaders(request, token));

  return send(auth.accessToken()).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse) || error.status !== 401 || isSessionRoute(request.url)) {
        return throwError(() => error);
      }

      return auth.refresh().pipe(
        switchMap((token) => {
          if (token === null) {
            void router.navigate(['/connexion'], { queryParams: { returnUrl: router.url } });
            return throwError(() => error);
          }

          return send(token);
        }),
      );
    }),
  );
};

function withHeaders(request: HttpRequest<unknown>, token: string | null): HttpRequest<unknown> {
  const setHeaders: Record<string, string> = { 'X-Requested-With': 'XMLHttpRequest' };
  if (token !== null && !isSessionRoute(request.url)) {
    setHeaders['Authorization'] = `Bearer ${token}`;
  }

  return request.clone({ setHeaders, withCredentials: true });
}
