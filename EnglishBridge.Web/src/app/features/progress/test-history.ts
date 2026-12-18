import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { ProgressApi } from '../../core/api/progress-api';
import { loadOn } from './progress-format';

const PAGE_SIZE = 20;
const DATE_FORMAT = new Intl.DateTimeFormat('fr-FR', { day: 'numeric', month: 'short', year: 'numeric' });

/** Tests de fin de thème terminés, du plus récent au plus ancien (T10). */
@Component({
  selector: 'app-test-history',
  standalone: false,
  templateUrl: './test-history.html',
  styleUrl: './test-history.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TestHistory {
  private readonly api = inject(ProgressApi);
  private readonly request = signal({ offset: 0, attempt: 0 });

  protected readonly state = loadOn(this.request, ({ offset }) => this.api.testHistory(offset, PAGE_SIZE));

  protected date(value: string): string {
    return DATE_FORMAT.format(new Date(value));
  }

  protected goTo(offset: number): void {
    this.request.update((r) => ({ ...r, offset }));
  }

  protected retry(): void {
    this.request.update((r) => ({ ...r, attempt: r.attempt + 1 }));
  }
}
