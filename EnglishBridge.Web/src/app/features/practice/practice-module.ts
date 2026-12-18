import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { SharedModule } from '../../shared/shared-module';
import { PracticeChoices } from './practice-choices';
import { PracticePage } from './practice-page';

@NgModule({
  declarations: [PracticePage, PracticeChoices],
  imports: [SharedModule, RouterModule.forChild([{ path: '', component: PracticePage }])],
})
export class PracticeModule {}
