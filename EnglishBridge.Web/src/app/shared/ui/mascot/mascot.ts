import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

export type MascotMood = 'happy' | 'cheer' | 'think' | 'sad';

/**
 * Mascotte d'EnglishBridge : une bulle de dialogue qui accompagne l'apprenant.
 * Décorative (aria-hidden) ; une seule par écran.
 */
@Component({
  selector: 'app-mascot',
  standalone: false,
  templateUrl: './mascot.html',
  styleUrl: './mascot.scss',
  host: { 'aria-hidden': 'true', '[style.--size]': 'size() + "px"' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Mascot {
  readonly size = input(120);
  readonly mood = input<MascotMood>('happy');

  /** Décalage des pupilles selon l'humeur (regard vers le haut quand elle réfléchit). */
  protected readonly look = computed(() => {
    switch (this.mood()) {
      case 'think':
        return { x: 1, y: -3 };
      case 'sad':
        return { x: 0, y: 4 };
      default:
        return { x: 3, y: 2 };
    }
  });
}
