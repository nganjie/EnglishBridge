import { MistakeCategory } from './writing-models';

/** Activité où l'IA a relevé l'erreur (spec faux-amis). */
export type MistakeSource = 'writing' | 'conversation';

export interface LearnerMistakeDto {
  id: string;
  original: string;
  correction: string;
  explanation: string;
  category: MistakeCategory | null;
  source: MistakeSource;
  occurrences: number;
  last_seen_at: string;
}

export interface LearnerMistakesDto {
  total: number;
  mistakes: LearnerMistakeDto[];
}
