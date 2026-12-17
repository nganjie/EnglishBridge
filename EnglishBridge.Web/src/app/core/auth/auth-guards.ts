import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth-service';

const PASSWORD_ROUTE = '/nouveau-mot-de-passe';

/** Espace apprenant : un compte connecté. Un mot de passe temporaire doit d'abord être changé. */
export const learnerGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  if (!auth.isAuthenticated()) {
    return router.createUrlTree(['/connexion'], { queryParams: { returnUrl: state.url } });
  }

  if (auth.profile()?.must_change_password && !state.url.startsWith(PASSWORD_ROUTE)) {
    return router.createUrlTree([PASSWORD_ROUTE]);
  }

  return true;
};

/** Administration : rôle Admin. Un apprenant revient à l'accueil. */
export const adminGuard: CanActivateFn = (route, state) => {
  const learner = learnerGuard(route, state);
  if (learner !== true) {
    return learner;
  }

  return inject(AuthService).isAdmin() ? true : inject(Router).createUrlTree(['/']);
};

/** Connexion et inscription : un compte déjà connecté va à l'accueil. */
export const guestGuard: CanActivateFn = () =>
  inject(AuthService).isAuthenticated() ? inject(Router).createUrlTree(['/']) : true;
