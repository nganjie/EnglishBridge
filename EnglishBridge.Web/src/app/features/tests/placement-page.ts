import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { catchError, map, of, startWith, switchMap } from 'rxjs';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { CEFR_LEVEL_LABELS } from '../../core/api/content-models';
import { TestApi } from '../../core/api/test-api';
import { PlacementDto } from '../../core/api/test-models';

type PageState =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'ready'; placement: PlacementDto };

/**
 * Test de positionnement (spec tests-positionnement-niveau, P1 à P4) : proposition (aussi juste après
 * l'inscription, `?bienvenue`), reprise d'une série en cours, puis le niveau retenu avec le score de chaque palier.
 */
@Component({
  selector: 'app-placement-page',
  standalone: false,
  templateUrl: './placement-page.html',
  styleUrl: './placement-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PlacementPage {
  private readonly api = inject(TestApi);
  private readonly router = inject(Router);
  private readonly reload = signal(0);

  protected readonly welcome = inject(ActivatedRoute).snapshot.queryParamMap.has('bienvenue');
  protected readonly levelLabels = CEFR_LEVEL_LABELS;
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly state = toSignal(
    toObservable(this.reload).pipe(
      switchMap(() =>
        this.api.placement().pipe(
          map((placement): PageState => ({ status: 'ready', placement })),
          catchError((e: unknown) => of<PageState>({ status: 'error', message: errorMessage(ApiError.from(e).code) })),
          startWith<PageState>({ status: 'loading' }),
        ),
      ),
    ),
    { initialValue: { status: 'loading' } as PageState },
  );

  /** Commence (ou reprend) le palier en cours ; `restart` recommence une série depuis l'A1. */
  protected start(restart = false): void {
    if (this.busy()) {
      return;
    }

    this.busy.set(true);
    this.error.set(null);
    this.api.startPlacement(restart).subscribe({
      next: (placement) => {
        this.busy.set(false);
        if (placement.attempt_id) {
          void this.router.navigate(['/tests', placement.attempt_id]);
        }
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
