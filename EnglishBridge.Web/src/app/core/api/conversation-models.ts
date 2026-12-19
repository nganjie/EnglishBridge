import { CefrLevel } from './content-models';

/** Situation de conversation (spec conversations-ia, CI2). */
export interface ScenarioDto {
  id: string;
  level: CefrLevel;
  title: string;
  situation: string;
}

export type ConversationSpeaker = 'assistant' | 'learner';

/** Erreur relevée dans une réplique de l'apprenant (CI4). */
export interface ConversationCorrection {
  original: string;
  correction: string;
  explanation: string;
}

export interface ConversationMessage {
  speaker: ConversationSpeaker;
  text: string;
  corrections: ConversationCorrection[];
  at: string;
}

export interface ConversationOptionsDto {
  available: boolean;
  remaining_today: number;
  level: CefrLevel;
  max_turns: number;
  max_message_length: number;
  scenarios: ScenarioDto[];
}

export interface ConversationDto {
  id: string;
  scenario: ScenarioDto;
  level: CefrLevel;
  started_at: string;
  ended: boolean;
  learner_turns: number;
  max_turns: number;
  remaining_today: number;
  messages: ConversationMessage[];
}

export interface ConversationSummaryDto {
  id: string;
  scenario_id: string;
  title: string;
  level: CefrLevel;
  updated_at: string;
  ended: boolean;
  learner_turns: number;
  correction_count: number;
}
