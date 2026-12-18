import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { SharedModule } from '../../shared/shared-module';
import { TestPage } from './test-page';
import { TestResultView } from './test-result';

@NgModule({
  declarations: [TestPage, TestResultView],
  imports: [SharedModule, RouterModule.forChild([{ path: ':id', component: TestPage }])],
})
export class TestsModule {}
