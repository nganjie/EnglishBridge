import { DOCUMENT } from '@angular/common';
import { computed, effect, inject, Injectable, InjectionToken, signal } from '@angular/core';

export type ThemePreference = 'light' | 'dark' | 'system';
export type Theme = 'light' | 'dark';

/** Requête média minimale dont le service a besoin (remplacée dans les tests). */
export interface SchemeQuery {
  readonly matches: boolean;
  addEventListener(type: 'change', listener: (e: { matches: boolean }) => void): void;
}

/** Préférence de thème du système (`prefers-color-scheme: dark`). */
export const DARK_SCHEME_QUERY = new InjectionToken<SchemeQuery | null>('DARK_SCHEME_QUERY', {
  providedIn: 'root',
  factory: () => inject(DOCUMENT).defaultView?.matchMedia?.('(prefers-color-scheme: dark)') ?? null,
});

const STORAGE_KEY = 'eb.theme';

/**
 * Thème clair, sombre ou automatique (celui du système), mémorisé dans le navigateur.
 * Pose `data-theme` sur `<html>` : les variables CSS du système de design suivent.
 */
@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly html = inject(DOCUMENT).documentElement;
  private readonly query = inject(DARK_SCHEME_QUERY);
  private readonly systemDark = signal(this.query?.matches ?? false);

  readonly preference = signal<ThemePreference>(readStored());
  readonly resolved = computed<Theme>(() => {
    const preference = this.preference();
    if (preference === 'system') return this.systemDark() ? 'dark' : 'light';
    return preference;
  });

  constructor() {
    this.query?.addEventListener('change', (e) => this.systemDark.set(e.matches));
    effect(() => this.html.setAttribute('data-theme', this.resolved()));
  }

  set(preference: ThemePreference): void {
    this.preference.set(preference);
    try {
      localStorage.setItem(STORAGE_KEY, preference);
    } catch {
      // Stockage indisponible : le choix vaut pour la session.
    }
  }
}

function readStored(): ThemePreference {
  try {
    const stored = localStorage.getItem(STORAGE_KEY);
    return stored === 'light' || stored === 'dark' || stored === 'system' ? stored : 'system';
  } catch {
    return 'system';
  }
}
