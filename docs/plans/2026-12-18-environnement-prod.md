# Plan — Adresse de l'API fixée à la compilation

Spec : [`2026-12-18-environnement-prod-design.md`](../specs/2026-12-18-environnement-prod-design.md)
Branche : `feature/environnement-prod`

### Tâche 1 : frontend et déploiement

- [x] `environment.prod.ts` + `fileReplacements` (configuration `production`).
- [x] Suppression de `runtime-config.ts` (et son test), `main.ts` simplifié.
- [x] `Dockerfile.web`, `nginx.web.conf`, compose et `.env.example` sans `config.json` ni `API_URL`.

### Tâche 2 : vérification, documentation, PR

- [x] Tests, build de production (adresse présente dans le bundle), image `web`.
- [x] `ARCHITECTURE.md`, `FRONTEND.md`, `DEPLOIEMENT.md`, spec `conteneur-frontend` (renvoi).
- [x] PR vers `develop`.
