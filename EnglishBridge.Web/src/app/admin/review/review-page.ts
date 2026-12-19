import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { catchError, filter, of, switchMap, tap } from 'rxjs';
import { ApiError, errorMessage } from '../../core/api/api-error';
import {
  CEFR_LEVELS,
  CefrLevel,
  DomainTreeDto,
  ExerciseDto,
  ITEM_TYPE_LABELS,
  ItemDto,
  ItemType,
  LessonDto,
  PaginatedResponse,
  ReviewEntryDto,
  ReviewKind,
  ReviewQuery,
  ReviewReport,
  ReviewSelection,
} from '../../core/api/content-models';
import { ConfirmService } from '../../shared/ui/confirm-dialog/confirm-service';
import { AdminContentService } from '../services/admin-content-service';
import { ReviewCounter } from '../services/review-counter';

const PAGE_SIZE = 50;

type Decision = 'validate' | 'reject';

/** File de validation : le contenu ajouté ou modifié par l'IA attend ma décision. */
@Component({
  selector: 'app-review-page',
  standalone: false,
  templateUrl: './review-page.html',
  styleUrl: './review-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ReviewPage implements OnInit {
  private readonly content = inject(AdminContentService);
  private readonly confirmService = inject(ConfirmService);
  private readonly counter = inject(ReviewCounter);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly levels = CEFR_LEVELS;
  protected readonly types = Object.entries(ITEM_TYPE_LABELS) as [ItemType, string][];
  protected readonly typeLabels = ITEM_TYPE_LABELS;

  protected readonly tree = signal<DomainTreeDto[]>([]);
  protected readonly query = signal<ReviewQuery>({ status: 'pending_review', offset: 0, limit: PAGE_SIZE });
  protected readonly page = signal<PaginatedResponse<ReviewEntryDto> | null>(null);
  protected readonly loading = signal(true);
  protected readonly busy = signal(false);
  /** Motif envoyé avec un rejet, lu par l'IA (spec charte-editoriale, CE5). */
  protected readonly reason = signal('');
  protected readonly error = signal<string | null>(null);
  /** Message après « Tout valider » (spec validation-globale). */
  protected readonly notice = signal<string | null>(null);
  protected readonly report = signal<ReviewReport | null>(null);
  protected readonly selected = signal<ReadonlySet<string>>(new Set());
  protected readonly editingItem = signal<ItemDto | null>(null);
  protected readonly editingLesson = signal<LessonDto | null>(null);
  protected readonly editingExercise = signal<ExerciseDto | null>(null);

  protected readonly rows = computed(() => this.page()?.data ?? []);
  protected readonly allSelected = computed(() => this.rows().length > 0 && this.rows().every((r) => this.selected().has(key(r))));
  protected readonly selectionCount = computed(() => this.selected().size);
  protected readonly showingRejected = computed(() => this.query().status === 'rejected');
  /** Nombre de contenus « à vérifier » qui répondent aux filtres : ce que « Tout valider » validera. */
  protected readonly pendingTotal = computed(() => (this.showingRejected() ? 0 : (this.page()?.meta.total ?? 0)));

  private readonly reloads = signal(0);
  /** Textes des lignes du dernier lot, pour nommer celles refusées même si elles ont quitté la liste. */
  private readonly decidedTexts = signal<ReadonlyMap<string, string>>(new Map());

  constructor() {
    toObservable(computed(() => ({ query: this.query(), reload: this.reloads() })))
      .pipe(
        tap(() => this.loading.set(true)),
        switchMap(({ query }) =>
          this.content.listReview(query).pipe(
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
        this.selected.set(new Set());
        if (page) {
          this.page.set(page);
        }
      });
  }

  ngOnInit(): void {
    this.content
      .getTree()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: (tree) => this.tree.set(tree), error: (e: unknown) => this.fail(e) });
  }

  protected setFilter(changes: Partial<Omit<ReviewQuery, 'offset' | 'limit'>>): void {
    this.report.set(null);
    this.query.update((q) => ({ ...q, ...changes, offset: 0 }));
  }

  protected setOffset(offset: number): void {
    this.query.update((q) => ({ ...q, offset }));
  }

  protected isSelected(entry: ReviewEntryDto): boolean {
    return this.selected().has(key(entry));
  }

  protected toggle(entry: ReviewEntryDto): void {
    this.selected.update((set) => {
      const next = new Set(set);
      if (!next.delete(key(entry))) {
        next.add(key(entry));
      }
      return next;
    });
  }

  protected toggleAll(): void {
    this.selected.set(this.allSelected() ? new Set() : new Set(this.rows().map(key)));
  }

  protected decideOne(entry: ReviewEntryDto, decision: Decision): void {
    this.apply(decision, [entry]);
  }

  protected decideSelection(decision: Decision): void {
    const entries = this.rows().filter((r) => this.selected().has(key(r)));
    if (decision === 'validate') {
      this.apply(decision, entries);
      return;
    }

    this.confirmService
      .confirm({
        title: 'Confirmer le rejet',
        message: `Rejeter ${entries.length} contenu${entries.length > 1 ? 's' : ''} ?`,
        confirmLabel: 'Rejeter',
      })
      .pipe(filter(Boolean), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.apply(decision, entries));
  }

  protected validateAll(): void {
    const total = this.pendingTotal();
    const filtered = Boolean(this.query().kind || this.query().theme_id || this.query().level || this.query().type);
    this.confirmService
      .confirm({
        title: 'Tout valider',
        message: `Valider ${total} contenu${total > 1 ? 's' : ''} à vérifier${filtered ? ' qui répond' + (total > 1 ? 'ent' : '') + ' aux filtres' : ''} ? Ils deviennent visibles par les apprenants.`,
        confirmLabel: 'Tout valider',
      })
      .pipe(
        filter(Boolean),
        tap(() => this.busy.set(true)),
        switchMap(() => this.content.validateAll(this.query())),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (report) => {
          this.busy.set(false);
          this.error.set(null);
          this.report.set(null);
          this.selected.set(new Set());
          this.notice.set(`${report.total} contenu${report.total > 1 ? 's' : ''} validé${report.total > 1 ? 's' : ''}.`);
          this.reload();
        },
        error: (e: unknown) => {
          this.busy.set(false);
          this.fail(e);
        },
      });
  }

  protected edit(entry: ReviewEntryDto): void {
    const done = { error: (e: unknown) => this.fail(e) };
    if (entry.kind === 'item') {
      this.content.getItem(entry.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ ...done, next: (dto) => this.editingItem.set(dto) });
    } else if (entry.kind === 'lesson') {
      this.content.getLesson(entry.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ ...done, next: (dto) => this.editingLesson.set(dto) });
    } else if (entry.kind === 'exercise') {
      this.content.getExercise(entry.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ ...done, next: (dto) => this.editingExercise.set(dto) });
    }
  }

  protected closeEditor(saved: boolean): void {
    this.editingItem.set(null);
    this.editingLesson.set(null);
    this.editingExercise.set(null);
    if (saved) {
      this.reload();
    }
  }

  protected failureMessage(code: string | null): string {
    return errorMessage(code ?? 'server.unexpected');
  }

  protected entryText(id: string): string {
    return this.decidedTexts().get(id) ?? id;
  }

  protected kindValue(value: string): ReviewKind | null {
    return (value || null) as ReviewKind | null;
  }

  protected levelValue(value: string): CefrLevel | null {
    return (value || null) as CefrLevel | null;
  }

  protected typeValue(value: string): ItemType | null {
    return (value || null) as ItemType | null;
  }

  private apply(decision: Decision, entries: readonly ReviewEntryDto[]): void {
    if (entries.length === 0) {
      return;
    }

    const selection: ReviewSelection = {
      items: entries.filter((e) => e.kind === 'item').map(({ id, version }) => ({ id, version })),
      lessons: entries.filter((e) => e.kind === 'lesson').map(({ id, version }) => ({ id, version })),
      exercises: entries.filter((e) => e.kind === 'exercise').map(({ id, version }) => ({ id, version })),
      resources: entries.filter((e) => e.kind === 'resource').map(({ id, version }) => ({ id, version })),
      ...(decision === 'reject' && this.reason().trim() ? { reason: this.reason().trim() } : {}),
    };
    this.decidedTexts.set(new Map(entries.map((e) => [e.id, e.text])));
    this.busy.set(true);
    (decision === 'validate' ? this.content.validate(selection) : this.content.reject(selection))
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (report) => {
          this.busy.set(false);
          this.error.set(null);
          this.report.set(report.failed > 0 ? report : null);
          if (decision === 'reject') {
            this.reason.set('');
          }
          this.reload();
        },
        error: (e: unknown) => {
          this.busy.set(false);
          this.fail(e);
        },
      });
  }

  private reload(): void {
    this.reloads.update((n) => n + 1);
    this.counter.refresh();
  }

  private fail(error: unknown): void {
    this.error.set(errorMessage(ApiError.from(error).code));
  }
}

function key(entry: Pick<ReviewEntryDto, 'kind' | 'id'>): string {
  return `${entry.kind}:${entry.id}`;
}
