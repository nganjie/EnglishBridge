import { CefrLevel } from './content-models';
import { CardState, StudyCardDto, StudyItemDto } from './study-models';

/** Ce qu'on révise à la demande. */
export type PracticeScope = 'theme' | 'level' | 'mistakes';

export interface PracticeThemeDto {
  theme_id: string;
  theme_name: string;
  domain_name: string;
  level: CefrLevel;
  /** Éléments déjà vus du thème à ce niveau. */
  items: number;
}

export interface PracticeLevelDto {
  level: CefrLevel;
  items: number;
}

/** Choix proposés : seulement ce que l'apprenant a déjà commencé. */
export interface PracticeOptionsDto {
  themes: PracticeThemeDto[];
  levels: PracticeLevelDto[];
  mistakes: number;
}

export interface StartPracticeRequest {
  scope: PracticeScope;
  theme_id?: string | null;
  level?: CefrLevel | null;
}

export interface PracticeCardDto {
  item: StudyItemDto;
  card: StudyCardDto;
}

export interface PracticeSessionDto {
  cards: PracticeCardDto[];
}

export interface PracticeAnswerDto {
  state: CardState;
  due: string;
}
