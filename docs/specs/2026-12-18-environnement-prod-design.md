# Design — Adresse de l'API fixée à la compilation

Date : 2026-12-18
Statut : Implémentée (décision du propriétaire, 2026-12-18 : « il faut le fichier `environment.prod.ts` avec le lien de l'API pour la prod »)
Dépend de : `conteneur-frontend` (remplace la lecture de `/config.json`)

## Objectif

Le site compilé pour la production connaît directement l'adresse de l'API de production, sans fichier de configuration écrit au démarrage du conteneur.

## Décisions

| # | Décision |
| --- | --- |
| E1 | `src/environments/environment.prod.ts` : `apiBaseUrl = 'https://apienglishbridge.mikroteknetwork.com/api'`. La configuration `production` d'`angular.json` remplace `environment.ts` par ce fichier (`fileReplacements`). Le build du conteneur `web` sur le VPS l'utilise donc automatiquement. |
| E2 | `environment.ts` (développement) garde `/api`, relayé vers l'API locale par `proxy.conf.json`. |
| E3 | Suppression de `/config.json` : `core/runtime-config.ts`, `deploy/web-config.sh`, la variable `API_URL` et sa règle de cache. `main.ts` démarre directement l'application. |
| E4 | Changer l'adresse de l'API de production = modifier `environment.prod.ts` puis reconstruire le conteneur `web`. |

## Tests attendus

- Build de production : le bundle contient l'adresse de production et plus `/config.json`.
- Tests frontend et lints au vert.
