import { ChangeDetectionStrategy, Component, ElementRef, computed, effect, inject, input, output, signal, untracked, viewChild } from '@angular/core';
import { FormControl } from '@angular/forms';
import { ApiError, errorMessage } from '../../../core/api/api-error';
import { StudyApi } from '../../../core/api/study-api';
import { SpeechService } from '../../../core/audio/speech-service';
import { ReviewRating, StudyCardDto, StudyItemDto } from '../../../core/api/study-models';

type Phase =
  | { kind: 'typing' }
  | { kind: 'checking' }
  | { kind: 'checked'; correct: boolean; expected: string; given: string };

/**
 * Carte « produire » : le français, l'apprenant tape l'anglais. Carte « écouter » : même déroulé, mais l'invite
 * est l'audio, joué tout seul, sans le texte ; sans audio possible sur l'appareil, elle redevient « produire »
 * (spec revision-a-la-demande, A5 et A8). Juste : Difficile, Bien (par défaut) ou Facile.
 * Faux : la bonne réponse, note À revoir, ou « J'avais bon » (Difficile) pour une faute de frappe.
 */
@Component({
  selector: 'app-produce-card',
  standalone: false,
  templateUrl: './produce-card.html',
  styleUrl: './review-card.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProduceCard {
  private readonly api = inject(StudyApi);
  private readonly speech = inject(SpeechService);
  /** Dernière carte « écouter » déjà lue automatiquement. */
  private autoplayed: string | null = null;

  readonly item = input.required<StudyItemDto>();
  readonly card = input.required<StudyCardDto>();
  readonly busy = input(false);
  readonly rate = output<ReviewRating>();

  protected readonly answer = new FormControl('', { nonNullable: true });
  protected readonly phase = signal<Phase>({ kind: 'typing' });
  protected readonly error = signal<string | null>(null);
  private readonly input = viewChild<ElementRef<HTMLInputElement>>('answerInput');

  /** Carte « écouter » jouable : une voix anglaise ou un enregistrement. */
  protected readonly listening = computed(
    () => this.card().skill === 'listen' && (this.speech.available() || !!this.item().human_audio_url),
  );

  constructor() {
    effect(() => {
      this.card();
      this.answer.setValue('');
      this.error.set(null);
      this.phase.set({ kind: 'typing' });
    });
    effect(() => {
      const card = this.card();
      if (this.listening() && this.autoplayed !== card.id) {
        this.autoplayed = card.id;
        const item = untracked(this.item);
        this.speech.play(`listen-card-${card.id}`, item.english, { humanAudioUrl: item.human_audio_url });
      }
    });
    effect(() => {
      if (this.phase().kind === 'typing') {
        this.input()?.nativeElement.focus();
      }
    });
  }

  protected submit(): void {
    const given = this.answer.value.trim();
    if (this.phase().kind !== 'typing') {
      return;
    }

    if (!given) {
      this.giveUp();
      return;
    }

    this.phase.set({ kind: 'checking' });
    this.error.set(null);
    this.api.check(this.card().id, given).subscribe({
      next: (result) => this.phase.set({ kind: 'checked', correct: result.correct, expected: result.expected, given }),
      error: (e: unknown) => {
        this.error.set(errorMessage(ApiError.from(e).code));
        this.phase.set({ kind: 'typing' });
      },
    });
  }

  /** « Je ne sais pas » : la bonne réponse, sans vérification. */
  protected giveUp(): void {
    this.phase.set({ kind: 'checked', correct: false, expected: this.item().english, given: '' });
  }
}
