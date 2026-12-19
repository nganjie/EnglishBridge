import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { LearnerMistakeDto } from '../../core/api/mistake-models';
import { MistakeApi } from '../../core/api/mistake-api';
import { MISTAKE_CATEGORY_LABELS } from '../../core/api/writing-models';
import { loadOn, plural } from './progress-format';

/**
 * Pièges de l'apprenant : les erreurs relevées par l'IA dans ses rédactions et ses conversations, les plus
 * fréquentes d'abord (spec faux-amis, FA3). « Compris » retire un piège ; il revient s'il est refait.
 */
@Component({
  selector: 'app-learner-mistakes',
  standalone: false,
  templateUrl: './learner-mistakes.html',
  styleUrl: './learner-mistakes.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LearnerMistakes {
  private readonly api = inject(MistakeApi);
  private readonly attempt = signal(0);
  private readonly removed = signal<ReadonlySet<string>>(new Set());

  protected readonly state = loadOn(this.attempt, () => this.api.list());
  protected readonly mistakes = computed(() => {
    const s = this.state();
    const removed = this.removed();
    return s.status === 'ready' ? s.data.mistakes.filter((m) => !removed.has(m.id)) : [];
  });
  protected readonly hidden = computed(() => {
    const s = this.state();
    return s.status === 'ready' ? Math.max(0, s.data.total - s.data.mistakes.length) : 0;
  });
  protected readonly pending = signal<string | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly categories = MISTAKE_CATEGORY_LABELS;
  protected readonly plural = plural;

  protected retry(): void {
    this.removed.set(new Set());
    this.attempt.update((n) => n + 1);
  }

  protected dismiss(mistake: LearnerMistakeDto): void {
    this.pending.set(mistake.id);
    this.error.set(null);
    this.api.dismiss(mistake.id).subscribe({
      next: () => this.remove(mistake.id),
      error: (e: unknown) => {
        const code = ApiError.from(e).code;
        if (code === 'mistake.not_found') {
          this.remove(mistake.id);
        } else {
          this.pending.set(null);
          this.error.set(errorMessage(code));
        }
      },
    });
  }

  private remove(id: string): void {
    this.pending.set(null);
    this.removed.update((set) => new Set([...set, id]));
  }
}
