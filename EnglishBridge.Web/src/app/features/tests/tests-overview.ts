import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { catchError, map, of, startWith, switchMap } from 'rxjs';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { CEFR_LEVEL_LABELS } from '../../core/api/content-models';
import { TestApi } from '../../core/api/test-api';
import { LevelTestStatusDto, PlacementDto, TestsOverviewDto } from '../../core/api/test-models';

type PageState =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'ready'; overview: TestsOverviewDto };

/** Page « Tests » : le positionnement, puis le test de chaque niveau (spec tests-positionnement-niveau, P10). */
@Component({
  selector: 'app-tests-overview',
  standalone: false,
  templateUrl: './tests-overview.html',
  styleUrl: './tests-overview.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TestsOverview {
  private readonly api = inject(TestApi);
  private readonly router = inject(Router);
  private readonly reload = signal(0);

  protected readonly levelLabels = CEFR_LEVEL_LABELS;
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly state = toSignal(
    toObservable(this.reload).pipe(
      switchMap(() =>
        this.api.overview().pipe(
          map((overview): PageState => ({ status: 'ready', overview })),
          catchError((e: unknown) => of<PageState>({ status: 'error', message: errorMessage(ApiError.from(e).code) })),
          startWith<PageState>({ status: 'loading' }),
        ),
      ),
    ),
    { initialValue: { status: 'loading' } as PageState },
  );

  protected placementTitle(p: PlacementDto): string {
    if (p.status === 'done' && p.result) {
      return `Niveau retenu : ${p.result.toUpperCase()}`;
    }

    return p.status === 'in_progress' ? 'Positionnement en cours' : 'Situer mon niveau';
  }

  protected placementHint(p: PlacementDto): string {
    if (p.status === 'done') {
      return 'Tu peux le refaire à tout moment';
    }

    return p.status === 'in_progress' ? 'Reprends où tu t’es arrêté' : '10 questions par niveau, à partir de l’A1';
  }

  /** État d'un niveau, en clair. */
  protected levelStatus(level: LevelTestStatusDto): string {
    if (level.below_start) {
      return 'Sous ton niveau de départ';
    }

    if (level.passed) {
      return `Validé (${level.best_score} %)`;
    }

    if (level.theme_count === 0) {
      return 'Pas encore de contenu';
    }

    if (level.in_progress_id) {
      return 'Test commencé';
    }

    const left = level.theme_count - level.validated_themes;
    return level.available ? 'Tous les thèmes sont validés' : `Encore ${left} thème${left > 1 ? 's' : ''} à valider`;
  }

  protected levelAction(level: LevelTestStatusDto): string | null {
    if (!level.available) {
      return null;
    }

    return level.in_progress_id ? 'Reprendre' : level.passed ? 'Repasser' : 'Passer le test';
  }

  protected startLevel(level: LevelTestStatusDto): void {
    if (this.busy()) {
      return;
    }

    this.busy.set(true);
    this.error.set(null);
    this.api.startLevelTest(level.level).subscribe({
      next: (attempt) => {
        this.busy.set(false);
        void this.router.navigate(['/tests', attempt.id]);
      },
      error: (e: unknown) => {
        this.busy.set(false);
        this.error.set(errorMessage(ApiError.from(e).code));
      },
    });
  }

  protected retry(): void {
    this.reload.update((n) => n + 1);
  }
}
