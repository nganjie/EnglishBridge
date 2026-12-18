# Plan — Origine du site de production dans l'API (CORS)

Spec : [`2026-12-18-cors-production-design.md`](../specs/2026-12-18-cors-production-design.md)
Branche : `feature/cors-production`

### Tâche 1 : API

- [x] Tests (origine avec `/` final, configuration `Production`).
- [x] `appsettings.Production.json`, normalisation des origines, journal au démarrage.

### Tâche 2 : déploiement, documentation, PR

- [x] Compose et `.env.example` sans `APP_URL` ; `DEPLOIEMENT.md`, `ARCHITECTURE.md`, spec `conteneur-frontend` (renvoi).
- [x] Tests complets, image `api` lancée en `Production` : préflight accepté pour le site, refusé pour une autre origine.
- [x] PR vers `develop`.
