import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';

// Un module par fonctionnalité, chargé à la demande.
const routes: Routes = [
  { path: '', loadChildren: () => import('./features/catalog/catalog-module').then((m) => m.CatalogModule) },
  { path: 'themes/:id', loadChildren: () => import('./features/theme/theme-module').then((m) => m.ThemeModule) },
  { path: 'admin', loadChildren: () => import('./admin/admin-module').then((m) => m.AdminModule) },
  { path: '**', redirectTo: '' },
];

@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule],
})
export class AppRoutingModule {}
