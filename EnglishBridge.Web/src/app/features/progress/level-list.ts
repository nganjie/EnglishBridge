import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { CEFR_LEVEL_LABELS } from '../../core/api/content-models';
import { LevelStanding, LevelStatus } from '../../core/api/progress-models';

const STATUS_LABELS: Record<LevelStatus, string> = { acquired: 'Acquis', in_progress: 'En cours', upcoming: 'À venir' };

/** Niveau actuel et avancement de chaque niveau CECRL (T7). */
@Component({
  selector: 'app-level-list',
  standalone: false,
  templateUrl: './level-list.html',
  styleUrl: './level-list.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LevelList {
  readonly standing = input.required<LevelStanding>();

  protected readonly currentLabel = computed(() => CEFR_LEVEL_LABELS[this.standing().current_level]);
  protected readonly rows = computed(() =>
    this.standing().levels.map((level) => ({
      ...level,
      name: CEFR_LEVEL_LABELS[level.level],
      statusLabel: STATUS_LABELS[level.status],
      current: level.level === this.standing().current_level,
    })),
  );
}
