# Mise en ligne sur le VPS — Plan d'implémentation

> Exécuter ce plan tâche par tâche, dans l'ordre. Les étapes utilisent des cases (`- [ ]`) à cocher au fur et à mesure.

**Objectif :** le dépôt contient tout pour déployer la plateforme à la main sur le VPS (Docker, Nginx et PostgreSQL déjà en place) : images, compose, modèle de configuration, exemple Nginx, scripts de base et de sauvegarde, procédure pas à pas.

**Architecture :** deux images construites sur le VPS (`api` avec le frontend compilé dans `wwwroot`, `mcp`), un compose qui les relie au réseau PostgreSQL existant et ne publie leurs ports que sur `127.0.0.1`. L'API sert le frontend, lit l'adresse réelle derrière Nginx et Cloudflare, et règle le cache des fichiers.

**Spec :** `docs/specs/2026-12-18-mise-en-ligne-design.md`

**Branche :** `feature/mise-en-ligne` (depuis `develop`)

**Stack concernée :** .NET 10, Angular 22, Docker Compose, Nginx (exemple seulement), PostgreSQL 16 (existant).

## Écarts par rapport à la spec (décidés à la planification)

1. **Port des conteneurs.** Les deux conteneurs écoutent sur 8080, fixé par la variable `Urls` des images (le `appsettings.json` du serveur MCP vise `localhost:5280` pour le développement) ; seuls les ports publiés sur `127.0.0.1` sont réglables dans `.env`.
2. **Réseaux de confiance.** Par défaut, l'API croit les en-têtes de relais venant de la boucle locale et des réseaux privés Docker (`172.16.0.0/12`, `10.0.0.0/8`, `192.168.0.0/16`) : Nginx atteint le conteneur par la passerelle Docker. Réglable (`ReverseProxy:KnownNetworks`).

3. **Migrations au démarrage.** Le compose active `Database:MigrateOnStartup` (jusqu'ici réservé au développement) : sans lui, l'API s'arrêtait sur une base vide (découvert à la vérification locale).
4. **Contrôles de santé sans `curl`.** Les images `aspnet` n'ont ni `curl` ni `wget` : la sonde envoie une requête HTTP minimale par `bash` (`/api/health` doit répondre 200 ; `/mcp` sans jeton, 401).
5. **Nginx.** L'exemple utilise `listen 443 ssl http2;`, compris par toutes les versions (Ubuntu 24.04 fournit Nginx 1.24, qui ignore `http2 on;`).
6. **Limitation par visiteur.** Vérifiée de bout en bout (Nginx + conteneurs) plutôt que par un test automatisé : 10 essais refusés pour un visiteur, le suivant bloqué (429), un autre visiteur non bloqué. Les tests automatisés couvrent la lecture de l'adresse.

## Contraintes globales

- Aucun secret ni nom de domaine réel dans le dépôt ; `.env` ignoré par Git et par Docker.
- PostgreSQL et Nginx hors du compose ; réseau `repetitionlink-prod-network` déclaré `external`.
- Les tests existants restent verts ; tests d'intégration pour le service des fichiers et les en-têtes de relais.

---

### Tâche 1 : l'API sert le frontend et lit l'adresse réelle

**Fichiers :** `Api/Extensions/ApplicationBuilderExtensions.cs`, `ServiceCollectionExtensions.cs`, `ReverseProxyOptions.cs` ; tests `StaticFrontendTests.cs`, `ForwardedHeadersTests.cs`.

- [x] **Étape 1 : tests qui échouent.** Fichier statique servi ; route Angular → `index.html` sans cache ; fichier avec empreinte → cache long ; `/api/inconnue` → 404 JSON ; `X-Forwarded-For` cru depuis un proxy de confiance, ignoré sinon ; limitation des connexions par visiteur.
- [x] **Étape 2 :** implémentation (`UseForwardedHeaders` en tête, `UseStaticFiles`, `MapFallbackToFile` hors `/api`).
- [x] **Étape 3 :** commit `feat(mise-en-ligne): l'API sert le frontend et lit l'adresse réelle`.

### Tâche 2 : images et compose

**Fichiers :** `.dockerignore` ; `deploy/Dockerfile.api`, `deploy/Dockerfile.mcp`, `deploy/docker-compose.yml`, `deploy/.env.example`, `.gitignore`.

- [x] **Étape 1 :** images en plusieurs étapes, utilisateur non administrateur, contrôle de santé.
- [x] **Étape 2 :** compose (réseau externe, ports `127.0.0.1`, `restart: unless-stopped`, `mcp` après `api` en bonne santé).
- [x] **Étape 3 :** vérification locale : construction des deux images, démarrage avec un `.env` de test et un PostgreSQL 16 de test sur un réseau du même nom ; `/api/health`, page d'accueil, route Angular, MCP sans jeton (401) et avec jeton.
- [x] **Étape 4 :** commit `feat(mise-en-ligne): images Docker et compose`.

### Tâche 3 : Nginx, base, sauvegardes

**Fichiers :** `deploy/nginx.conf.example`, `deploy/create-database.sql`, `deploy/backup.sh`.

- [x] **Étape 1 :** exemple Nginx (deux blocs, HTTPS, redirection, `real_ip` Cloudflare, en-têtes de relais, `client_max_body_size` pour l'import, MCP en flux sans mise en tampon).
- [x] **Étape 2 :** script SQL (utilisateur et base dédiés) ; `backup.sh` (hebdomadaire, 8 conservées) vérifié contre le PostgreSQL de test, restauration comprise.
- [x] **Étape 3 :** commit `feat(mise-en-ligne): exemple Nginx, base et sauvegardes`.

### Tâche 4 : procédure et documentation

- [x] **Étape 1 :** `docs/DEPLOIEMENT.md` (première installation, mise à jour, retour arrière, journaux, sauvegarde et restauration) ; `ARCHITECTURE.md` (Nginx du VPS comme frontal, ligne VPS) ; `README.md` (lien).
- [x] **Étape 2 :** spec « Implémentée », plan coché ; PR vers `develop`.
