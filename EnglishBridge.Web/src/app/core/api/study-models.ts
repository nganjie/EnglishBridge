// Reflet des DTO de EnglishBridge.Models/Study : snake_case et énumérations en chaînes, comme le JSON.
import { BilingualText, CefrLevel, ItemType, LessonDto } from './content-models';
import { LessonExerciseDto } from './test-models';

export type Skill = 'recognize' | 'produce' | 'listen' | 'speak';
export type CardState = 'learning' | 'review' | 'relearning';
export type ReviewRating = 'again' | 'hard' | 'good' | 'easy';
export type StudyStepKind = 'lesson' | 'present' | 'card' | 'quiz' | 'done';
export type MasteryState = 'new' | 'learning' | 'acquired' | 'mastered';

export const RATING_LABELS: Readonly<Record<ReviewRating, string>> = {
  again: 'À revoir',
  hard: 'Difficile',
  good: 'Bien',
  easy: 'Facile',
};

export interface StudyCountsDto {
  /** Cartes dues maintenant, dans la limite du quota de révisions restant. */
  due: number;
  /** Éléments nouveaux encore proposés aujourd'hui. */
  new_remaining: number;
  /** Réponses données aujourd'hui. */
  reviewed: number;
  /** Réponses du jour autres que « À revoir ». */
  correct: number;
  /** Éléments nouveaux présentés aujourd'hui. */
  new_seen: number;
}

export interface StudyItemDto {
  id: string;
  theme_id: string;
  theme_name: string;
  level: CefrLevel;
  type: ItemType;
  english: string;
  french: string;
  phonetic: string | null;
  human_audio_url: string | null;
  examples: BilingualText[];
  image_url?: string | null;
  image_credit?: string | null;
}

export interface RatingIntervalDto {
  rating: ReviewRating;
  /** Intervalle avant la prochaine échéance, en secondes. */
  seconds: number;
}

export interface StudyCardDto {
  id: string;
  skill: Skill;
  state: CardState;
  /** À renvoyer avec la note : protège contre le double envoi. */
  reps: number;
  intervals: RatingIntervalDto[];
}

export interface StudyStepDto {
  kind: StudyStepKind;
  item: StudyItemDto | null;
  card: StudyCardDto | null;
  /** Étape « lesson » : le mini-cours et ses exercices de vérification. */
  lesson: StudyLessonDto | null;
}

export interface StudyLessonDto {
  lesson: LessonDto;
  exercises: LessonExerciseDto[];
}

export interface StudySessionDto {
  counts: StudyCountsDto;
  step: StudyStepDto;
  /** Niveau dont le test débloque la suite (spec tests-positionnement-niveau, P9). */
  locked_level?: CefrLevel | null;
}

export interface CheckAnswerDto {
  correct: boolean;
  expected: string;
}

export interface ItemProgressDto {
  item_id: string;
  state: MasteryState;
}

export interface ThemeProgressDto {
  theme_id: string;
  is_focus: boolean;
  focus_level: CefrLevel | null;
  items: ItemProgressDto[];
}

export interface LearningFocusDto {
  theme_id: string;
  level: CefrLevel;
}
