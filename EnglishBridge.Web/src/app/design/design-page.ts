import { ChangeDetectionStrategy, Component } from '@angular/core';
import { LearningState } from '../shared/ui/state-chip/state-chip';
import { MascotMood } from '../shared/ui/mascot/mascot';
import { QuestionDto } from '../core/api/test-models';
import { Tone } from '../shared/ui/tone';

/** Vitrine : chaque contrôle et composant partagé dans ses états, en clair et en sombre. */
@Component({
  selector: 'app-design-page',
  standalone: false,
  templateUrl: './design-page.html',
  styleUrl: './design-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DesignPage {
  protected readonly colorGroups: Array<{ label: string; roles: string[] }> = [
    { label: 'Surfaces', roles: ['bg', 'surface', 'surface-muted', 'surface-hover', 'border', 'border-strong'] },
    { label: 'Texte', roles: ['text', 'text-muted', 'text-subtle', 'inverse', 'on-inverse'] },
    { label: 'Accent et action', roles: ['accent', 'accent-strong', 'accent-soft', 'cta', 'cta-hover', 'streak'] },
    { label: 'États', roles: ['success', 'success-soft', 'warning', 'warning-soft', 'danger', 'danger-soft'] },
  ];
  protected readonly tones: Tone[] = ['violet', 'sun', 'coral', 'mint', 'sky', 'neutral'];
  protected readonly textStyles = ['display', 'title', 'heading', 'subheading', 'body', 'body-strong', 'label', 'caption', 'overline'];
  protected readonly states: LearningState[] = ['new', 'learning', 'acquired', 'mastered', 'to_review'];
  protected readonly moods: MascotMood[] = ['happy', 'cheer', 'think', 'sad'];

  /** Une question par format : QCM corrigé, phrase à compléter, mots à ordonner. */
  protected readonly questions: Array<{ question: QuestionDto; answer: string | null; result: { correct: boolean; expected: string; explanation: string | null } | null }> = [
    {
      question: { index: 0, format: 'choice', source: 'item_meaning', prompt: 'aunt', hint: null, options: ['oncle', 'tante', 'cousine'], exercise_type: null, direction: null },
      answer: 'oncle',
      result: { correct: false, expected: 'tante', explanation: 'aunt : la sœur du père ou de la mère.' },
    },
    {
      question: { index: 1, format: 'typed', source: 'exercise', prompt: 'This is ___ brother.', hint: "C'est mon frère.", options: [], exercise_type: 'fill_blank', direction: null },
      answer: null,
      result: null,
    },
    {
      question: { index: 2, format: 'reorder', source: 'exercise', prompt: "C'est sa mère.", hint: null, options: ['mother', 'This', 'her', 'is'], exercise_type: 'reorder', direction: null },
      answer: 'This is',
      result: null,
    },
  ];
}
