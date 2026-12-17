import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { catchError, map, of, startWith, switchMap } from 'rxjs';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { CatalogDomainDto, CatalogThemeDto, CEFR_LEVELS, CefrLevel } from '../../core/api/content-models';
import { LearnerApi } from '../../core/api/learner-api';
import { DomainVisual, domainVisual } from '../../shared/domain-visual';

type CatalogState =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'ready'; domains: CatalogDomainDto[] };

interface ThemeCard {
  theme: CatalogThemeDto;
  levels: CefrLevel[];
  items: number;
  lessons: number;
}

interface DomainSection {
  domain: CatalogDomainDto;
  visual: DomainVisual;
  themes: ThemeCard[];
  items: number;
}

/** Parcours : domaines et thèmes du contenu validé, filtrables par niveau. */
@Component({
  selector: 'app-catalog-page',
  standalone: false,
  templateUrl: './catalog-page.html',
  styleUrl: './catalog-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CatalogPage {
  private readonly api = inject(LearnerApi);
  private readonly attempt = signal(0);

  /** Niveau choisi dans le filtre ; null = tous. */
  protected readonly level = signal<CefrLevel | null>(null);

  protected readonly state = toSignal(
    toObservable(this.attempt).pipe(
      switchMap(() =>
        this.api.catalog().pipe(
          map((domains): CatalogState => ({ status: 'ready', domains })),
          catchError((e: unknown) => of<CatalogState>({ status: 'error', message: errorMessage(ApiError.from(e).code) })),
          startWith<CatalogState>({ status: 'loading' }),
        ),
      ),
    ),
    { initialValue: { status: 'loading' } as CatalogState },
  );

  private readonly domains = computed(() => {
    const state = this.state();
    return state.status === 'ready' ? state.domains : [];
  });

  /** Niveaux présents dans le catalogue, dans l'ordre du CECRL. */
  protected readonly levels = computed(() => {
    const present = new Set(this.domains().flatMap((d) => d.themes.flatMap((t) => levelsOf(t))));
    return CEFR_LEVELS.filter((level) => present.has(level));
  });

  protected readonly sections = computed<DomainSection[]>(() => {
    const level = this.level();
    return this.domains()
      .map((domain, index) => {
        const themes = domain.themes
          .map((theme) => toCard(theme, level))
          .filter((card) => level === null || card.items + card.lessons > 0)
          // Les thèmes qui ont du contenu d'abord ; l'ordre d'origine est gardé à l'intérieur de chaque groupe.
          .sort((a, b) => Number(b.levels.length > 0) - Number(a.levels.length > 0));
        return { domain, visual: domainVisual(domain.name, index), themes, items: themes.reduce((s, c) => s + c.items, 0) };
      })
      .filter((section) => section.themes.length > 0);
  });

  protected readonly summary = computed(() => {
    const domains = this.sections().length;
    const themes = this.sections().reduce((sum, s) => sum + s.themes.length, 0);
    return `${domains} ${domains > 1 ? 'domaines' : 'domaine'} · ${themes} ${themes > 1 ? 'thèmes' : 'thème'}`;
  });

  protected setLevel(level: CefrLevel | null): void {
    this.level.set(level);
  }

  protected retry(): void {
    this.attempt.update((n) => n + 1);
  }
}

function levelsOf(theme: CatalogThemeDto): CefrLevel[] {
  return [...theme.item_counts, ...theme.lesson_counts].filter((c) => c.count > 0).map((c) => c.level);
}

function toCard(theme: CatalogThemeDto, level: CefrLevel | null): ThemeCard {
  const count = (counts: CatalogThemeDto['item_counts']) =>
    counts.filter((c) => level === null || c.level === level).reduce((sum, c) => sum + c.count, 0);
  const present = new Set(levelsOf(theme));
  return {
    theme,
    levels: CEFR_LEVELS.filter((l) => present.has(l)),
    items: count(theme.item_counts),
    lessons: count(theme.lesson_counts),
  };
}
