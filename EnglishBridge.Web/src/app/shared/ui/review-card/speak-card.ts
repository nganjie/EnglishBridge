import { ChangeDetectionStrategy, Component, OnDestroy, computed, effect, inject, input, output, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ApiError, errorMessage } from '../../../core/api/api-error';
import { StudyApi } from '../../../core/api/study-api';
import { ReviewRating, StudyCardDto, StudyItemDto } from '../../../core/api/study-models';
import { RecognitionService } from '../../../core/audio/recognition-service';

type Phase =
  | { kind: 'ready' }
  | { kind: 'listening' }
  | { kind: 'checking' }
  | { kind: 'heard'; understood: boolean; transcript: string }
  /** Auto-évaluation : pas de reconnaissance vocale, ou micro refusé (spec prononciation, PR5). */
  | { kind: 'self' };

/** Essais avant de devoir noter « À revoir » (PR3). */
const MAX_TRIES = 3;

/**
 * Carte « dire » : l'anglais écrit et écouté, l'apprenant le répète au micro ; l'API dit si la reconnaissance
 * vocale l'a compris (spec prononciation, PR1 à PR5). « Écouter lentement » sert au shadowing (PR4).
 */
@Component({
  selector: 'app-speak-card',
  standalone: false,
  templateUrl: './speak-card.html',
  styleUrl: './review-card.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SpeakCard implements OnDestroy {
  private readonly api = inject(StudyApi);
  private readonly recognition = inject(RecognitionService);

  readonly item = input.required<StudyItemDto>();
  readonly card = input.required<StudyCardDto>();
  readonly busy = input(false);
  readonly rate = output<ReviewRating>();

  protected readonly phase = signal<Phase>({ kind: 'ready' });
  protected readonly tries = signal(0);
  protected readonly notice = signal<string | null>(null);
  protected readonly canRetry = computed(() => this.tries() < MAX_TRIES);

  constructor() {
    effect(() => {
      this.card();
      this.recognition.cancel();
      this.tries.set(0);
      this.notice.set(null);
      this.phase.set(this.recognition.available ? { kind: 'ready' } : { kind: 'self' });
    });
  }

  ngOnDestroy(): void {
    this.recognition.cancel();
  }

  /** Premier appui : écoute ; second appui pendant l'écoute : fin de la phrase. */
  protected async toggle(): Promise<void> {
    if (this.phase().kind === 'listening') {
      this.recognition.stop();
      return;
    }

    this.notice.set(null);
    this.phase.set({ kind: 'listening' });
    const outcome = await this.recognition.listen();
    switch (outcome.kind) {
      case 'heard':
        await this.check(outcome.transcripts);
        break;
      case 'silence':
        this.notice.set('Aucune parole entendue. Appuie sur le micro, puis parle.');
        this.phase.set({ kind: 'ready' });
        break;
      case 'denied':
        this.notice.set('Le micro n’est pas autorisé : répète à voix haute, puis note-toi.');
        this.phase.set({ kind: 'self' });
        break;
      default:
        this.notice.set('La reconnaissance vocale ne répond pas : répète à voix haute, puis note-toi.');
        this.phase.set({ kind: 'self' });
    }
  }

  protected retry(): void {
    this.notice.set(null);
    this.phase.set({ kind: 'ready' });
  }

  private async check(transcripts: string[]): Promise<void> {
    this.phase.set({ kind: 'checking' });
    this.tries.update((t) => t + 1);
    try {
      const [first, ...others] = transcripts;
      const result = await firstValueFrom(this.api.check(this.card().id, first, others));
      this.phase.set({ kind: 'heard', understood: result.correct, transcript: first });
    } catch (error: unknown) {
      this.notice.set(errorMessage(ApiError.from(error).code));
      this.phase.set({ kind: 'ready' });
    }
  }
}
