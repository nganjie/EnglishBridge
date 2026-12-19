import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { SharedModule } from '../../shared/shared-module';
import { ImmersionPage } from './immersion-page';
import { ResourcePage } from './resource-page';
import { SavedWords } from './saved-words';

@NgModule({
  declarations: [ImmersionPage, ResourcePage, SavedWords],
  imports: [
    SharedModule,
    RouterModule.forChild([
      { path: '', component: ImmersionPage },
      { path: ':id', component: ResourcePage },
    ]),
  ],
})
export class ImmersionModule {}
