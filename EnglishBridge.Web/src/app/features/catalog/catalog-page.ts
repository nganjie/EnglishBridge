import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { catchError, map, of, startWith, switchMap } from 'rxjs';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { CatalogDomainDto, CatalogThemeDto, CEFR_LEVELS, CefrLevel } from '../../core/api/content-models';
import { LearnerApi } from '../../core/api/learner-api';

type CatalogState =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'ready'; domains: CatalogDomainDto[] };

/** Accueil apprenant : domaines et thèmes du contenu validé. */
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

  protected retry(): void {
    this.attempt.update((n) => n + 1);
  }

  protected levels(theme: CatalogThemeDto): CefrLevel[] {
    const present = new Set([...theme.item_counts, ...theme.lesson_counts].map((c) => c.level));
    return CEFR_LEVELS.filter((level) => present.has(level));
  }

  protected itemCount(theme: CatalogThemeDto): number {
    return theme.item_counts.reduce((sum, c) => sum + c.count, 0);
  }

  protected lessonCount(theme: CatalogThemeDto): number {
    return theme.lesson_counts.reduce((sum, c) => sum + c.count, 0);
  }

  protected hasContent(theme: CatalogThemeDto): boolean {
    return this.itemCount(theme) + this.lessonCount(theme) > 0;
  }
}
