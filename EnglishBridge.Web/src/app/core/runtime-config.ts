import { environment } from '../../environments/environment';

/** Contenu de `/config.json`, écrit par le conteneur `web` au démarrage. */
interface RuntimeConfig {
  api_url?: unknown;
}

/**
 * Lit l'adresse de l'API dans `/config.json` avant le démarrage de l'application (en production, l'API
 * est sur son propre sous-domaine). Sans fichier valide (développement, `ng serve`), garde `/api`.
 */
export async function loadRuntimeConfig(fetchFn: typeof fetch = fetch): Promise<void> {
  try {
    const response = await fetchFn('/config.json', { cache: 'no-store' });
    if (!response.ok) {
      return;
    }

    const config = (await response.json()) as RuntimeConfig;
    if (typeof config.api_url === 'string' && config.api_url.trim() !== '') {
      environment.apiBaseUrl = `${config.api_url.trim().replace(/\/+$/, '')}/api`;
    }
  } catch {
    // Pas de configuration : l'API est servie à la même adresse (/api).
  }
}
