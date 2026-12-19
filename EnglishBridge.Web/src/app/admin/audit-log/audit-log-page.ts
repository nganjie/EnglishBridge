import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { catchError, of, switchMap, tap } from 'rxjs';
import { ApiError, errorMessage } from '../../core/api/api-error';
import {
  ACTION_LABELS,
  ACTOR_LABELS,
  ActorType,
  AuditLogEntryDto,
  AuditLogQuery,
  ENTITY_LABELS,
  PaginatedResponse,
} from '../../core/api/content-models';
import { AdminContentService } from '../services/admin-content-service';

interface FieldChange {
  field: string;
  before: string;
  after: string;
  changed: boolean;
}

/** Journal des actions : qui a créé, modifié ou supprimé quoi, avec l'avant et l'après. */
@Component({
  selector: 'app-audit-log-page',
  standalone: false,
  templateUrl: './audit-log-page.html',
  styleUrl: './audit-log-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AuditLogPage {
  private readonly content = inject(AdminContentService);

  protected readonly actorLabels = ACTOR_LABELS;
  protected readonly actionLabels = ACTION_LABELS;
  protected readonly entityLabels = ENTITY_LABELS;
  protected readonly actors = Object.entries(ACTOR_LABELS) as [ActorType, string][];
  protected readonly entities = Object.entries(ENTITY_LABELS);

  protected readonly query = signal<AuditLogQuery>({ offset: 0, limit: 50 });
  protected readonly page = signal<PaginatedResponse<AuditLogEntryDto> | null>(null);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly expanded = signal<string | null>(null);
  protected readonly undoing = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);

  protected readonly dateFormat = new Intl.DateTimeFormat('fr-FR', { dateStyle: 'short', timeStyle: 'medium' });

  constructor() {
    toObservable(this.query)
      .pipe(
        tap(() => this.loading.set(true)),
        switchMap((query) =>
          this.content.listAuditLog(query).pipe(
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
          this.error.set(null);
          this.page.set(page);
        }
      });
  }

  protected setFilter(changes: Partial<Pick<AuditLogQuery, 'actor_type' | 'entity_type'>>): void {
    this.query.update((q) => ({ ...q, ...changes, offset: 0 }));
  }

  protected setOffset(offset: number): void {
    this.query.update((q) => ({ ...q, offset }));
  }

  /** L'annulation est elle-même journalisée : elle peut à son tour être annulée. */
  protected undo(entry: AuditLogEntryDto): void {
    if (this.undoing()) {
      return;
    }

    this.undoing.set(entry.id);
    this.notice.set(null);
    this.error.set(null);
    this.content.undoAuditEntry(entry.id).subscribe({
      next: () => {
        this.undoing.set(null);
        this.notice.set(`${this.actionLabels[entry.action]} annulée : ${this.label(entry)}.`);
        this.query.update((q) => ({ ...q, offset: 0 }));
      },
      error: (e: unknown) => {
        this.undoing.set(null);
        this.error.set(errorMessage(ApiError.from(e).code));
      },
    });
  }

  protected toggle(id: string): void {
    this.expanded.update((current) => (current === id ? null : id));
  }

  /** Nom lisible de l'entité concernée, pris dans l'après (ou l'avant pour une suppression). */
  protected label(entry: AuditLogEntryDto): string {
    const values = entry.after ?? entry.before ?? {};
    const label = values['english'] ?? values['title'] ?? values['name'];
    return typeof label === 'string' ? label : entry.entity_id.slice(0, 8);
  }

  protected changes(entry: AuditLogEntryDto): FieldChange[] {
    const before = entry.before ?? {};
    const after = entry.after ?? {};
    const fields = [...new Set([...Object.keys(before), ...Object.keys(after)])].filter((f) => f !== 'id');
    return fields.map((field) => {
      const b = format(before[field]);
      const a = format(after[field]);
      return { field, before: entry.before ? b : '', after: entry.after ? a : '', changed: b !== a };
    });
  }

  protected formatDate(value: string): string {
    return this.dateFormat.format(new Date(value));
  }

  protected actorValue(value: string): ActorType | null {
    return (value || null) as ActorType | null;
  }
}

function format(value: unknown): string {
  if (value === null || value === undefined) {
    return '—';
  }

  if (Array.isArray(value)) {
    return value.map((v) => (typeof v === 'object' && v ? Object.values(v).join(' / ') : String(v))).join('\n');
  }

  return typeof value === 'object' ? JSON.stringify(value) : String(value);
}
