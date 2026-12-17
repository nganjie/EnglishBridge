import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { catchError, filter, of, switchMap, tap } from 'rxjs';
import { ApiError, errorMessage } from '../../core/api/api-error';
import {
  CEFR_LEVELS,
  CefrLevel,
  ContentStatus,
  DomainTreeDto,
  ITEM_TYPE_LABELS,
  ItemDto,
  ItemQuery,
  ItemType,
  PaginatedResponse,
  STATUS_LABELS,
} from '../../core/api/content-models';
import { ConfirmService } from '../../shared/ui/confirm-dialog/confirm-service';
import { AdminContentService } from '../services/admin-content-service';

const PAGE_SIZE = 50;

/** Liste filtrable des éléments, tous statuts, et panneau d'édition. */
@Component({
  selector: 'app-items-page',
  standalone: false,
  templateUrl: './items-page.html',
  styleUrl: './items-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ItemsPage implements OnInit {
  private readonly content = inject(AdminContentService);
  private readonly confirmService = inject(ConfirmService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly levels = CEFR_LEVELS;
  protected readonly types = Object.entries(ITEM_TYPE_LABELS) as [ItemType, string][];
  protected readonly statuses = Object.entries(STATUS_LABELS) as [ContentStatus, string][];
  protected readonly typeLabels = ITEM_TYPE_LABELS;

  protected readonly tree = signal<DomainTreeDto[]>([]);
  protected readonly query = signal<ItemQuery>({ offset: 0, limit: PAGE_SIZE });
  protected readonly page = signal<PaginatedResponse<ItemDto> | null>(null);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  /** Élément ouvert dans le panneau : « new » pour une création. */
  protected readonly editing = signal<ItemDto | 'new' | null>(null);
  protected search = '';

  protected readonly themeNames = computed(
    () => new Map(this.tree().flatMap((d) => d.themes.map((t) => [t.id, t.name] as const))),
  );

  protected readonly editedItem = computed(() => {
    const editing = this.editing();
    return editing === 'new' ? null : editing;
  });

  private readonly reloads = signal(0);

  constructor() {
    toObservable(computed(() => ({ query: this.query(), reload: this.reloads() })))
      .pipe(
        tap(() => this.loading.set(true)),
        switchMap(({ query }) =>
          this.content.listItems(query).pipe(
            catchError((e: unknown) => {
              this.error.set(errorMessage(ApiError.from(e).code));
              return of(null);
            }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((page) => {
        this.loading.set(false);
        if (page) {
          this.page.set(page);
        }
      });
  }

  ngOnInit(): void {
    this.loadTree();
  }

  /** L'arborescence donne les noms de thèmes et les choix du formulaire. */
  protected loadTree(): void {
    this.content
      .getTree()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: (tree) => this.tree.set(tree), error: (e: unknown) => this.error.set(errorMessage(ApiError.from(e).code)) });
  }

  protected setFilter(changes: Partial<Omit<ItemQuery, 'offset' | 'limit'>>): void {
    this.query.update((q) => ({ ...q, ...changes, offset: 0 }));
  }

  protected applySearch(): void {
    this.setFilter({ q: this.search.trim() || null });
  }

  protected setOffset(offset: number): void {
    this.query.update((q) => ({ ...q, offset }));
  }

  protected onSaved(): void {
    this.editing.set(null);
    this.reloads.update((n) => n + 1);
  }

  protected delete(item: ItemDto): void {
    this.confirmService
      .confirm({ title: 'Confirmer la suppression', message: `Supprimer « ${item.english} » ?`, confirmLabel: 'Supprimer' })
      .pipe(
        filter(Boolean),
        switchMap(() => this.content.deleteItem(item.id)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          this.error.set(null);
          this.reloads.update((n) => n + 1);
        },
        error: (e: unknown) => this.error.set(errorMessage(ApiError.from(e).code)),
      });
  }

  protected levelValue(value: string): CefrLevel | null {
    return (value || null) as CefrLevel | null;
  }

  protected typeValue(value: string): ItemType | null {
    return (value || null) as ItemType | null;
  }

  protected statusValue(value: string): ContentStatus | null {
    return (value || null) as ContentStatus | null;
  }
}
