import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { LucideMail } from '@lucide/angular';
import { guestGuard, learnerGuard } from '../../core/auth/auth-guards';
import { SharedModule } from '../../shared/shared-module';
import { AuthPage } from './auth-page';
import { PasswordPage } from './password-page';
import { RecoveryPage } from './recovery-page';

/**
 * Connexion, inscription et mot de passe temporaire : écrans hors de la structure de l'application.
 * Routes /connexion, /inscription (même écran, `data.mode`), /nouveau-mot-de-passe, /mot-de-passe-oublie et
 * /reinitialiser-mot-de-passe (même écran, `data.mode`) ; voir app-routing-module.
 */
@NgModule({
  declarations: [AuthPage, PasswordPage, RecoveryPage],
  imports: [
    SharedModule,
    LucideMail,
    RouterModule.forChild([
      { path: 'connexion', component: AuthPage, canActivate: [guestGuard], data: { mode: 'login' }, title: 'Connexion · EnglishBridge' },
      { path: 'inscription', component: AuthPage, canActivate: [guestGuard], data: { mode: 'register' }, title: 'Inscription · EnglishBridge' },
      { path: 'nouveau-mot-de-passe', component: PasswordPage, canActivate: [learnerGuard], title: 'Nouveau mot de passe · EnglishBridge' },
      { path: 'mot-de-passe-oublie', component: RecoveryPage, canActivate: [guestGuard], data: { mode: 'forgot' }, title: 'Mot de passe oublié · EnglishBridge' },
      { path: 'reinitialiser-mot-de-passe', component: RecoveryPage, data: { mode: 'reset' }, title: 'Nouveau mot de passe · EnglishBridge' },
    ]),
  ],
})
export class AccountModule {}

