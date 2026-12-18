// Développement : /api est relayé vers l'API locale par proxy.conf.json.
// La compilation de production utilise environment.prod.ts (angular.json, fileReplacements).
export const environment = {
  apiBaseUrl: '/api',
};
