import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { SharedModule } from '../../shared/shared-module';
import { ActivityCalendar } from './activity-calendar';
import { DailyChart } from './daily-chart';
import { DomainProgress } from './domain-progress';
import { LevelList } from './level-list';
import { ProgressPage } from './progress-page';
import { TestHistory } from './test-history';
import { LearnerMistakes } from './learner-mistakes';
import { WeakItems } from './weak-items';
import { WeeklyChallenges } from './weekly-challenges';
import { WordBreakdown } from './word-breakdown';

@NgModule({
  declarations: [ProgressPage, DailyChart, ActivityCalendar, WordBreakdown, LevelList, DomainProgress, WeakItems, TestHistory, WeeklyChallenges, LearnerMistakes],
  imports: [SharedModule, RouterModule.forChild([{ path: '', component: ProgressPage, title: 'Progression · EnglishBridge' }])],
})
export class ProgressModule {}
