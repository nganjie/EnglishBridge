import { CefrLevel } from './content-models';

/** Phrase de dictée : lue par la synthèse vocale, jamais affichée avant la réponse. */
export interface DictationSentenceDto {
  item_id: string;
  example_index: number;
  text: string;
}

export interface DictationDto {
  sentences: DictationSentenceDto[];
}

export interface CheckDictationRequest {
  item_id: string;
  example_index: number;
  answer: string;
}

export type DictationWordStatus = 'ok' | 'missing' | 'extra';

export interface DictationWordDto {
  text: string;
  status: DictationWordStatus;
}

export interface DictationResultDto {
  correct: boolean;
  sentence: string;
  translation: string;
  expected: DictationWordDto[];
  given: DictationWordDto[];
}

export interface WritingPromptDto {
  id: string;
  level: CefrLevel;
  title: string;
  instructions: string;
  min_words: number;
  max_words: number;
}

export interface WritingOptionsDto {
  available: boolean;
  remaining_today: number;
  level: CefrLevel;
  prompts: WritingPromptDto[];
}

export interface SubmitWritingRequest {
  prompt_id: string | null;
  topic: string | null;
  text: string;
}

export type MistakeCategory = 'grammar' | 'vocabulary' | 'spelling' | 'punctuation' | 'style';

export const MISTAKE_CATEGORY_LABELS: Record<MistakeCategory, string> = {
  grammar: 'Grammaire',
  vocabulary: 'Vocabulaire',
  spelling: 'Orthographe',
  punctuation: 'Ponctuation',
  style: 'Style',
};

export interface WritingMistake {
  original: string;
  correction: string;
  category: MistakeCategory;
  explanation: string;
}

export interface WritingCorrection {
  corrected: string;
  natural: string;
  mistakes: WritingMistake[];
  feedback: string;
  estimated_level: CefrLevel | null;
}

export interface WritingDto {
  id: string;
  created_at: string;
  topic: string;
  text: string;
  correction: WritingCorrection;
  remaining_today: number;
}

export interface WritingSummaryDto {
  id: string;
  created_at: string;
  topic: string;
  word_count: number;
  mistake_count: number;
}
