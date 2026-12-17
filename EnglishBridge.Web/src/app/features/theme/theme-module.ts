import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { SharedModule } from '../../shared/shared-module';
import { ItemRow } from './item-row';
import { ThemePage } from './theme-page';

@NgModule({
  declarations: [ThemePage, ItemRow],
  imports: [SharedModule, RouterModule.forChild([{ path: '', component: ThemePage }])],
})
export class ThemeModule {}
