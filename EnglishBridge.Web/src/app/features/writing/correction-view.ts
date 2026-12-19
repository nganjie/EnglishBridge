import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { MISTAKE_CATEGORY_LABELS, WritingDto } from '../../core/api/writing-models';

/** Correction d'une rédaction (spec dictee-ecriture, DE6) : commentaire, erreurs expliquées, versions corrigée et naturelle. */
@Component({
  selector: 'app-correction-view',
  standalone: false,
  templateUrl: './correction-view.html',
  styleUrl: './correction-view.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CorrectionView {
  readonly writing = input.required<WritingDto>();

  protected readonly categories = MISTAKE_CATEGORY_LABELS;
}
