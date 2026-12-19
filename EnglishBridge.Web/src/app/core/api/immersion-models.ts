import { CefrLevel } from './content-models';

/** Nature d'une ressource d'immersion (spec immersion, IM1). */
export type ResourceKind = 'video' | 'podcast' | 'article' | 'reading';

export const RESOURCE_KIND_LABELS: Record<ResourceKind, string> = {
  video: 'Vidéo',
  podcast: 'Podcast',
  article: 'Article',
  reading: 'Lecture',
};

/** Icône Lucide (enregistrée dans NAMED_ICONS) et teinte de chaque nature. */
export const RESOURCE_KIND_ICONS: Record<ResourceKind, string> = {
  video: 'play',
  podcast: 'headphones',
  article: 'book-open',
  reading: 'bookmark',
};

export const RESOURCE_KIND_TONES: Record<ResourceKind, 'coral' | 'sky' | 'mint' | 'violet'> = {
  video: 'coral',
  podcast: 'sky',
  article: 'mint',
  reading: 'violet',
};

export interface ResourceSummaryDto {
  id: string;
  theme_id: string;
  theme_name: string;
  level: CefrLevel;
  kind: ResourceKind;
  title: string;
  source_name: string | null;
  summary: string;
  duration_minutes: number | null;
  has_text: boolean;
}

export interface ResourceDto extends Omit<ResourceSummaryDto, 'has_text'> {
  url: string | null;
  text: string | null;
  version: number;
}

export interface SaveWordRequest {
  word: string;
  sentence: string;
  resource_id: string | null;
}

/** Mot gardé ; `item_id` : l'élément trouvé, dont les cartes sont en révision. */
export interface SavedWordDto {
  id: string;
  word: string;
  sentence: string;
  resource_id: string | null;
  resource_title: string | null;
  item_id: string | null;
  item_english: string | null;
  item_french: string | null;
  created_at: string;
}
