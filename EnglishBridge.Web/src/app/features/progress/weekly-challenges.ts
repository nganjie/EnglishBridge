import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { ChallengeDto, ChallengeKind } from '../../core/api/challenge-models';
import { ConversationApi } from '../../core/api/conversation-api';
import { ProgressApi } from '../../core/api/progress-api';
import { loadOn, plural } from './progress-format';

const ICONS: Record<ChallengeKind, string> = { conversation: 'message-circle', writing: 'pencil', regularity: 'flame' };
const TONES: Record<ChallengeKind, string> = { conversation: 'coral', writing: 'mint', regularity: 'sun' };
const UNITS: Record<ChallengeKind, [string, string]> = {
  conversation: ['réplique', 'répliques'],
  writing: ['mot', 'mots'],
  regularity: ['jour', 'jours'],
};

/**
 * « Défis de la semaine » (spec defis-hebdomadaires, DH5 à DH7) : trois défis et leur progression ; chacun ouvre
 * la page où le relever (la conversation démarre directement dans la situation du défi).
 */
@Component({
  selector: 'app-weekly-challenges',
  standalone: false,
  templateUrl: './weekly-challenges.html',
  styleUrl: './weekly-challenges.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class WeeklyChallenges {
  private readonly api = inject(ProgressApi);
  private readonly conversations = inject(ConversationApi);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly attempt = signal(0);

  protected readonly state = loadOn(this.attempt, () => this.api.challenges());
  protected readonly starting = signal(false);
  protected readonly startError = signal<string | null>(null);
  protected readonly plural = plural;
  protected readonly icons = ICONS;
  protected readonly tones = TONES;

  protected retry(): void {
    this.attempt.update((n) => n + 1);
  }

  protected progressLabel(c: ChallengeDto): string {
    const [one, many] = UNITS[c.kind];
    return `${c.progress} / ${plural(c.target, one, many)}`;
  }

  protected percent(c: ChallengeDto): number {
    return c.target === 0 ? 0 : Math.round((c.progress * 100) / c.target);
  }

  /** Oral : démarre une conversation dans la situation du défi. */
  protected talk(c: ChallengeDto): void {
    if (!c.scenario_id || this.starting()) {
      return;
    }

    this.starting.set(true);
    this.startError.set(null);
    this.conversations
      .start(c.scenario_id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (conversation) => void this.router.navigate(['/parler', conversation.id]),
        error: (e: unknown) => {
          this.starting.set(false);
          this.startError.set(errorMessage(ApiError.from(e).code));
        },
      });
  }
}
