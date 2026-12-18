import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { SharedModule } from '../../shared/shared-module';
import { LessonStep } from './lesson-step';
import { PresentStep } from './present-step';
import { QuizStep } from './quiz-step';
import { SessionSummary } from './session-summary';
import { StudyPage } from './study-page';

@NgModule({
  declarations: [StudyPage, LessonStep, PresentStep, QuizStep, SessionSummary],
  imports: [SharedModule, RouterModule.forChild([{ path: '', component: StudyPage }])],
})
export class StudyModule {}
