import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { SharedModule } from '../../shared/shared-module';
import { AudioPage } from './audio-page';
import { PracticeChoices } from './practice-choices';
import { PracticePage } from './practice-page';

@NgModule({
  declarations: [PracticePage, PracticeChoices, AudioPage],
  imports: [
    SharedModule,
    RouterModule.forChild([
      { path: '', component: PracticePage },
      { path: 'audio', component: AudioPage, title: 'Mode audio · EnglishBridge' },
    ]),
  ],
})
export class PracticeModule {}
