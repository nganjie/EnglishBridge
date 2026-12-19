import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { AuditLogPage } from './audit-log/audit-log-page';
import { ExercisesPage } from './exercises/exercises-page';
import { ImportPage } from './import/import-page';
import { ItemsPage } from './items/items-page';
import { AdminLayout } from './layout/admin-layout';
import { LessonsPage } from './lessons/lessons-page';
import { OrganisationPage } from './organisation/organisation-page';
import { ResourcesPage } from './resources/resources-page';
import { ReviewPage } from './review/review-page';
import { SettingsPage } from './settings/settings-page';
import { UsersPage } from './users/users-page';

const routes: Routes = [
  {
    path: '',
    component: AdminLayout,
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'review' },
      { path: 'review', component: ReviewPage, title: 'À valider · EnglishBridge' },
      { path: 'organisation', component: OrganisationPage, title: 'Organisation · EnglishBridge' },
      { path: 'items', component: ItemsPage, title: 'Éléments · EnglishBridge' },
      { path: 'lessons', component: LessonsPage, title: 'Mini-cours · EnglishBridge' },
      { path: 'exercises', component: ExercisesPage, title: 'Exercices · EnglishBridge' },
      { path: 'resources', component: ResourcesPage, title: 'Ressources · EnglishBridge' },
      { path: 'import', component: ImportPage, title: 'Import · EnglishBridge' },
      { path: 'audit-log', component: AuditLogPage, title: 'Journal · EnglishBridge' },
      { path: 'users', component: UsersPage, title: 'Comptes · EnglishBridge' },
      { path: 'settings', component: SettingsPage, title: 'Réglages · EnglishBridge' },
    ],
  },
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule],
})
export class AdminRoutingModule {}
