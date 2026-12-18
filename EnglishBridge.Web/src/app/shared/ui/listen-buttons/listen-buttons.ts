import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { SpeechService } from '../../../core/audio/speech-service';

let nextId = 0;

/** Écouter un texte anglais, à vitesse normale ou ralentie ; relancer arrête la lecture. */
@Component({
  selector: 'app-listen-buttons',
  standalone: false,
  templateUrl: './listen-buttons.html',
  styleUrl: './listen-buttons.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ListenButtons {
  private readonly speech = inject(SpeechService);
  private readonly key = `listen-${nextId++}`;

  readonly text = input.required<string>();
  /** Enregistrement d'un locuteur natif, joué à vitesse normale. */
  readonly humanAudioUrl = input<string | null>(null);
  /** Ne pas lire le texte dans les libellés (carte « écouter » : le texte est la réponse attendue). */
  readonly hideText = input(false);

  private readonly hasText = computed(() => this.text().trim().length > 0);
  protected readonly unavailable = computed(() => !this.speech.available());
  protected readonly canPlayNormal = computed(() => this.hasText() && (this.speech.available() || !!this.humanAudioUrl()));
  protected readonly canPlaySlow = computed(() => this.hasText() && this.speech.available());
  protected readonly playingNormal = computed(() => this.speech.playing() === `${this.key}-normal`);
  protected readonly playingSlow = computed(() => this.speech.playing() === `${this.key}-slow`);

  protected label(prefix: string): string {
    return this.hideText() ? prefix : `${prefix} : ${this.text()}`;
  }

  protected play(slow: boolean): void {
    this.speech.play(`${this.key}-${slow ? 'slow' : 'normal'}`, this.text(), {
      slow,
      humanAudioUrl: this.humanAudioUrl(),
    });
  }
}
