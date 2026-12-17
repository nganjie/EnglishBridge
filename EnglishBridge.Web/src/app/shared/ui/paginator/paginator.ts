import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { PageMeta } from '../../../core/api/content-models';

@Component({
  selector: 'app-paginator',
  standalone: false,
  template: `
    <nav class="paginator" aria-label="Pagination">
      <span class="muted">{{ range() }}</span>
      <button type="button" class="icon-button" aria-label="Page précédente" title="Page précédente"
        [disabled]="meta().offset === 0" (click)="go(meta().offset - meta().limit)">
        <svg lucideChevronLeft aria-hidden="true"></svg>
      </button>
      <button type="button" class="icon-button" aria-label="Page suivante" title="Page suivante"
        [disabled]="meta().offset + meta().limit >= meta().total" (click)="go(meta().offset + meta().limit)">
        <svg lucideChevronRight aria-hidden="true"></svg>
      </button>
    </nav>
  `,
  styles: `
    .paginator {
      display: flex;
      align-items: center;
      justify-content: flex-end;
      gap: var(--space-1);
      font-size: var(--font-size-sm);
    }
    .muted { margin-right: var(--space-2); }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Paginator {
  readonly meta = input.required<PageMeta>();
  readonly offsetChange = output<number>();

  protected readonly range = computed(() => {
    const { offset, limit, total } = this.meta();
    return total === 0 ? '0 résultat' : `${offset + 1}–${Math.min(offset + limit, total)} sur ${total}`;
  });

  protected go(offset: number): void {
    this.offsetChange.emit(Math.max(0, offset));
  }
}
