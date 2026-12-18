import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { SharedModule } from '../../shared/shared-module';
import { LessonStep } from './lesson-step';
import { PresentStep } from './present-step';
import { QuizStep } from './quiz-step';
import { ProduceCard } from './produce-card';
import { RatingButtons } from './rating-buttons';
import { RecognizeCard } from './recognize-card';
import { SessionSummary } from './session-summary';
import { StudyPage } from './study-page';

@NgModule({
  declarations: [StudyPage, LessonStep, PresentStep, QuizStep, RecognizeCard, ProduceCard, RatingButtons, SessionSummary],
  imports: [SharedModule, RouterModule.forChild([{ path: '', component: StudyPage }])],
})
export class StudyModule {}
