// Reflet des DTO de EnglishBridge.Models/Tests : snake_case et énumérations en chaînes, comme le JSON.
import { CefrLevel } from './content-models';

export type TestKind = 'session_quiz' | 'theme_end' | 'placement' | 'level';
export type QuestionFormat = 'choice' | 'typed' | 'reorder';
export type QuestionSource = 'item_meaning' | 'item_produce' | 'exercise';
export type ExerciseType = 'multiple_choice' | 'fill_blank' | 'translation' | 'reorder';
export type TranslationDirection = 'fr_to_en' | 'en_to_fr';

/** Question telle qu'affichée : sans la réponse attendue. */
export interface QuestionDto {
  index: number;
  format: QuestionFormat;
  source: QuestionSource;
  prompt: string;
  hint: string | null;
  /** Choix (QCM) ou mots mélangés (ordre). */
  options: string[];
  exercise_type: ExerciseType | null;
  direction: TranslationDirection | null;
  image_url?: string | null;
  image_credit?: string | null;
}

/** Correction d'une question (test terminé, mini-quiz, exercice d'un mini-cours). */
export interface QuestionResult {
  correct: boolean;
  /** Réponse attendue affichée. */
  expected: string;
  explanation: string | null;
}

export interface QuestionResultDto extends QuestionResult {
  index: number;
  answer: string | null;
}

export interface TestAttemptDto {
  id: string;
  kind: TestKind;
  theme_id: string | null;
  theme_name: string | null;
  level: CefrLevel | null;
  questions: QuestionDto[];
  answers: (string | null)[];
  started_at: string;
  completed_at: string | null;
  score: number | null;
  passed: boolean;
  /** Rempli une fois le passage terminé. */
  results: QuestionResultDto[] | null;
}

export interface AnswerQuestionDto {
  index: number;
  /** Mini-quiz seulement : correction immédiate. */
  result: QuestionResultDto | null;
}

export interface TestHistoryDto {
  id: string;
  completed_at: string;
  score: number;
  passed: boolean;
}

export interface ThemeTestStatusDto {
  theme_id: string;
  level: CefrLevel;
  item_count: number;
  /** Éléments encore jamais vus : le test s'ouvre à 0. */
  unseen: number;
  available: boolean;
  best_score: number | null;
  passed: boolean;
  acquired_percent: number;
  /** Test réussi et assez d'éléments acquis. */
  validated: boolean;
  in_progress_id: string | null;
  history: TestHistoryDto[];
}

/** Test de niveau d'un niveau (spec tests-positionnement-niveau, P6 à P8). */
export interface LevelTestStatusDto {
  level: CefrLevel;
  /** Thèmes qui ont du contenu à ce niveau. */
  theme_count: number;
  validated_themes: number;
  /** Sous le niveau de départ : acquis d'office, sans test. */
  below_start: boolean;
  available: boolean;
  best_score: number | null;
  passed: boolean;
  in_progress_id: string | null;
}

export type PlacementStatus = 'none' | 'in_progress' | 'done';

export interface PlacementStepDto {
  attempt_id: string;
  level: CefrLevel;
  score: number | null;
  passed: boolean;
  completed: boolean;
}

/** Dernière série de positionnement (P2, P4). */
export interface PlacementDto {
  /** Assez de contenu pour un premier palier. */
  available: boolean;
  status: PlacementStatus;
  /** Palier en cours, à reprendre. */
  attempt_id: string | null;
  steps: PlacementStepDto[];
  /** Niveau retenu, une fois la série terminée. */
  result: CefrLevel | null;
}

export interface TestsOverviewDto {
  starting_level: CefrLevel;
  placement: PlacementDto;
  levels: LevelTestStatusDto[];
}

export interface LessonExerciseDto {
  exercise_id: string;
  question: QuestionDto;
}

/** Consigne affichée au-dessus de l'énoncé. */
export function questionInstruction(question: QuestionDto): string {
  switch (question.source) {
    case 'item_meaning':
      return 'Que veut dire…';
    case 'item_produce':
      return 'Comment dit-on en anglais…';
  }

  switch (question.exercise_type) {
    case 'multiple_choice':
      return 'Choisis la bonne réponse';
    case 'fill_blank':
      return 'Complète la phrase';
    case 'translation':
      return question.direction === 'en_to_fr' ? 'Traduis en français' : 'Traduis en anglais';
    case 'reorder':
      return 'Remets les mots dans l’ordre';
    default:
      return 'Réponds à la question';
  }
}

/** Langue de l'énoncé (attribut lang) ; celle de la réponse est l'autre pour une traduction. */
export function promptLanguage(question: QuestionDto): 'en' | 'fr' {
  if (question.source === 'item_produce' || question.exercise_type === 'reorder') {
    return 'fr';
  }

  return question.exercise_type === 'translation' && question.direction !== 'en_to_fr' ? 'fr' : 'en';
}

export function answerLanguage(question: QuestionDto): 'en' | 'fr' {
  return question.exercise_type === 'translation' && question.direction === 'en_to_fr' ? 'fr' : 'en';
}
