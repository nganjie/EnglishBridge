import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { BilingualText } from '../../../core/api/content-models';

export interface LessonPreviewModel {
  title: string;
  summary_en: string;
  summary_fr: string;
  explanation_en: string;
  explanation_fr: string;
  examples: BilingualText[];
  pitfalls: BilingualText[];
  image_url?: string | null;
  image_credit?: string | null;
}

/** Mini-cours tel que l'apprenant le voit : anglais d'abord, français en appui. */
@Component({
  selector: 'app-lesson-preview',
  standalone: false,
  templateUrl: './lesson-preview.html',
  styleUrl: './lesson-preview.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LessonPreview {
  readonly lesson = input.required<LessonPreviewModel>();
}
