# Conteneur frontend séparé — Plan d'implémentation

> Exécuter ce plan tâche par tâche, dans l'ordre. Les étapes utilisent des cases (`- [ ]`) à cocher au fur et à mesure.

**Objectif :** frontend, API et MCP dans trois conteneurs, sur trois sous-domaines, mis à jour indépendamment.

**Spec :** `docs/specs/2026-12-18-conteneur-frontend-design.md`

**Branche :** `feature/conteneur-frontend` (depuis `develop`)

---

### Tâche 1 : API sans le site, CORS avec cookies

- [x] Retirer fichiers statiques, repli sur `index.html` et règles de cache de l'API ; garder le 404 JSON `/api`.
- [x] CORS : origines de `Cors:Origins`, avec les cookies (`AllowCredentials`).
- [x] Tests : 404 JSON, plus de fichier servi, CORS (origine autorisée / refusée), en-têtes de relais.
- [x] Commit `feat(conteneur-frontend): l'API ne sert plus le site et autorise l'application`.

### Tâche 2 : frontend configurable

- [x] `main.ts` lit `/config.json` (`api_url`) avant le démarrage ; sans fichier, `/api`.
- [x] Intercepteur : `withCredentials` pour les requêtes vers l'API.
- [x] Tests, puis commit `feat(conteneur-frontend): adresse de l'API lue au démarrage`.

### Tâche 3 : conteneur `web` et compose

- [x] `deploy/Dockerfile.web`, `deploy/nginx.web.conf`, écriture de `config.json` au démarrage ; `Dockerfile.api` sans l'étape Node.
- [x] Compose (`web`, `APP_URL`, `API_URL`, `WEB_PORT`), `.env.example`, exemple Nginx à trois sous-domaines.
- [x] Vérification locale complète (trois conteneurs, Nginx, parcours de connexion dans un navigateur, mise à jour isolée de `web`).
- [x] Commit `feat(conteneur-frontend): conteneur web et trois sous-domaines`.

### Tâche 4 : documentation et PR

- [ ] `ARCHITECTURE.md`, `CLAUDE.md`, `DEPLOIEMENT.md`, `README.md`, `FRONTEND.md` si besoin ; spec « Implémentée ».
- [ ] PR vers `develop`.
