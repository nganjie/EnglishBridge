import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { SharedModule } from '../../shared/shared-module';
import { PlacementPage } from './placement-page';
import { TestPage } from './test-page';
import { TestResultView } from './test-result';
import { TestsOverview } from './tests-overview';

@NgModule({
  declarations: [TestPage, TestResultView, TestsOverview, PlacementPage],
  imports: [
    SharedModule,
    RouterModule.forChild([
      { path: '', component: TestsOverview, title: 'Tests · EnglishBridge' },
      { path: 'positionnement', component: PlacementPage, title: 'Positionnement · EnglishBridge' },
      { path: ':id', component: TestPage },
    ]),
  ],
})
export class TestsModule {}
