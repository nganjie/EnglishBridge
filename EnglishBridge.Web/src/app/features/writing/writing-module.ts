import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { SharedModule } from '../../shared/shared-module';
import { CompositionPanel } from './composition-panel';
import { CorrectionView } from './correction-view';
import { DictationPanel } from './dictation-panel';
import { WritingPage } from './writing-page';

@NgModule({
  declarations: [WritingPage, DictationPanel, CompositionPanel, CorrectionView],
  imports: [SharedModule, RouterModule.forChild([{ path: '', component: WritingPage }])],
})
export class WritingModule {}
