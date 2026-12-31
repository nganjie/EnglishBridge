import { NgModule } from '@angular/core';
import { RouterModule, Routes, UrlSegment } from '@angular/router';
import { adminGuard, learnerGuard } from './core/auth/auth-guards';
import { DESIGN_ROUTES } from './design/design-routes';
import { Shell } from './layout/shell/shell';

// Un module par fonctionnalité, chargé à la demande.
// L'espace apprenant (compte connecté) est affiché dans la structure commune (Shell) ;
// l'administration (rôle Admin) a la sienne.
// Connexion, inscription, mot de passe temporaire ou oublié : hors de la structure, gardés dans AccountModule.
const ACCOUNT_PATHS = new Set(['connexion', 'inscription', 'nouveau-mot-de-passe', 'mot-de-passe-oublie', 'reinitialiser-mot-de-passe']);
const accountMatcher = (segments: UrlSegment[]) => (ACCOUNT_PATHS.has(segments[0]?.path ?? '') ? { consumed: [] } : null);

const routes: Routes = [
  { matcher: accountMatcher, loadChildren: () => import('./features/account/account-module').then((m) => m.AccountModule) },
  {
    path: '',
    component: Shell,
    canActivate: [learnerGuard],
    children: [
      { path: '', loadChildren: () => import('./features/catalog/catalog-module').then((m) => m.CatalogModule) },
      { path: 'themes/:id', loadChildren: () => import('./features/theme/theme-module').then((m) => m.ThemeModule) },
      { path: 'tests', loadChildren: () => import('./features/tests/tests-module').then((m) => m.TestsModule) },
      { path: 'session', loadChildren: () => import('./features/study/study-module').then((m) => m.StudyModule) },
      { path: 'reviser', loadChildren: () => import('./features/practice/practice-module').then((m) => m.PracticeModule) },
      { path: 'ecrire', loadChildren: () => import('./features/writing/writing-module').then((m) => m.WritingModule) },
      { path: 'immersion', loadChildren: () => import('./features/immersion/immersion-module').then((m) => m.ImmersionModule) },
      { path: 'parler', loadChildren: () => import('./features/conversation/conversation-module').then((m) => m.ConversationModule) },
      { path: 'progression', loadChildren: () => import('./features/progress/progress-module').then((m) => m.ProgressModule) },
      { path: 'profil', loadChildren: () => import('./features/profile/profile-module').then((m) => m.ProfileModule) },
    ],
  },
  { path: 'admin', canActivate: [adminGuard], loadChildren: () => import('./admin/admin-module').then((m) => m.AdminModule) },
  // Vitrine du système de design : développement seulement.
  ...DESIGN_ROUTES,
  { path: '**', redirectTo: '' },
];

@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule],
})
export class AppRoutingModule {}
