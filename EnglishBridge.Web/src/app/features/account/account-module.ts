import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { LucideMail } from '@lucide/angular';
import { guestGuard, learnerGuard } from '../../core/auth/auth-guards';
import { SharedModule } from '../../shared/shared-module';
import { AuthPage } from './auth-page';
import { PasswordPage } from './password-page';

/**
 * Connexion, inscription et mot de passe temporaire : écrans hors de la structure de l'application.
 * Routes /connexion, /inscription (même écran, `data.mode`) et /nouveau-mot-de-passe (voir app-routing-module).
 */
@NgModule({
  declarations: [AuthPage, PasswordPage],
  imports: [
    SharedModule,
    LucideMail,
    RouterModule.forChild([
      { path: 'connexion', component: AuthPage, canActivate: [guestGuard], data: { mode: 'login' }, title: 'Connexion · EnglishBridge' },
      { path: 'inscription', component: AuthPage, canActivate: [guestGuard], data: { mode: 'register' }, title: 'Inscription · EnglishBridge' },
      { path: 'nouveau-mot-de-passe', component: PasswordPage, canActivate: [learnerGuard], title: 'Nouveau mot de passe · EnglishBridge' },
    ]),
  ],
})
export class AccountModule {}

