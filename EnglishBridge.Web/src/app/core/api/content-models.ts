// Reflet des DTO de EnglishBridge.Models/Content : snake_case et énumérations en chaînes, comme le JSON.

import type { ExerciseType, TranslationDirection } from './test-models';

export type CefrLevel = 'a1' | 'a2' | 'b1' | 'b2' | 'c1' | 'c2';
export type ItemType = 'word' | 'expression' | 'chunk' | 'grammar_rule' | 'dialogue';
export type ContentStatus = 'pending_review' | 'validated' | 'rejected';
export type ContentSource = 'manual' | 'ai' | 'immersion';
export type ActorType = 'user' | 'ai' | 'system';
export type AuditAction = 'created' | 'updated' | 'deleted' | 'restored';

export const CEFR_LEVELS: readonly CefrLevel[] = ['a1', 'a2', 'b1', 'b2', 'c1', 'c2'];

/** Nom courant de chaque niveau, pour l'apprenant. */
export const CEFR_LEVEL_LABELS: Readonly<Record<CefrLevel, string>> = {
  a1: 'Débutant',
  a2: 'Élémentaire',
  b1: 'Intermédiaire',
  b2: 'Avancé',
  c1: 'Autonome',
  c2: 'Maîtrise',
};

export const ITEM_TYPE_LABELS: Readonly<Record<ItemType, string>> = {
  word: 'Mot',
  expression: 'Expression',
  chunk: 'Bloc de phrase',
  grammar_rule: 'Règle',
  dialogue: 'Dialogue',
};

export const STATUS_LABELS: Readonly<Record<ContentStatus, string>> = {
  pending_review: 'À vérifier',
  validated: 'Validé',
  rejected: 'Rejeté',
};

export const ACTOR_LABELS: Readonly<Record<ActorType, string>> = {
  user: 'Moi',
  ai: 'IA',
  system: 'Plateforme',
};

export const ACTION_LABELS: Readonly<Record<AuditAction, string>> = {
  created: 'Création',
  updated: 'Modification',
  deleted: 'Suppression',
  restored: 'Remise en place',
};

export const ENTITY_LABELS: Readonly<Record<string, string>> = {
  Domain: 'Domaine',
  Theme: 'Thème',
  Item: 'Élément',
  Lesson: 'Mini-cours',
  Exercise: 'Exercice',
  ImmersionResource: 'Ressource',
};

export interface BilingualText {
  english: string;
  french: string;
}

export interface ThemeDto {
  id: string;
  domain_id: string;
  name: string;
  description: string | null;
  position: number;
  is_active: boolean;
  version: number;
  item_count: number;
  lesson_count: number;
}

export interface DomainTreeDto {
  id: string;
  name: string;
  position: number;
  is_active: boolean;
  version: number;
  themes: ThemeDto[];
}

export interface ItemDto {
  id: string;
  theme_id: string;
  level: CefrLevel;
  type: ItemType;
  english: string;
  french: string;
  phonetic: string | null;
  human_audio_url: string | null;
  pronunciation_check_needed: boolean;
  status: ContentStatus;
  source: ContentSource;
  notes: string | null;
  examples: BilingualText[];
  version: number;
  updated_at: string;
  /** Image de Wikimedia Commons et son crédit (spec images). */
  image_url?: string | null;
  image_credit?: string | null;
}

export interface SaveItemRequest {
  theme_id: string;
  level: CefrLevel;
  type: ItemType;
  english: string;
  french: string;
  phonetic: string | null;
  notes: string | null;
  examples: BilingualText[];
  version?: number;
  /** Une modification remplace tous les champs : toujours envoyer le lien et le drapeau. */
  human_audio_url: string | null;
  pronunciation_check_needed: boolean;
  image_url?: string | null;
  image_credit?: string | null;
}

export interface ItemQuery {
  theme_id?: string | null;
  level?: CefrLevel | null;
  type?: ItemType | null;
  status?: ContentStatus | null;
  q?: string | null;
  offset: number;
  limit: number;
}

export interface LessonDto {
  id: string;
  theme_id: string;
  level: CefrLevel;
  title: string;
  summary_en: string;
  summary_fr: string;
  explanation_en: string;
  explanation_fr: string;
  examples: BilingualText[];
  pitfalls: BilingualText[];
  status: ContentStatus;
  source: ContentSource;
  version: number;
  updated_at: string;
  /** Image facultative : lien Wikimedia ou image envoyée sur le serveur (`/api/media/…`). */
  image_url?: string | null;
  image_credit?: string | null;
}

export type SaveLessonRequest = Omit<LessonDto, 'id' | 'status' | 'source' | 'version' | 'updated_at'> & { version?: number };

export interface PageMeta {
  offset: number;
  limit: number;
  total: number;
}

export interface PaginatedResponse<T> {
  meta: PageMeta;
  data: T[];
}

export interface AuditLogEntryDto {
  id: string;
  occurred_at: string;
  actor_type: ActorType;
  actor_id: string | null;
  entity_type: string;
  entity_id: string;
  action: AuditAction;
  before: Record<string, unknown> | null;
  after: Record<string, unknown> | null;
  /** Dernière écriture de ce contenu : elle peut être annulée. */
  can_undo: boolean;
}

export interface AuditLogQuery {
  entity_type?: string | null;
  actor_type?: ActorType | null;
  offset: number;
  limit: number;
}

export interface ImportCounts {
  domains: number;
  themes: number;
  items: number;
  lessons: number;
  exercises: number;
  resources?: number;
}

export interface ImportReport {
  dry_run: boolean;
  created: ImportCounts;
  skipped: { path: string; code: string; label: string }[];
  errors: { path: string; code: string }[];
}

export type ReviewKind = 'item' | 'lesson' | 'exercise' | 'resource';

/**
 * Ligne de la file de validation : un élément (texte = anglais), un mini-cours (texte = titre), un exercice (texte = énoncé)
 * ou une ressource d'immersion (texte = titre, traduction = résumé, `link` = son lien).
 */
export interface ReviewEntryDto {
  kind: ReviewKind;
  id: string;
  theme_id: string;
  theme_name: string;
  level: CefrLevel;
  type: ItemType | null;
  text: string;
  translation: string | null;
  status: ContentStatus;
  source: ContentSource;
  version: number;
  created_at: string;
  updated_at: string;
  /** Éléments seulement ; `null` pour un mini-cours. */
  human_audio_url: string | null;
  pronunciation_check_needed: boolean;
  image_url?: string | null;
  link?: string | null;
}

export interface ReviewQuery {
  status?: ContentStatus | null;
  kind?: ReviewKind | null;
  theme_id?: string | null;
  level?: CefrLevel | null;
  type?: ItemType | null;
  offset: number;
  limit: number;
}

export interface ReviewTarget {
  id: string;
  version: number;
}

export interface ReviewSelection {
  items: ReviewTarget[];
  lessons: ReviewTarget[];
  exercises: ReviewTarget[];
  resources: ReviewTarget[];
  /** Motif d'un rejet, lu par l'IA (500 caractères au plus). */
  reason?: string;
}

/** Résultat de « Tout valider » : nombre de contenus validés, par nature. */
export interface ValidateAllReport {
  items: number;
  lessons: number;
  exercises: number;
  resources: number;
  total: number;
}

export interface ReviewLineResult {
  kind: ReviewKind;
  id: string;
  success: boolean;
  error_code: string | null;
}

export interface ReviewReport {
  succeeded: number;
  failed: number;
  results: ReviewLineResult[];
}

export interface ReviewCountDto {
  items: number;
  lessons: number;
  exercises: number;
  resources?: number;
}

/** Exercice tel que l'administration le gère (réponses comprises). */
export interface ExerciseDto {
  id: string;
  theme_id: string;
  level: CefrLevel;
  type: ExerciseType;
  direction: TranslationDirection | null;
  prompt: string;
  prompt_translation: string | null;
  choices: string[];
  answers: string[];
  explanation: string | null;
  item_ids: string[];
  lesson_id: string | null;
  status: ContentStatus;
  source: ContentSource;
  version: number;
  updated_at: string;
  /** Image facultative : lien Wikimedia ou image envoyée sur le serveur (`/api/media/…`). */
  image_url?: string | null;
  image_credit?: string | null;
}

export interface SaveExerciseRequest {
  theme_id: string;
  level: CefrLevel;
  type: ExerciseType;
  direction: TranslationDirection | null;
  prompt: string;
  prompt_translation: string | null;
  choices: string[];
  answers: string[];
  explanation: string | null;
  item_ids: string[];
  lesson_id: string | null;
  /** Image facultative : lien Wikimedia ou image envoyée sur le serveur (`/api/media/…`). */
  image_url?: string | null;
  image_credit?: string | null;
  version?: number;
}

export interface ExerciseQuery {
  theme_id?: string | null;
  level?: CefrLevel | null;
  type?: ExerciseType | null;
  status?: ContentStatus | null;
}

export const EXERCISE_TYPE_LABELS: Readonly<Record<ExerciseType, string>> = {
  multiple_choice: 'QCM',
  fill_blank: 'Phrase à compléter',
  translation: 'Traduction',
  reorder: 'Mots à ordonner',
};

export interface LevelCountDto {
  level: CefrLevel;
  count: number;
}

/** Thème du catalogue apprenant : contenu validé uniquement. */
export interface CatalogThemeDto {
  id: string;
  name: string;
  description: string | null;
  item_counts: LevelCountDto[];
  lesson_counts: LevelCountDto[];
}

export interface CatalogDomainDto {
  id: string;
  name: string;
  themes: CatalogThemeDto[];
}
