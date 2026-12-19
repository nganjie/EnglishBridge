import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { forkJoin } from 'rxjs';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { ConversationApi } from '../../core/api/conversation-api';
import { ConversationOptionsDto, ConversationSummaryDto } from '../../core/api/conversation-models';
import { CEFR_LEVELS, CefrLevel } from '../../core/api/content-models';

type ScenariosState =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'ready'; options: ConversationOptionsDto; history: ConversationSummaryDto[] };

/**
 * Page « Parler » (spec conversations-ia, CI1, CI2, CI9) : les situations par niveau, le niveau travaillé d'abord,
 * et l'historique des conversations.
 */
@Component({
  selector: 'app-scenarios-page',
  standalone: false,
  templateUrl: './scenarios-page.html',
  styleUrl: './scenarios-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ScenariosPage {
  private readonly api = inject(ConversationApi);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly levels = CEFR_LEVELS;
  protected readonly dateFormat = new Intl.DateTimeFormat('fr-FR', { dateStyle: 'medium' });
  protected readonly state = signal<ScenariosState>({ status: 'loading' });
  protected readonly level = signal<CefrLevel | null>(null);
  protected readonly starting = signal<string | null>(null);
  protected readonly startError = signal<string | null>(null);

  protected readonly scenarios = computed(() => {
    const state = this.state();
    return state.status === 'ready' ? state.options.scenarios.filter((s) => s.level === this.level()) : [];
  });

  constructor() {
    this.load();
  }

  protected load(): void {
    this.state.set({ status: 'loading' });
    forkJoin({ options: this.api.options(), history: this.api.history() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ options, history }) => {
          this.state.set({ status: 'ready', options, history });
          if (!this.level()) {
            this.level.set(options.level);
          }
        },
        error: (e: unknown) => this.state.set({ status: 'error', message: errorMessage(ApiError.from(e).code) }),
      });
  }

  protected start(scenarioId: string): void {
    if (this.starting()) {
      return;
    }

    this.starting.set(scenarioId);
    this.startError.set(null);
    this.api
      .start(scenarioId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (conversation) => void this.router.navigate(['/parler', conversation.id]),
        error: (e: unknown) => {
          this.starting.set(null);
          this.startError.set(errorMessage(ApiError.from(e).code));
        },
      });
  }

  protected toDate(value: string): Date {
    return new Date(value);
  }
}
