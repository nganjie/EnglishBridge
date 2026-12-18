# Design — Mise en ligne sur le VPS

Date : 2026-12-18
Statut : Implémentée (validée le 2026-12-18, L1 à L12 ; L11 modifiée : sauvegarde hebdomadaire)
Dépend de : `fondations` (conventions Docker et PostgreSQL), `comptes` (l'API peut être exposée), `serveur-mcp`
Branche : `feature/mise-en-ligne`
Plan : [`docs/plans/2026-12-18-mise-en-ligne.md`](../plans/2026-12-18-mise-en-ligne.md)

## Objectif

Rendre la plateforme accessible en ligne, en HTTPS, sur le VPS du propriétaire, **en s'insérant dans ce qui y existe déjà** :

- Nginx installé directement sur le VPS, qui sert déjà d'autres sites ;
- Docker, avec un conteneur PostgreSQL indépendant sur le réseau externe `repetitionlink-prod-network` ;
- un domaine géré chez Cloudflare, où le propriétaire crée les sous-domaines.

Le **déploiement est manuel** : le propriétaire le lance lui-même sur le VPS. Le dépôt fournit tout ce qu'il faut (images, compose, modèle de configuration, exemple de bloc Nginx, scripts) et une procédure pas à pas. Aucun accès au VPS n'est donné à l'IA.

## Problème / état actuel

- Aucun fichier de déploiement : pas de `Dockerfile`, pas de `deploy/docker-compose.yml` (prévu par `ARCHITECTURE.md`).
- L'API ne sert pas encore le frontend compilé (`UseStaticFiles` et `MapFallbackToFile` sont prévus mais absents).
- Derrière Nginx et Cloudflare, l'API voit l'adresse du proxy, pas celle du visiteur : la limitation des tentatives de connexion (C6) bloquerait tout le monde à la fois.
- Le serveur MCP écoute sur `localhost:5280` et appelle l'API sur `localhost:5224` : en conteneurs, il faut des adresses configurables.

## Décisions (validées)

| # | Question | Proposition |
| --- | --- | --- |
| L1 | Sous-domaines | Deux sous-domaines créés par le propriétaire chez Cloudflare : un pour l'application (exemple : `englishbridge.<domaine>`) et un pour le serveur MCP (exemple : `mcp.englishbridge.<domaine>`). Les noms réels sont choisis par le propriétaire et n'apparaissent que dans sa configuration Nginx, jamais dans le dépôt. |
| L2 | Branche déployée | Une seule instance en ligne, construite depuis **`develop`** : chaque fonctionnalité fusionnée y devient visible au prochain déploiement manuel. Une instance de production séparée, construite depuis `main`, viendra plus tard avec la même procédure. |
| L3 | Conteneurs | `deploy/docker-compose.yml` avec **deux services** : `api` (API .NET qui sert aussi le frontend Angular compilé) et `mcp`. Images construites **sur le VPS** depuis le dépôt (`docker compose up -d --build`), sans registre d'images. Pas de PostgreSQL ni de Nginx dans le compose. |
| L4 | Images | Construction en plusieurs étapes : Node construit le frontend, le SDK .NET publie l'API, l'image finale part de `aspnet:10.0` sans outils de compilation, s'exécute sous un utilisateur non administrateur et contient un contrôle de santé sur `/api/health`. Même principe pour le serveur MCP. |
| L5 | Accès depuis Nginx | Les conteneurs publient leur port **seulement sur `127.0.0.1`** (ports réglables dans `.env`, par défaut 5224 pour l'API et 5280 pour le MCP). Nginx relaie chaque sous-domaine vers son port. Rien n'est joignable directement depuis Internet. |
| L6 | Base de données | Les conteneurs rejoignent le réseau externe `repetitionlink-prod-network` pour atteindre le conteneur PostgreSQL par son nom. Base `englishbridge` et utilisateur dédié, sans droit sur les autres bases : script SQL fourni, lancé une fois par le propriétaire. Les migrations s'appliquent au démarrage de l'API, comme en local. |
| L7 | HTTPS | Cloudflare en mode proxy (nuage orange) et **chiffrement « Full (strict) »** : Nginx présente un certificat d'origine Cloudflare (ou Let's Encrypt, au choix du propriétaire). L'exemple de bloc Nginx couvre HTTPS, la redirection HTTP → HTTPS et les en-têtes de relais. |
| L8 | Adresse réelle du visiteur | Nginx rétablit l'adresse du visiteur depuis `CF-Connecting-IP` (module `real_ip`, plages Cloudflare) et la transmet en `X-Forwarded-For`. L'API lit les en-têtes de relais (`ForwardedHeaders`) **seulement s'ils viennent du proxy local** (réseaux de confiance réglables). La limitation des tentatives porte alors sur chaque visiteur. |
| L9 | Secrets et configuration | Un fichier `deploy/.env` sur le VPS, jamais versionné (droits `600`), créé à partir de `deploy/.env.example` (noms des variables, aucune valeur) : chaîne de connexion, `Jwt:SigningKey`, `Accounts:AdminEmails`, `Ai:Token` (partagé API ↔ MCP), `Mcp:AccessToken`, ports. La procédure indique comment générer chaque clé (`openssl rand`). |
| L10 | Serveur MCP en ligne | Accessible aux IA dès cette mise en ligne, sur son sous-domaine, en HTTPS, avec le jeton d'accès Bearer déjà en place (M3). Il appelle l'API par le réseau interne du compose (`http://api:8080/`), pas par Internet. **OAuth 2.1** (exigé par les connecteurs web de claude.ai et de ChatGPT) reste hors périmètre : une fonctionnalité dédiée. Claude Code, Claude Desktop, Cursor et MCP Inspector fonctionnent avec le jeton Bearer. |
| L11 | Sauvegardes | Un script `deploy/backup.sh` fait un `pg_dump` compressé de la base `englishbridge` (par le conteneur PostgreSQL existant), garde les 8 dernières (environ deux mois), et s'installe en tâche `cron` **hebdomadaire**. Restauration décrite dans la procédure. Installer la tâche reste au choix du propriétaire. |
| L12 | Procédure | `docs/DEPLOIEMENT.md` : première installation pas à pas (DNS, base, `.env`, Nginx, premier lancement, compte admin), **mise à jour** (`git pull` puis `docker compose up -d --build`), retour à la version précédente, lecture des journaux, sauvegarde et restauration. Toutes les commandes sont copiables. |

## Périmètre

### A. API

- Sert le frontend compilé : fichiers statiques depuis `wwwroot`, et `index.html` pour toute route qui n'est ni `/api` ni un fichier (navigation Angular). Une route `/api/...` inconnue reste un 404 JSON.
- En-têtes de relais (L8) avec réseaux de confiance configurables (`ReverseProxy:KnownNetworks`).
- Cache : `index.html` et le service worker jamais mis en cache ; fichiers compilés (noms avec empreinte) mis en cache longtemps.
- Aucun changement de règle métier.

### B. Serveur MCP

- Adresse d'écoute et adresse de l'API lues en configuration (déjà le cas pour l'API : `Api:BaseUrl`) ; valeurs du conteneur fixées par le compose.

### C. Fichiers de déploiement (`deploy/`)

| Fichier | Rôle |
| --- | --- |
| `Dockerfile.api` | Frontend + API, image finale minimale |
| `Dockerfile.mcp` | Serveur MCP |
| `docker-compose.yml` | Services `api` et `mcp`, réseau externe PostgreSQL, ports sur `127.0.0.1`, redémarrage automatique, contrôles de santé |
| `.env.example` | Noms des variables, sans valeurs |
| `nginx.conf.example` | Deux blocs `server` (application et MCP), adresse réelle Cloudflare, en-têtes de relais, taille de requête pour l'import JSON |
| `create-database.sql` | Base et utilisateur dédiés |
| `backup.sh` | Sauvegarde hebdomadaire, 8 conservées |

`.dockerignore` à la racine : pas de `bin/`, `obj/`, `node_modules/`, `.env`.

### D. Documentation

- `docs/DEPLOIEMENT.md` (L12).
- `ARCHITECTURE.md` : la phrase « Pas de Nginx » devient « le projet n'ajoute pas de Nginx : il réutilise celui du VPS comme frontal HTTPS » ; la ligne VPS du tableau des environnements est complétée.

## Cas limites et erreurs

| Cas | Comportement |
| --- | --- |
| `.env` incomplet (clé de signature absente, jeton MCP absent) | Le conteneur concerné refuse de démarrer avec un message explicite (contrôles existants) |
| Base injoignable au démarrage | L'API s'arrête, Docker la relance ; les journaux le disent |
| Migration en échec | L'API ne démarre pas ; la version précédente se relance par la procédure de retour |
| Rafraîchissement d'une page Angular (`/progression`) | `index.html` servi, l'application gère la route |
| Route `/api/inconnue` | 404 JSON, jamais `index.html` |
| En-tête `X-Forwarded-For` envoyé par un visiteur directement | Ignoré : seuls les proxys de confiance sont crus |
| Nouvelle version déployée pendant qu'un onglet est ouvert | Le service worker propose la nouvelle version (comportement PWA existant) |

## Tests attendus

- API : un fichier statique est servi ; une route Angular renvoie `index.html` ; une route `/api` inconnue renvoie un 404 JSON ; l'adresse du visiteur est lue depuis `X-Forwarded-For` venant d'un proxy de confiance et ignorée sinon.
- Images : construites localement, les deux conteneurs démarrent avec un `.env` de test et une base PostgreSQL de test, `/api/health` répond, le MCP refuse un appel sans jeton.
- Procédure : déroulée de bout en bout sur une machine locale (hors Nginx et Cloudflare, simulés par un appel direct aux ports).

## Non-objectifs

- Déploiement automatique (GitHub Actions, scrutation du dépôt) : le propriétaire déploie à la main.
- Accès de l'IA (Claude) au VPS.
- OAuth 2.1 pour les connecteurs web de claude.ai et de ChatGPT (L10).
- Envoi d'e-mails (confirmation, mot de passe oublié) : spec `comptes`, C3.
- Instance de production séparée sur `main` (L2).
- Supervision, alertes, journaux centralisés.

## Risques et limites connues

- **Construction sur le VPS** : elle consomme du processeur et de la mémoire pendant quelques minutes, à côté des autres sites. Si cela gêne, on passera à des images construites ailleurs (registre) sans changer le compose.
- **Réseau partagé** avec l'autre projet : les conteneurs d'EnglishBridge voient les autres conteneurs de ce réseau. L'utilisateur PostgreSQL dédié limite l'accès à sa seule base.
- **Coupure pendant la mise à jour** : quelques secondes pendant le redémarrage du conteneur `api`.
