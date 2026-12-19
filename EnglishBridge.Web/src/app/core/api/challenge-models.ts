import { CefrLevel } from './content-models';

export type ChallengeKind = 'conversation' | 'writing' | 'regularity';

/** Défi de la semaine (spec defis-hebdomadaires). */
export interface ChallengeDto {
  kind: ChallengeKind;
  title: string;
  instructions: string;
  target: number;
  progress: number;
  completed: boolean;
  /** Faux quand l'IA n'est pas activée sur le serveur (défis oral et écrit). */
  available: boolean;
  level: CefrLevel;
  scenario_id: string | null;
  prompt_id: string | null;
}

export interface WeeklyChallengesDto {
  week_start: string;
  week_end: string;
  days_left: number;
  challenges: ChallengeDto[];
  last_week_completed: number;
}
