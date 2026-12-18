import { ChangeDetectionStrategy, Component, input, signal } from '@angular/core';
import { ITEM_TYPE_LABELS, ItemDto } from '../../core/api/content-models';
import { MasteryState } from '../../core/api/study-models';

/** Un élément : l'anglais en avant, sa prononciation, sa traduction, ses exemples dépliables. */
@Component({
  selector: 'app-item-row',
  standalone: false,
  templateUrl: './item-row.html',
  styleUrl: './item-row.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ItemRow {
  readonly item = input.required<ItemDto>();
  /** État pour l'apprenant ; null si la progression n'est pas connue. */
  readonly state = input<MasteryState | null>(null);

  protected readonly typeLabels = ITEM_TYPE_LABELS;
  protected readonly open = signal(false);

  protected toggle(): void {
    this.open.update((open) => !open);
  }
}
