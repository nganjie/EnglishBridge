import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { CefrLevel } from '../../core/api/content-models';
import { StudyCountsDto } from '../../core/api/study-models';

/** Fin de session : bilan du jour, ou « rien à réviser » si la journée n'a encore rien demandé. */
@Component({
  selector: 'app-session-summary',
  standalone: false,
  templateUrl: './session-summary.html',
  styleUrl: './session-summary.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SessionSummary {
  readonly counts = input.required<StudyCountsDto>();
  /** Niveau dont le test débloque les nouveautés suivantes (spec tests-positionnement-niveau, P9). */
  readonly lockedLevel = input<CefrLevel | null | undefined>(null);

  protected readonly idle = computed(() => this.counts().reviewed === 0 && this.counts().new_seen === 0);
  protected readonly successRate = computed(() => {
    const { reviewed, correct } = this.counts();
    return reviewed === 0 ? 0 : Math.round((correct / reviewed) * 100);
  });
}
