import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { catchError, combineLatest, forkJoin, map, of, startWith, switchMap } from 'rxjs';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { CEFR_LEVELS, CatalogDomainDto, CefrLevel, ItemDto, LessonDto } from '../../core/api/content-models';
import { LearnerApi } from '../../core/api/learner-api';
import { StudyApi } from '../../core/api/study-api';
import { TestApi } from '../../core/api/test-api';
import { LessonExerciseDto, ThemeTestStatusDto } from '../../core/api/test-models';
import { MasteryState, ThemeProgressDto } from '../../core/api/study-models';
import { DomainVisual, domainVisual } from '../../shared/domain-visual';

type Tab = 'items' | 'lessons';

interface ThemeContent {
  name: string;
  domainName: string;
  description: string | null;
  visual: DomainVisual;
  items: ItemDto[];
  lessons: LessonDto[];
  /** Progression de l'apprenant ; null si elle n'a pas pu être lue (la page reste consultable). */
  progress: ThemeProgressDto | null;
}

type ThemeState =
  | { status: 'loading' }
  | { status: 'missing' }
  | { status: 'error'; message: string }
  | { status: 'ready'; theme: ThemeContent };

/** Contenu validé d'un thème, niveau par niveau : éléments et mini-cours. */
@Component({
  selector: 'app-theme-page',
  standalone: false,
  templateUrl: './theme-page.html',
  styleUrl: './theme-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ThemePage {
  private readonly api = inject(LearnerApi);
  private readonly study = inject(StudyApi);
  private readonly tests = inject(TestApi);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly attempt = signal(0);

  protected readonly tab = signal<Tab>('items');
  /** Mini-cours affiché dans l'onglet Mini-cours (par défaut, le premier du niveau). */
  private readonly lessonId = signal<string | null>(null);

  protected readonly state = toSignal(
    combineLatest([this.route.paramMap.pipe(map((params) => params.get('id') ?? '')), toObservable(this.attempt)]).pipe(
      switchMap(([id]) =>
        forkJoin({
          catalog: this.api.catalog(),
          items: this.api.themeItems(id),
          lessons: this.api.themeLessons(id),
          progress: this.study.themeProgress(id).pipe(catchError(() => of(null))),
        }).pipe(
          map(({ catalog, items, lessons, progress }): ThemeState => toState(id, catalog, items, lessons, progress)),
          catchError((e: unknown) => {
            const error = ApiError.from(e);
            return of<ThemeState>(
              error.code === 'content.not_found' ? { status: 'missing' } : { status: 'error', message: errorMessage(error.code) },
            );
          }),
          startWith<ThemeState>({ status: 'loading' }),
        ),
      ),
    ),
    { initialValue: { status: 'loading' } as ThemeState },
  );

  private readonly requestedLevel = toSignal(this.route.queryParamMap.pipe(map((params) => params.get('level'))), {
    initialValue: null,
  });

  private readonly theme = computed(() => {
    const state = this.state();
    return state.status === 'ready' ? state.theme : null;
  });

  /** Niveaux qui ont du contenu, dans l'ordre du CECRL. */
  protected readonly levels = computed(() => {
    const theme = this.theme();
    const present = new Set([...(theme?.items ?? []), ...(theme?.lessons ?? [])].map((c) => c.level));
    return CEFR_LEVELS.filter((level) => present.has(level));
  });

  protected readonly level = computed<CefrLevel | null>(() => {
    const levels = this.levels();
    const requested = this.requestedLevel() as CefrLevel | null;
    return requested && levels.includes(requested) ? requested : (levels[0] ?? null);
  });

  protected readonly items = computed(() => (this.theme()?.items ?? []).filter((i) => i.level === this.level()));
  protected readonly lessons = computed(() => (this.theme()?.lessons ?? []).filter((l) => l.level === this.level()));
  protected readonly lesson = computed(() => {
    const lessons = this.lessons();
    return lessons.find((l) => l.id === this.lessonId()) ?? lessons[0] ?? null;
  });

  /** État de chaque élément pour l'apprenant. */
  protected readonly states = computed(() => {
    const progress = this.theme()?.progress;
    return new Map<string, MasteryState>((progress?.items ?? []).map((p) => [p.item_id, p.state]));
  });

  /** « Apprendre ce niveau » n'a de sens que s'il reste des éléments jamais vus. */
  protected readonly canLearn = computed(() => {
    const theme = this.theme();
    return !!theme?.progress && this.items().some((i) => this.states().get(i.id) === 'new');
  });

  /** « Réviser ce niveau » dès qu'un élément du niveau affiché a déjà été vu (spec revision-a-la-demande, A1). */
  protected readonly canPractice = computed(() => this.items().some((i) => (this.states().get(i.id) ?? 'new') !== 'new'));

  protected readonly isFocus = computed(() => {
    const progress = this.theme()?.progress;
    return !!progress?.is_focus && progress.focus_level === this.level();
  });

  protected readonly themeId = toSignal(this.route.paramMap.pipe(map((params) => params.get('id') ?? '')), { initialValue: '' });

  /** Test de fin de thème du niveau affiché ; null tant qu'il n'est pas lu (ou s'il n'a pas pu l'être). */
  protected readonly testStatus = toSignal(
    combineLatest([toObservable(this.themeId), toObservable(this.level)]).pipe(
      switchMap(([id, level]) =>
        id && level ? this.tests.themeStatus(id, level).pipe(catchError(() => of(null)), startWith(null)) : of(null),
      ),
    ),
    { initialValue: null as ThemeTestStatusDto | null },
  );

  /** Exercices de vérification du mini-cours affiché, lus à l'ouverture de l'onglet Mini-cours. */
  protected readonly lessonExercises = toSignal(
    combineLatest([toObservable(this.tab), toObservable(this.lesson)]).pipe(
      switchMap(([tab, lesson]) =>
        tab === 'lessons' && lesson ? this.tests.lessonExercises(lesson.id).pipe(catchError(() => of([]))) : of([]),
      ),
    ),
    { initialValue: [] as LessonExerciseDto[] },
  );

  protected readonly starting = signal(false);
  protected readonly testError = signal<string | null>(null);

  /** Démarre (ou reprend) le test du niveau affiché. */
  protected takeTest(): void {
    const level = this.level();
    const id = this.themeId();
    if (!level || !id || this.starting()) {
      return;
    }

    this.starting.set(true);
    this.testError.set(null);
    this.tests.startThemeTest(id, level).subscribe({
      next: (attempt) => void this.router.navigate(['/tests', attempt.id]),
      error: (e: unknown) => {
        this.starting.set(false);
        this.testError.set(errorMessage(ApiError.from(e).code));
      },
    });
  }

  protected readonly learning = signal(false);
  protected readonly learnError = signal<string | null>(null);

  /** Fait de ce thème et de ce niveau le thème en cours, puis ouvre la session. */
  protected learn(): void {
    const level = this.level();
    const id = this.route.snapshot.paramMap.get('id');
    if (!level || !id || this.learning()) {
      return;
    }

    this.learning.set(true);
    this.learnError.set(null);
    this.study.setFocus(id, level).subscribe({
      next: () => void this.router.navigate(['/session']),
      error: (e: unknown) => {
        this.learning.set(false);
        this.learnError.set(errorMessage(ApiError.from(e).code));
      },
    });
  }

  protected selectLesson(id: string): void {
    this.lessonId.set(id);
  }

  protected setLevel(level: CefrLevel): void {
    void this.router.navigate([], { relativeTo: this.route, queryParams: { level }, replaceUrl: true });
  }

  protected retry(): void {
    this.attempt.update((n) => n + 1);
  }
}

function toState(
  id: string,
  catalog: CatalogDomainDto[],
  items: ItemDto[],
  lessons: LessonDto[],
  progress: ThemeProgressDto | null,
): ThemeState {
  for (const [index, domain] of catalog.entries()) {
    const theme = domain.themes.find((t) => t.id === id);
    if (theme) {
      return {
        status: 'ready',
        theme: {
          name: theme.name,
          domainName: domain.name,
          description: theme.description,
          visual: domainVisual(domain.name, index),
          items,
          lessons,
          progress,
        },
      };
    }
  }

  return { status: 'missing' };
}

