// Tableau de bord (spec tableau-de-bord). Reflet de EnglishBridge.Models/Study/DashboardModels.cs.
import { CefrLevel } from './content-models';
import { MasteryState } from './study-models';

export type LevelStatus = 'upcoming' | 'in_progress' | 'acquired';

export interface LevelProgressDto {
  level: CefrLevel;
  item_count: number;
  acquired_count: number;
  percent: number;
  status: LevelStatus;
}

export interface LevelStanding {
  current_level: CefrLevel;
  next_level: CefrLevel | null;
  next_level_percent: number;
  levels: LevelProgressDto[];
}

/** `date` au format AAAA-MM-JJ, jour local de l'apprenant. */
export interface DayCountDto {
  date: string;
  count: number;
}

export interface PeriodStatsDto {
  cards_reviewed: number;
  success_rate: number | null;
  new_items: number;
  study_seconds: number;
}

export interface WordCountsDto {
  mastered: number;
  acquired: number;
  learning: number;
  due: number;
  new: number;
}

export interface WeakItemDto {
  item_id: string;
  english: string;
  french: string;
  theme_id: string;
  theme_name: string;
  level: CefrLevel;
  errors: number;
  lapses: number;
  state: MasteryState;
}

export interface WeekSummaryDto {
  answers: number;
  new_items: number;
  newly_acquired: number;
  study_seconds: number;
  days_studied: number;
  focus_items: WeakItemDto[];
}

export interface DashboardDto {
  current_streak: number;
  record_streak: number;
  studied_today: boolean;
  standing: LevelStanding;
  week: WeekSummaryDto;
  current: PeriodStatsDto;
  previous: PeriodStatsDto;
  quiz_average: number | null;
  cards_per_day: DayCountDto[];
  activity: DayCountDto[];
  words: WordCountsDto;
}

export interface ProgressSummaryDto {
  current_streak: number;
  studied_today: boolean;
  acquired_items: number;
}

export interface ThemeProgressSummaryDto {
  theme_id: string;
  name: string;
  item_count: number;
  acquired_count: number;
  percent: number;
  levels: CefrLevel[];
  validated_levels: CefrLevel[];
  next_level: CefrLevel | null;
}

export interface DomainProgressDto {
  domain_id: string;
  name: string;
  item_count: number;
  acquired_count: number;
  percent: number;
  validated_themes: number;
  themes: ThemeProgressSummaryDto[];
}

export interface TestHistoryEntryDto {
  id: string;
  theme_id: string;
  theme_name: string;
  level: CefrLevel;
  completed_at: string;
  score: number;
  passed: boolean;
}

/** Durée lisible : « 6 h 40 », « 35 min », « 0 min ». */
export function formatStudyTime(seconds: number): string {
  const minutes = Math.floor(seconds / 60);
  if (minutes < 60) {
    return `${minutes} min`;
  }

  const rest = minutes % 60;
  return rest === 0 ? `${Math.floor(minutes / 60)} h` : `${Math.floor(minutes / 60)} h ${rest.toString().padStart(2, '0')}`;
}
