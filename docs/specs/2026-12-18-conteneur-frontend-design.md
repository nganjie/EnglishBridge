# Design — Conteneur frontend séparé

Date : 2026-12-18
Statut : Brouillon (décisions F1 à F9 à valider)
Dépend de : `mise-en-ligne`
Branche : `feature/conteneur-frontend`
Plan : à écrire après validation

## Objectif

Mettre à jour le frontend et l'API **indépendamment** l'un de l'autre sur le VPS : reconstruire et redémarrer l'un sans toucher l'autre. Demandé par le propriétaire le 2026-12-18 (« le conteneur frontend doit être séparé du backend, c'est la meilleure méthode pour les mises à jour indépendantes »).

## Problème / état actuel

- `mise-en-ligne` compile le frontend **dans l'image de l'API** : l'API sert `wwwroot`, avec repli sur `index.html` et règles de cache.
- Changer un écran oblige donc à reconstruire et redémarrer l'API (coupure des sessions MCP en cours, migrations relancées), et inversement.
- `ARCHITECTURE.md` et `CLAUDE.md` posent la règle « l'API sert le frontend compilé » : elle change avec cette spec.

## Décisions (à valider)

| # | Décision |
| --- | --- |
| F1 | **Nouveau service `web`** dans `deploy/docker-compose.yml`, image `deploy/Dockerfile.web` : une étape Node compile Angular, l'image finale ne contient que les fichiers compilés et un petit serveur de fichiers statiques. Port publié sur `127.0.0.1:${WEB_PORT:-5200}` seulement. |
| F2 | **Serveur de fichiers : Caddy** (image officielle `caddy`, configuration de quelques lignes, utilisateur non administrateur). Écarté : Nginx dans le conteneur (le projet n'ajoute pas de Nginx), un serveur Node (plus lourd, une dépendance de plus à maintenir), un cinquième projet .NET (contraire à la structure en quatre projets). |
| F3 | **Même adresse pour le site et l'API** : le Nginx de l'hôte envoie `/api/` au conteneur `api` et tout le reste au conteneur `web`, sur le même sous-domaine. Pas de CORS, cookie de connexion inchangé (`Secure`, `SameSite=Strict`, chemin `/api/account`), aucun changement dans le code Angular (`apiBaseUrl = '/api'`). |
| F4 | **L'API ne sert plus le frontend** : retrait de `wwwroot`, des fichiers statiques et du repli sur `index.html` (code, image et tests correspondants). Elle garde le **404 JSON** pour une route `/api` inconnue, et la lecture de l'adresse réelle. |
| F5 | **Cache, servi par Caddy** avec les mêmes règles qu'aujourd'hui : `index.html` toujours revalidé ; scripts, styles et `media/` (noms à empreinte) un an ; le reste un jour. Repli sur `index.html` pour les routes de l'application (`/progression`, `/themes/…`). |
| F6 | **Mises à jour indépendantes** : `docker compose up -d --build web` (ou `api`, ou `mcp`) ne reconstruit et ne redémarre que ce service. La procédure indique l'ordre quand une modification touche les deux côtés : **API d'abord**, puis frontend (l'API reste compatible avec le frontend précédent le temps de la mise à jour). |
| F7 | **Contrôle de santé** du conteneur `web` (la page d'accueil répond 200). `web` ne dépend pas de `api` au démarrage : un frontend peut tourner pendant que l'API redémarre (les appels échouent alors proprement, comme une coupure réseau). |
| F8 | **Développement local inchangé** : `ng serve` avec son proxy `/api` ; pas de Caddy en local. |
| F9 | **Documentation** : `ARCHITECTURE.md` (le frontend est servi par son propre conteneur ; le projet n'ajoute toujours pas de Nginx), `CLAUDE.md`, `DEPLOIEMENT.md` (installation, mises à jour séparées, retour arrière par service, journaux), `nginx.conf.example` (deux `location`), `.env.example` (`WEB_PORT`). |

## Périmètre

**Backend (API)**

- `Extensions/FrontendHosting.cs` réduit au 404 JSON pour `/api` (renommé si son nom ne correspond plus) ; appels retirés du pipeline.
- Tests : ceux des fichiers statiques, du cache et du repli sont retirés de l'API (le comportement passe à Caddy) ; ceux du 404 JSON et des en-têtes de relais restent.

**Déploiement**

| Fichier | Changement |
| --- | --- |
| `deploy/Dockerfile.web` | Nouveau : Node 22 → Caddy |
| `deploy/Caddyfile` | Nouveau : écoute 8080, `try_files` vers `index.html`, en-têtes de cache |
| `deploy/Dockerfile.api` | Sans l'étape Node ni `wwwroot` (image plus légère, construction plus rapide) |
| `deploy/docker-compose.yml` | Service `web` ; `api` et `mcp` inchangés |
| `deploy/nginx.conf.example` | Bloc de l'application : `location /api/` → api, `location /` → web |
| `deploy/.env.example` | `WEB_PORT=5200` |

## Cas limites et erreurs

- **Mise à jour du frontend pendant qu'un apprenant est connecté** : l'ancien `index.html` charge des fichiers qui n'existent plus dans le nouveau conteneur. Comme aujourd'hui, `index.html` n'est jamais mis en cache : un rechargement suffit. Un écran chargé à la demande après la mise à jour peut échouer une fois ; on l'accepte en V1 (pas de PWA ni de service worker pour l'instant).
- **API arrêtée, frontend en marche** : le site s'affiche, les appels renvoient 502 depuis Nginx ; l'interface affiche son message d'erreur habituel.
- **`/api` sans barre finale** : Nginx l'envoie aussi à l'API (404 JSON), pas au frontend.
- **Port 5200 déjà pris** sur l'hôte : `WEB_PORT` se change dans `.env`.

## Tests attendus

- API : route `/api` inconnue → 404 JSON ; en-têtes de relais (inchangés) ; plus de fichier servi à `/`.
- Images construites localement ; les trois conteneurs `healthy` ; Nginx devant eux : `/` et `/progression` servent `index.html` sans cache, un script à empreinte a le cache d'un an, `/api/health` répond depuis l'API, le cookie de connexion fonctionne.
- Mise à jour isolée : reconstruire `web` ne redémarre pas `api` (identifiant et heure de démarrage du conteneur inchangés).

## Non-objectifs

- Service worker / PWA hors ligne (fonctionnalité dédiée, qui gérera alors les versions des fichiers).
- Déploiement automatique (le déploiement reste manuel).
- Versionner l'API (`/api/v1`) : les deux côtés sont publiés depuis le même dépôt et la même branche.

## Risques et limites connues

- **Un conteneur de plus** (quelques dizaines de Mo de mémoire).
- **Compatibilité** : rien n'empêche techniquement de déployer un frontend qui appelle une route que l'API déployée n'a pas encore ; l'ordre « API d'abord » de la procédure couvre ce cas.
