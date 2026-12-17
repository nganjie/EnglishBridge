import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { catchError, combineLatest, forkJoin, map, of, startWith, switchMap } from 'rxjs';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { CEFR_LEVELS, CatalogDomainDto, CefrLevel, ItemDto, LessonDto } from '../../core/api/content-models';
import { LearnerApi } from '../../core/api/learner-api';

type Tab = 'items' | 'lessons';

interface ThemeContent {
  name: string;
  domainName: string;
  description: string | null;
  items: ItemDto[];
  lessons: LessonDto[];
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
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly attempt = signal(0);

  protected readonly tab = signal<Tab>('items');

  protected readonly state = toSignal(
    combineLatest([this.route.paramMap.pipe(map((params) => params.get('id') ?? '')), toObservable(this.attempt)]).pipe(
      switchMap(([id]) =>
        forkJoin({ catalog: this.api.catalog(), items: this.api.themeItems(id), lessons: this.api.themeLessons(id) }).pipe(
          map(({ catalog, items, lessons }): ThemeState => toState(id, catalog, items, lessons)),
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

  protected setLevel(level: CefrLevel): void {
    void this.router.navigate([], { relativeTo: this.route, queryParams: { level }, replaceUrl: true });
  }

  protected retry(): void {
    this.attempt.update((n) => n + 1);
  }
}

function toState(id: string, catalog: CatalogDomainDto[], items: ItemDto[], lessons: LessonDto[]): ThemeState {
  for (const domain of catalog) {
    const theme = domain.themes.find((t) => t.id === id);
    if (theme) {
      return { status: 'ready', theme: { name: theme.name, domainName: domain.name, description: theme.description, items, lessons } };
    }
  }

  return { status: 'missing' };
}

