# Design — Conteneur frontend séparé

Date : 2026-12-18
Statut : Implémentée (décision du propriétaire, 2026-12-18 : trois sous-domaines, application, API et MCP ; la partie cookie de F4 est remplacée par la spec `session-jwt`, F3 par la spec `environnement-prod`, `APP_URL` par la spec `cors-production`)
Dépend de : `mise-en-ligne`
Branche : `feature/conteneur-frontend`
Plan : [`docs/plans/2026-12-18-conteneur-frontend.md`](../plans/2026-12-18-conteneur-frontend.md)

## Objectif

Mettre à jour le frontend et l'API **indépendamment**, avec une mise en place simple : un conteneur et un sous-domaine chacun.

## Décisions

| # | Décision |
| --- | --- |
| F1 | **Trois conteneurs, trois sous-domaines** : `web` (application), `api`, `mcp`. Le Nginx du VPS a un bloc simple par sous-domaine, chacun vers un port local (`WEB_PORT` 5200, `API_PORT` 5224, `MCP_PORT` 5280). |
| F2 | **Conteneur `web`** : image `nginx:alpine` avec le site Angular compilé (`deploy/Dockerfile.web`, `deploy/nginx.web.conf`) : repli sur `index.html` pour les routes de l'application, `index.html` jamais en cache, fichiers à empreinte gardés un an. |
| F3 | **Adresse de l'API réglable sans recompiler** : au démarrage, le conteneur `web` écrit `/config.json` à partir de la variable `API_URL` ; l'application le lit avant de démarrer (sans ce fichier, en développement, elle garde `/api`). |
| F4 | **L'API ne sert plus le site** et autorise l'origine de l'application (CORS, avec les cookies) : variable `APP_URL`. Le cookie de renouvellement reste `Secure`, `HttpOnly`, `SameSite=Strict` : application et API sont sur le même domaine, le cookie est donc bien envoyé. Les requêtes du frontend vers l'API partent avec les cookies (`withCredentials`). |
| F5 | **Mises à jour** : `docker compose -f deploy/docker-compose.yml up -d --build web` (frontend seul), `… api` (API seule). Si une modification touche les deux : l'API d'abord. |

## Ce qui ne change pas

Développement local (`ng serve` avec son proxy `/api`), serveur MCP, base, sauvegardes, lecture de l'adresse réelle du visiteur, 404 JSON pour une route `/api` inconnue.

## Tests attendus

- API : 404 JSON ; adresse réelle ; CORS autorise l'origine configurée avec les cookies et refuse les autres ; plus de fichier servi.
- Frontend : configuration lue avant le démarrage ; cookies envoyés aux requêtes vers l'API.
- Local : trois conteneurs `healthy` derrière un Nginx à trois sous-domaines ; inscription, connexion et renouvellement de session depuis l'application ; reconstruire `web` ne redémarre pas `api`.
