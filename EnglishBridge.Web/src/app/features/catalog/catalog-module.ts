import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { SharedModule } from '../../shared/shared-module';
import { CatalogPage } from './catalog-page';

@NgModule({
  declarations: [CatalogPage],
  imports: [SharedModule, RouterModule.forChild([{ path: '', component: CatalogPage }])],
})
export class CatalogModule {}
