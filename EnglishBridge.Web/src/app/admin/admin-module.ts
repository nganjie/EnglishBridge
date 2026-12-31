import { DragDropModule } from '@angular/cdk/drag-drop';
import { NgModule } from '@angular/core';
import { LayoutModule } from '../layout/layout-module';
import { SharedModule } from '../shared/shared-module';
import { AdminRoutingModule } from './admin-routing-module';
import { AuditLogPage } from './audit-log/audit-log-page';
import { ExerciseForm } from './exercises/exercise-form';
import { ExercisesPage } from './exercises/exercises-page';
import { ImportPage } from './import/import-page';
import { ItemForm } from './items/item-form';
import { ItemsPage } from './items/items-page';
import { AdminLayout } from './layout/admin-layout';
import { LessonForm } from './lessons/lesson-form';
import { LessonsPage } from './lessons/lessons-page';
import { OrganisationPage } from './organisation/organisation-page';
import { ReviewPage } from './review/review-page';
import { ResourceForm } from './resources/resource-form';
import { ResourcesPage } from './resources/resources-page';
import { SettingsPage } from './settings/settings-page';
import { UsersPage } from './users/users-page';
import { ThemeSelect } from './services/theme-select';
import { ImageField } from './image-field/image-field';

/** Espace d'administration du contenu, chargé à la demande sur /admin. */
@NgModule({
  declarations: [AdminLayout, OrganisationPage, ItemsPage, ItemForm, LessonsPage, LessonForm, ExercisesPage, ExerciseForm, ImportPage, AuditLogPage, ReviewPage, ThemeSelect, UsersPage, SettingsPage, ResourcesPage, ResourceForm, ImageField],
  imports: [SharedModule, LayoutModule, DragDropModule, AdminRoutingModule],
})
export class AdminModule {}
