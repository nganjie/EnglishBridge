import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { LayoutModule } from '../layout/layout-module';
import { SharedModule } from '../shared/shared-module';
import { DesignControls } from './design-controls';
import { DesignPage } from './design-page';

/** Vitrine du système de design, chargée seulement en développement (environment.showcase). */
@NgModule({
  declarations: [DesignPage, DesignControls],
  imports: [SharedModule, LayoutModule, RouterModule.forChild([{ path: '', component: DesignPage, title: 'Système de design · EnglishBridge' }])],
})
export class DesignModule {}
