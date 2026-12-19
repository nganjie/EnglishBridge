import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { CEFR_LEVEL_LABELS } from '../../core/api/content-models';
import { PracticeOptionsDto } from '../../core/api/practice-models';

/** Les trois façons de réviser : erreurs récentes, un niveau, un thème (seulement ce qui est commencé). */
@Component({
  selector: 'app-practice-choices',
  standalone: false,
  templateUrl: './practice-choices.html',
  styleUrl: './practice-choices.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PracticeChoices {
  readonly options = input.required<PracticeOptionsDto>();
  /** Choix du mode audio : même liste, sans le lien vers le mode audio. */
  readonly audio = input(false);

  protected readonly levelLabels = CEFR_LEVEL_LABELS;

  protected count(items: number, singular: string, plural: string): string {
    return `${items} ${items > 1 ? plural : singular}`;
  }
}
