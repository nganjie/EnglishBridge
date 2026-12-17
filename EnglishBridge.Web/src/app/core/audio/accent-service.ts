import { Injectable, signal } from '@angular/core';

export type Accent = 'en-GB' | 'en-US';

const STORAGE_KEY = 'eb.accent';
const DEFAULT_ACCENT: Accent = 'en-GB';

/**
 * Accent de lecture choisi par l'apprenant (britannique par défaut), mémorisé dans le navigateur.
 * Il rejoindra les paramètres du compte quand ceux-ci existeront.
 */
@Injectable({ providedIn: 'root' })
export class AccentService {
  readonly accent = signal<Accent>(readStored());

  set(accent: Accent): void {
    this.accent.set(accent);
    try {
      localStorage.setItem(STORAGE_KEY, accent);
    } catch {
      // Stockage indisponible (navigation privée stricte) : le choix vaut pour la session.
    }
  }
}

function readStored(): Accent {
  try {
    const stored = localStorage.getItem(STORAGE_KEY);
    return stored === 'en-US' || stored === 'en-GB' ? stored : DEFAULT_ACCENT;
  } catch {
    return DEFAULT_ACCENT;
  }
}
