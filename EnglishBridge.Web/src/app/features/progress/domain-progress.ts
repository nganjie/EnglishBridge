import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { ProgressApi } from '../../core/api/progress-api';
import { loadOn, plural } from './progress-format';

/** Avancement par domaine, thèmes dépliables ; un thème ouvre sa page au niveau à travailler (T8). */
@Component({
  selector: 'app-domain-progress',
  standalone: false,
  templateUrl: './domain-progress.html',
  styleUrl: './domain-progress.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DomainProgress {
  private readonly api = inject(ProgressApi);
  private readonly attempt = signal(0);

  protected readonly state = loadOn(this.attempt, () => this.api.domains());
  protected readonly open = signal<ReadonlySet<string>>(new Set());
  protected readonly plural = plural;

  protected toggle(domainId: string): void {
    this.open.update((open) => {
      const next = new Set(open);
      if (!next.delete(domainId)) {
        next.add(domainId);
      }

      return next;
    });
  }

  protected retry(): void {
    this.attempt.update((n) => n + 1);
  }
}
