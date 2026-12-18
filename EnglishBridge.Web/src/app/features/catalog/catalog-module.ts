import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { SharedModule } from '../../shared/shared-module';
import { CatalogPage } from './catalog-page';
import { SessionBanner } from './session-banner';

@NgModule({
  declarations: [CatalogPage, SessionBanner],
  imports: [SharedModule, RouterModule.forChild([{ path: '', component: CatalogPage }])],
})
export class CatalogModule {}
