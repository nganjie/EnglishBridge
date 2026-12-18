import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { EMPTY, catchError, combineLatest, filter, map, of, startWith, switchMap } from 'rxjs';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { TestApi } from '../../core/api/test-api';
import { TestAttemptDto } from '../../core/api/test-models';
import { ConfirmService } from '../../shared/ui/confirm-dialog/confirm-service';

type PageState =
  | { status: 'loading' }
  | { status: 'missing' }
  | { status: 'error'; message: string }
  | { status: 'ready' };

/**
 * Passage d'un test : une question par écran, sans correction ; chaque réponse est enregistrée
 * aussitôt (un test interrompu se reprend). Une fois terminé, la note et les erreurs.
 */
@Component({
  selector: 'app-test-page',
  standalone: false,
  templateUrl: './test-page.html',
  styleUrl: './test-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TestPage {
  private readonly api = inject(TestApi);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly confirmer = inject(ConfirmService);
  private readonly reload = signal(0);

  protected readonly attempt = signal<TestAttemptDto | null>(null);
  protected readonly index = signal(0);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly state = toSignal(
    combineLatest([this.route.paramMap.pipe(map((p) => p.get('id') ?? '')), toObservable(this.reload)]).pipe(
      switchMap(([id]) =>
        this.api.attempt(id).pipe(
          map((attempt): PageState => {
            this.open(attempt);
            return { status: 'ready' };
          }),
          catchError((e: unknown) => {
            const code = ApiError.from(e).code;
            return of<PageState>(code === 'test.not_found' ? { status: 'missing' } : { status: 'error', message: errorMessage(code) });
          }),
          startWith<PageState>({ status: 'loading' }),
        ),
      ),
    ),
    { initialValue: { status: 'loading' } as PageState },
  );

  protected readonly question = computed(() => this.attempt()?.questions[this.index()] ?? null);
  protected readonly total = computed(() => this.attempt()?.questions.length ?? 0);
  protected readonly answered = computed(() => (this.attempt()?.answers ?? []).filter((a) => a !== null && a !== '').length);
  protected readonly percent = computed(() => (this.total() ? Math.round(((this.index() + 1) / this.total()) * 100) : 0));
  protected readonly isLast = computed(() => this.index() === this.total() - 1);
  protected readonly title = computed(() => {
    const a = this.attempt();
    if (a?.theme_name) {
      return `Test · ${a.theme_name}`;
    }

    const level = a?.level ? a.level.toUpperCase() : '';
    return a?.kind === 'placement' ? `Positionnement · ${level}` : a?.kind === 'level' ? `Test de niveau ${level}` : 'Test';
  });

  /** Enregistre la réponse puis passe à la question suivante ; après la dernière, propose de terminer. */
  protected submit(answer: string): void {
    const attempt = this.attempt();
    if (!attempt || this.busy()) {
      return;
    }

    const index = this.index();
    this.busy.set(true);
    this.error.set(null);
    this.api.answer(attempt.id, index, answer).subscribe({
      next: () => {
        const answers = [...attempt.answers];
        answers[index] = answer;
        this.attempt.set({ ...attempt, answers });
        this.busy.set(false);
        if (this.isLast()) {
          this.finish();
        } else {
          this.index.set(index + 1);
        }
      },
      error: (e: unknown) => this.fail(e),
    });
  }

  protected go(index: number): void {
    if (index >= 0 && index < this.total() && !this.busy()) {
      this.index.set(index);
    }
  }

  /** Termine le test ; s'il reste des questions sans réponse, demande confirmation. */
  protected finish(): void {
    const attempt = this.attempt();
    if (!attempt || this.busy()) {
      return;
    }

    const missing = this.total() - this.answered();
    const confirmed$ =
      missing > 0
        ? this.confirmer.confirm({
            title: 'Terminer le test ?',
            message: `${missing} question${missing > 1 ? 's restent' : ' reste'} sans réponse : ${missing > 1 ? 'elles compteront' : 'elle comptera'} comme fausse${missing > 1 ? 's' : ''}.`,
            confirmLabel: 'Terminer',
            icon: 'flag',
          })
        : of(true);

    confirmed$
      .pipe(
        filter(Boolean),
        switchMap(() => {
          this.busy.set(true);
          this.error.set(null);
          return this.api.finish(attempt.id).pipe(
            catchError((e: unknown) => {
              this.fail(e);
              return EMPTY;
            }),
          );
        }),
      )
      .subscribe((done) => {
        if (done.kind === 'placement') {
          this.nextPlacementStep();
          return;
        }

        this.busy.set(false);
        this.attempt.set(done);
      });
  }

  /** Nouveau passage du même thème et niveau, ou du même test de niveau. */
  protected retake(): void {
    const attempt = this.attempt();
    if (!attempt?.level || this.busy()) {
      return;
    }

    const next$ = attempt.theme_id
      ? this.api.startThemeTest(attempt.theme_id, attempt.level)
      : attempt.kind === 'level'
        ? this.api.startLevelTest(attempt.level)
        : null;
    if (!next$) {
      return;
    }

    this.busy.set(true);
    next$.subscribe({
      next: (next) => {
        this.busy.set(false);
        void this.router.navigate(['/tests', next.id]);
      },
      error: (e: unknown) => this.fail(e),
    });
  }

  /**
   * Positionnement : un palier terminé enchaîne sur le suivant, sans afficher ses erreurs (spec
   * tests-positionnement-niveau, P4) ; la série finie, le résultat s'affiche sur la page du positionnement.
   */
  private nextPlacementStep(): void {
    this.api.startPlacement().subscribe({
      next: (placement) => {
        this.busy.set(false);
        void this.router.navigate(placement.attempt_id ? ['/tests', placement.attempt_id] : ['/tests/positionnement']);
      },
      error: () => {
        this.busy.set(false);
        void this.router.navigate(['/tests/positionnement']);
      },
    });
  }

  protected retry(): void {
    this.reload.update((n) => n + 1);
  }

  private open(attempt: TestAttemptDto): void {
    this.attempt.set(attempt);
    const next = attempt.answers.findIndex((a) => a === null || a === '');
    this.index.set(next < 0 ? Math.max(0, attempt.questions.length - 1) : next);
  }

  private fail(e: unknown): void {
    const code = ApiError.from(e).code;
    this.busy.set(false);
    if (code === 'test.already_finished') {
      this.retry();
      return;
    }

    this.error.set(errorMessage(code));
  }
}
