import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { ProgressApi } from '../../core/api/progress-api';
import { loadOn, plural } from './progress-format';

/** Les mots les plus ratés sur 30 jours, avec un lien vers leur thème (T9). */
@Component({
  selector: 'app-weak-items',
  standalone: false,
  templateUrl: './weak-items.html',
  styleUrl: './weak-items.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class WeakItems {
  private readonly api = inject(ProgressApi);
  private readonly attempt = signal(0);

  protected readonly state = loadOn(this.attempt, () => this.api.weakItems());
  protected readonly plural = plural;

  protected retry(): void {
    this.attempt.update((n) => n + 1);
  }
}
