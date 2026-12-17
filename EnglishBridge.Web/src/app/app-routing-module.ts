import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';

// Les modules de fonctionnalité s'ajoutent ici, chargés à la demande :
// { path: 'review', loadChildren: () => import('./features/review/review-module').then((m) => m.ReviewModule) }
const routes: Routes = [];

@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule],
})
export class AppRoutingModule {}
