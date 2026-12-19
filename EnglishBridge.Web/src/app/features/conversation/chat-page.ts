import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, OnDestroy, computed, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { ApiError, errorMessage } from '../../core/api/api-error';
import { ConversationApi } from '../../core/api/conversation-api';
import { ConversationDto } from '../../core/api/conversation-models';
import { RecognitionService } from '../../core/audio/recognition-service';

const MAX_LENGTH = 500;

type ChatState = { status: 'loading' } | { status: 'error'; message: string } | { status: 'ready'; conversation: ConversationDto };

/**
 * Discussion avec l'IA (spec conversations-ia, CI3 à CI6) : l'apprenant écrit ou dicte sa réplique, l'IA répond
 * en anglais et corrige la réplique ; chaque réponse peut être écoutée.
 */
@Component({
  selector: 'app-chat-page',
  standalone: false,
  templateUrl: './chat-page.html',
  styleUrl: './chat-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ChatPage implements OnDestroy {
  private readonly api = inject(ConversationApi);
  private readonly destroyRef = inject(DestroyRef);
  private readonly recognition = inject(RecognitionService);
  private readonly end = viewChild<ElementRef<HTMLElement>>('end');

  protected readonly maxLength = MAX_LENGTH;
  protected readonly micAvailable = this.recognition.available;
  protected readonly listening = this.recognition.listening;
  protected readonly state = signal<ChatState>({ status: 'loading' });
  protected readonly text = signal('');
  /** Réplique envoyée, affichée en attendant la réponse de l'IA. */
  protected readonly pending = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);
  protected readonly sendError = signal<string | null>(null);
  protected readonly ending = signal(false);

  protected readonly correctionCount = computed(() => {
    const state = this.state();
    return state.status === 'ready' ? state.conversation.messages.reduce((sum, m) => sum + m.corrections.length, 0) : 0;
  });

  protected readonly canSend = computed(() => {
    const state = this.state();
    const length = this.text().trim().length;
    return state.status === 'ready' && !state.conversation.ended && this.pending() === null && length > 0 && length <= MAX_LENGTH;
  });

  private readonly id: string;

  constructor() {
    this.id = inject(ActivatedRoute).snapshot.paramMap.get('id') ?? '';
    this.load();
  }

  ngOnDestroy(): void {
    this.recognition.cancel();
  }

  protected load(): void {
    this.state.set({ status: 'loading' });
    this.api
      .get(this.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (conversation) => this.show(conversation),
        error: (e: unknown) => this.state.set({ status: 'error', message: errorMessage(ApiError.from(e).code) }),
      });
  }

  protected send(): void {
    if (!this.canSend()) {
      return;
    }

    const text = this.text().trim();
    this.recognition.cancel();
    this.pending.set(text);
    this.text.set('');
    this.sendError.set(null);
    this.notice.set(null);
    this.scrollToEnd();
    this.api
      .send(this.id, text)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (conversation) => {
          this.pending.set(null);
          this.show(conversation);
        },
        error: (e: unknown) => {
          this.pending.set(null);
          this.text.set(text);
          this.sendError.set(errorMessage(ApiError.from(e).code));
        },
      });
  }

  /** Entrée envoie ; Maj+Entrée va à la ligne. */
  protected onKeydown(event: KeyboardEvent): void {
    if (event.key === 'Enter' && !event.shiftKey) {
      event.preventDefault();
      this.send();
    }
  }

  /** Premier appui : écoute ; second appui pendant l'écoute : fin de la phrase. Le texte entendu reste modifiable. */
  protected async toggleMic(): Promise<void> {
    if (this.listening()) {
      this.recognition.stop();
      return;
    }

    this.notice.set(null);
    const outcome = await this.recognition.listen();
    switch (outcome.kind) {
      case 'heard': {
        const heard = outcome.transcripts[0] ?? '';
        const current = this.text().trim();
        this.text.set((current ? `${current} ${heard}` : heard).slice(0, MAX_LENGTH));
        break;
      }
      case 'silence':
        this.notice.set('Je n’ai rien entendu. Réessaie en parlant près du micro.');
        break;
      case 'denied':
        this.notice.set('Le micro est bloqué : autorise-le dans ton navigateur, ou écris ta réplique.');
        break;
      case 'failed':
        this.notice.set('La reconnaissance vocale a échoué. Écris ta réplique.');
        break;
    }
  }

  protected finish(): void {
    if (this.ending()) {
      return;
    }

    this.ending.set(true);
    this.api
      .end(this.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (conversation) => {
          this.ending.set(false);
          this.show(conversation);
        },
        error: (e: unknown) => {
          this.ending.set(false);
          this.sendError.set(errorMessage(ApiError.from(e).code));
        },
      });
  }

  private show(conversation: ConversationDto): void {
    this.state.set({ status: 'ready', conversation });
    this.scrollToEnd();
  }

  private scrollToEnd(): void {
    setTimeout(() => this.end()?.nativeElement.scrollIntoView?.({ block: 'end', behavior: 'smooth' }));
  }
}
