import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';

// Un module par fonctionnalité, chargé à la demande.
const routes: Routes = [
  { path: '', loadChildren: () => import('./features/home/home-module').then((m) => m.HomeModule) },
  { path: 'admin', loadChildren: () => import('./admin/admin-module').then((m) => m.AdminModule) },
  { path: '**', redirectTo: '' },
];

@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule],
})
export class AppRoutingModule {}
