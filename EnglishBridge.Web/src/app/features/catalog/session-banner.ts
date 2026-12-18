import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { catchError, map, of, startWith } from 'rxjs';
import { ProgressApi } from '../../core/api/progress-api';
import { ProgressSummaryDto } from '../../core/api/progress-models';
import { StudyApi } from '../../core/api/study-api';
import { StudyCountsDto } from '../../core/api/study-models';

type BannerState = { status: 'loading' } | { status: 'hidden' } | { status: 'ready'; counts: StudyCountsDto };

/** « Session du jour » en tête du parcours. Une erreur le masque sans gêner le reste de la page. */
@Component({
  selector: 'app-session-banner',
  standalone: false,
  templateUrl: './session-banner.html',
  styleUrl: './session-banner.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SessionBanner {
  protected readonly state = toSignal(
    inject(StudyApi)
      .session()
      .pipe(
        map((session): BannerState => ({ status: 'ready', counts: session.counts })),
        catchError(() => of<BannerState>({ status: 'hidden' })),
        startWith<BannerState>({ status: 'loading' }),
      ),
    { initialValue: { status: 'loading' } as BannerState },
  );

  /** Série et mots acquis ; une erreur les masque simplement. */
  protected readonly progress = toSignal(
    inject(ProgressApi)
      .summary()
      .pipe(catchError(() => of(null))),
    { initialValue: null as ProgressSummaryDto | null },
  );

  protected readonly counts = computed(() => {
    const state = this.state();
    return state.status === 'ready' ? state.counts : null;
  });

  protected readonly pending = computed(() => {
    const counts = this.counts();
    return counts ? counts.due + counts.new_remaining : 0;
  });

  protected readonly started = computed(() => {
    const counts = this.counts();
    return !!counts && counts.reviewed + counts.new_seen > 0;
  });
}
