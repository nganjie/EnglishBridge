// En développement, /api est relayé vers l'API locale par proxy.conf.json ;
// en production, l'API sert elle-même le frontend : la même URL relative fonctionne.
export const environment = {
  apiBaseUrl: '/api',
};
