// En développement, /api est relayé vers l'API locale par proxy.conf.json. En production, l'API est
// sur son propre sous-domaine : son adresse est lue dans /config.json avant le démarrage
// (core/runtime-config.ts), d'où un objet modifiable.
export const environment: { apiBaseUrl: string } = {
  apiBaseUrl: '/api',
};
