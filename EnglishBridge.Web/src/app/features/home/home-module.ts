import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { SharedModule } from '../../shared/shared-module';
import { HomePage } from './home-page';

@NgModule({
  declarations: [HomePage],
  imports: [SharedModule, RouterModule.forChild([{ path: '', component: HomePage }])],
})
export class HomeModule {}
