import { Injectable, signal } from '@angular/core';

export type Accent = 'en-GB' | 'en-US';

const STORAGE_KEY = 'eb.accent';
const FALLBACK_ACCENT: Accent = 'en-GB';

/**
 * Accent de lecture choisi par l'apprenant, mémorisé dans le navigateur. Tant qu'il n'en a pas choisi,
 * c'est l'accent par défaut de la plateforme (Administration > Réglages, spec reglages-plateforme), sinon britannique.
 */
@Injectable({ providedIn: 'root' })
export class AccentService {
  private readonly stored = readStored();
  readonly accent = signal<Accent>(this.stored ?? FALLBACK_ACCENT);

  set(accent: Accent): void {
    this.accent.set(accent);
    try {
      localStorage.setItem(STORAGE_KEY, accent);
    } catch {
      // Stockage indisponible (navigation privée stricte) : le choix vaut pour la session.
    }
  }

  /** Accent par défaut de la plateforme : sans effet si l'apprenant a déjà choisi. */
  applyDefault(accent: string | null | undefined): void {
    if (!this.stored && isAccent(accent)) {
      this.accent.set(accent);
    }
  }
}

function isAccent(value: unknown): value is Accent {
  return value === 'en-US' || value === 'en-GB';
}

function readStored(): Accent | null {
  try {
    const stored = localStorage.getItem(STORAGE_KEY);
    return isAccent(stored) ? stored : null;
  } catch {
    return null;
  }
}
