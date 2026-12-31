# Déploiement sur le VPS

Procédure manuelle de mise en ligne d'EnglishBridge (specs [`mise-en-ligne`](specs/2026-12-18-mise-en-ligne-design.md) et [`conteneur-frontend`](specs/2026-12-18-conteneur-frontend-design.md)). Le dépôt fournit tout ce qu'il faut ; chaque déploiement se lance à la main, sur le VPS.

## Vue d'ensemble

```
                                          app.example.com ──▶ 127.0.0.1:5200  conteneur web  (site)
Visiteur ──HTTPS──▶ Cloudflare ──HTTPS──▶ Nginx (hôte)
                    (Full strict)         api.example.com ──▶ 127.0.0.1:5224  conteneur api  (API)
                                          mcp.example.com ──▶ 127.0.0.1:5280  conteneur mcp  (serveur MCP)
                                                                     │
                                               réseau Docker repetitionlink-prod-network
                                                                     │
                                                       conteneur PostgreSQL 16 existant
```

| Élément | Où | Géré par |
| --- | --- | --- |
| Conteneurs `web`, `api` et `mcp` | `deploy/docker-compose.yml` | ce dépôt |
| PostgreSQL | conteneur existant | hors du dépôt (base dédiée créée par `deploy/create-database.sql`) |
| Nginx, certificats | hôte | toi (exemple : `deploy/nginx.conf.example`) |
| Secrets | `deploy/.env` sur le VPS (jamais dans Git) | toi (modèle : `deploy/.env.example`) |
| Sauvegardes | `deploy/backup.sh` + cron hebdomadaire | toi |

Dans ce document, `app.example.com` (site), `api.example.com` (API) et `mcp.example.com` (MCP) désignent tes trois sous-domaines, et `<conteneur-postgres>` le nom de ton conteneur PostgreSQL (`docker ps` le donne).

## Première installation

### 1. Cloudflare

1. Crée trois enregistrements DNS `A` (et `AAAA` si le VPS a une IPv6) vers l'adresse du VPS, **proxifiés** (nuage orange) : site, API et MCP.
2. SSL/TLS → mode de chiffrement **Full (strict)**.
3. Certificat pour Nginx, au choix :
   - **Certificat d'origine Cloudflare** (SSL/TLS → Serveur d'origine → Créer un certificat, valable 15 ans) : enregistre le certificat et la clé sur le VPS, par exemple dans `/etc/ssl/englishbridge/origin.pem` et `origin.key` (`chmod 600` sur la clé) ;
   - ou **Let's Encrypt** (certbot), si tu l'utilises déjà pour tes autres sites.

### 2. Récupérer le dépôt

```bash
git clone --branch develop https://github.com/nganjie/EnglishBridge.git ~/englishbridge
```

```bash
cd ~/englishbridge
```

### 3. Créer la base

Il te faut le superutilisateur de ton conteneur PostgreSQL et une base où il peut se connecter : ce sont les valeurs `POSTGRES_USER` et `POSTGRES_DB` de son compose (l'utilisateur `postgres` n'existe pas si `POSTGRES_USER` a été changé). Ci-dessous : `<superutilisateur>` et `<base-existante>`.

Génère le mot de passe de l'utilisateur `englishbridge` (lettres et chiffres seulement : pas de `!`, que bash interprète, ni de caractère gênant dans la chaîne de connexion) et note-le pour `deploy/.env` :

```bash
EB_DB_PASSWORD=$(openssl rand -hex 24); echo "$EB_DB_PASSWORD"
```

Puis crée la base :

```bash
docker exec -i <conteneur-postgres> psql -U <superutilisateur> -d <base-existante> -v ON_ERROR_STOP=1 -v password="'$EB_DB_PASSWORD'" < deploy/create-database.sql
```

Le script crée l'utilisateur `englishbridge` (ni superutilisateur, ni création de base ou de rôle) et sa base `englishbridge`, fermée aux autres utilisateurs. Les tables sont créées par l'API à son premier démarrage.

### 4. Remplir `deploy/.env`

```bash
cp deploy/.env.example deploy/.env
```

```bash
chmod 600 deploy/.env
```

Ouvre `deploy/.env` et remplis chaque ligne. Les clés se génèrent ainsi :

```bash
openssl rand -base64 48
```

(pour `JWT_SIGNING_KEY`), et :

```bash
openssl rand -hex 32
```

(une fois pour `AI_TOKEN`, une autre fois pour `MCP_ACCESS_TOKEN`).

Pour couper l'accès de l'IA sans toucher au VPS, utilise l'interrupteur de la page Administration > Réglages. Il n'est plus nécessaire de changer `AI_TOKEN` et de redémarrer ; ne le change que si le jeton a fuité.

Les clés des rappels par notification (`PUSH_PUBLIC_KEY`, `PUSH_PRIVATE_KEY`) se créent ensemble, avec Node lancé dans un conteneur jetable :

```bash
docker run --rm node:22-alpine npx -y web-push generate-vapid-keys
```

Copie la clé « Public Key » dans `PUSH_PUBLIC_KEY` et la clé « Private Key » dans `PUSH_PRIVATE_KEY`. Laisse `PUSH_SUBJECT` à l'adresse du site. Ces clés ne changent plus ensuite : en créer de nouvelles désabonne tous les appareils. Sans elles, l'API démarre normalement et le profil indique que les rappels ne sont pas activés.

La correction des rédactions (page « Écrire ») appelle l'API Anthropic. Crée une clé sur la console Anthropic (console.anthropic.com, « API Keys ») et copie-la dans `CLAUDE_API_KEY`. Chaque correction est facturée par Anthropic ; `CLAUDE_DAILY_CORRECTIONS` limite le nombre de corrections par apprenant et par jour (10 par défaut). Sans clé, l'API démarre normalement, la dictée fonctionne et la rédaction indique que la correction n'est pas activée.

Les conversations (page « Parler ») utilisent la même clé. Chaque réplique de l'apprenant est un appel facturé ; `CLAUDE_DAILY_CONVERSATION_MESSAGES` limite les répliques par apprenant et par jour (60 par défaut). Sans clé, la page liste les situations et indique que les conversations ne sont pas activées.

Le lien « Mot de passe oublié » envoie un e-mail par un serveur SMTP. Renseigne `SMTP_HOST`, `SMTP_PORT`, `SMTP_USERNAME`, `SMTP_PASSWORD` et `SMTP_FROM` avec les réglages SMTP de ton fournisseur d'e-mails : l'hébergeur de ton domaine, Gmail (avec un « mot de passe d'application ») ou un service d'envoi comme Brevo ou Mailjet. L'adresse `SMTP_FROM` doit être autorisée par ce fournisseur. Le lien de l'e-mail pointe vers le site (`Accounts:AppUrl` dans `appsettings.Production.json`). Sans ces réglages, l'API démarre normalement et la page indique que l'envoi n'est pas disponible ; un administrateur peut toujours réinitialiser un mot de passe depuis Administration > Comptes.

Les adresses publiques ne sont pas dans `deploy/.env` : celle de l'API est fixée à la compilation du site (`EnglishBridge.Web/src/environments/environment.prod.ts`), celle du site, que l'API autorise à l'appeler, dans `EnglishBridgeBackend/src/EnglishBridge.Api/appsettings.Production.json`. Pour en changer une, modifie le fichier puis reconstruis le conteneur concerné (`web` ou `api`).

La chaîne de connexion a cette forme, avec le nom du conteneur PostgreSQL comme hôte :

```
DATABASE_CONNECTION_STRING=Host=<conteneur-postgres>;Port=5432;Database=englishbridge;Username=englishbridge;Password=<mot-de-passe>
```

Si les ports 5200, 5224 ou 5280 sont déjà pris sur l'hôte, change `WEB_PORT`, `API_PORT` ou `MCP_PORT` (et reporte-les dans Nginx).

### 5. Construire et démarrer

```bash
docker compose -f deploy/docker-compose.yml up -d --build
```

La première construction prend quelques minutes. Vérifie que les trois conteneurs passent à `healthy` (environ une minute) :

```bash
docker compose -f deploy/docker-compose.yml ps
```

```bash
curl -s http://127.0.0.1:5224/api/health
```

La réponse attendue contient `"status":"healthy","database":true`.

### 6. Nginx

1. Copie l'exemple (un bloc par sous-domaine) et remplace les sous-domaines, les chemins de certificats et, si besoin, les ports :

   ```bash
   sudo cp deploy/nginx.conf.example /etc/nginx/sites-available/englishbridge
   ```

2. Les lignes `set_real_ip_from` / `real_ip_header` en tête du fichier ne doivent exister qu'**une fois** sur le serveur : si une autre de tes applications les déclare déjà, supprime-les de ce fichier.
3. Active le site, teste et recharge :

   ```bash
   sudo ln -s /etc/nginx/sites-available/englishbridge /etc/nginx/sites-enabled/englishbridge
   ```

   ```bash
   sudo nginx -t
   ```

   ```bash
   sudo systemctl reload nginx
   ```

4. Ouvre `https://app.example.com` : l'écran de connexion s'affiche.

### 7. Compte administrateur

Inscris-toi sur le site avec l'adresse mise dans `ADMIN_EMAIL` : le compte reçoit le rôle Admin dès l'inscription (le menu Administration apparaît). Si le compte existait déjà, il le reçoit au prochain démarrage de l'API.

### 8. Connecter une IA au MCP

- Adresse : `https://mcp.example.com/mcp`
- En-tête : `Authorization: Bearer <MCP_ACCESS_TOKEN>`

Exemple avec Claude Code :

```bash
claude mcp add --transport http englishbridge https://mcp.example.com/mcp --header "Authorization: Bearer <MCP_ACCESS_TOKEN>"
```

Claude Desktop, Cursor et les autres clients MCP qui acceptent un en-tête fonctionnent de la même façon. Les connecteurs web de claude.ai et ChatGPT demandent OAuth : ils viendront avec une fonctionnalité dédiée.

### 9. Sauvegardes hebdomadaires

Teste une première sauvegarde :

```bash
sudo PG_CONTAINER=<conteneur-postgres> ~/englishbridge/deploy/backup.sh
```

Elle est écrite dans `/var/backups/englishbridge/` (lisible par root seulement). Puis installe la tâche planifiée (dimanche à 3 h 17) :

```bash
sudo crontab -e
```

et ajoute la ligne (en remplaçant le chemin et le conteneur) :

```
17 3 * * 0 PG_CONTAINER=<conteneur-postgres> /home/<utilisateur>/englishbridge/deploy/backup.sh >> /var/log/englishbridge-backup.log 2>&1
```

Le script sauvegarde aussi les images envoyées depuis l'administration (volume Docker `englishbridge-media`) dans une archive `media-AAAAMMJJ-HHMMSS.tar.gz`. Il garde les 8 dernières sauvegardes de chaque sorte (environ deux mois). Pense à copier de temps en temps une sauvegarde hors du VPS.

## Mettre à jour

```bash
cd ~/englishbridge
```

```bash
git pull
```

Puis, selon ce qui a changé, reconstruis seulement le conteneur concerné (les autres continuent de tourner) :

```bash
docker compose -f deploy/docker-compose.yml up -d --build web
```

```bash
docker compose -f deploy/docker-compose.yml up -d --build api
```

```bash
docker compose -f deploy/docker-compose.yml up -d --build mcp
```

Ou tout à la fois : `docker compose -f deploy/docker-compose.yml up -d --build`. Si une modification touche le site et l'API, mets à jour **l'API d'abord**, puis le site.

Les migrations de la base s'appliquent au démarrage de l'API. `index.html` n'étant jamais mis en cache, les visiteurs voient le nouveau site au rechargement suivant.

Avant une mise à jour importante de l'API, une sauvegarde manuelle ne coûte rien (étape 9).

## Revenir à la version précédente

1. Repère la version voulue :

   ```bash
   git log --oneline -10
   ```

2. Reviens dessus et reconstruis :

   ```bash
   git checkout <commit>
   ```

   ```bash
   docker compose -f deploy/docker-compose.yml up -d --build web
   ```

   (ou `api`, selon le conteneur à ramener en arrière).

3. Pour revenir ensuite à la version courante : `git checkout develop`, puis la mise à jour habituelle.

Si la version annulée avait ajouté une migration, l'ancienne API peut refuser la base modifiée : restaure alors la sauvegarde faite avant la mise à jour (ci-dessous).

## Journaux et état

```bash
docker compose -f deploy/docker-compose.yml ps
```

```bash
docker compose -f deploy/docker-compose.yml logs -f --tail 100 api
```

```bash
docker compose -f deploy/docker-compose.yml logs -f --tail 100 mcp
```

```bash
docker compose -f deploy/docker-compose.yml logs -f --tail 100 web
```

Redémarrer un service : `docker compose -f deploy/docker-compose.yml restart api`. Tout arrêter : `docker compose -f deploy/docker-compose.yml down` (la base n'est pas touchée).

## Restaurer une sauvegarde

1. Arrête l'application :

   ```bash
   docker compose -f deploy/docker-compose.yml stop api mcp
   ```

2. Restaure (remplace le fichier par la sauvegarde choisie) :

   ```bash
   sudo sh -c 'docker exec -i <conteneur-postgres> pg_restore -U englishbridge -d englishbridge --clean --if-exists --no-owner --single-transaction < /var/backups/englishbridge/englishbridge-AAAAMMJJ-HHMMSS.dump'
   ```

3. Si des images ont été perdues, remets aussi l'archive des images de la même date :

   ```bash
   sudo sh -c 'docker run --rm -i --user root --entrypoint tar -v englishbridge-media:/media englishbridge-api:latest -xzf - -C /media < /var/backups/englishbridge/media-AAAAMMJJ-HHMMSS.tar.gz'
   ```

4. Redémarre :

   ```bash
   docker compose -f deploy/docker-compose.yml start api mcp
   ```

La restauration se fait en une transaction : en cas d'erreur, la base reste telle qu'avant.

## En cas de problème

| Symptôme | Piste |
| --- | --- |
| `api` reste `unhealthy` ou redémarre en boucle | `logs api` : chaîne de connexion, mot de passe, réseau `DATABASE_NETWORK` |
| `required variable … is missing` au démarrage | une ligne de `deploy/.env` est vide |
| Erreur 502 dans le navigateur | conteneurs arrêtés, ou ports de Nginx différents de `WEB_PORT` / `API_PORT` / `MCP_PORT` |
| Le site s'affiche mais rien ne charge (erreur CORS dans la console) | Le journal de l'API (`docker compose -f deploy/docker-compose.yml logs api`) donne au démarrage les « Origines autorisées » : l'adresse du site doit y être. Sinon, l'API ne répond pas : une erreur 502 ou la page d'un autre site (bloc Nginx du sous-domaine de l'API absent ou non chargé) apparaît aussi comme une erreur CORS ; tester `https://api.example.com/api/health`. |
| Erreur 525 / 526 (Cloudflare) | certificat de Nginx absent, expiré ou ne couvrant pas le sous-domaine |
| Tout le monde bloqué après quelques connexions (429) | lignes `real_ip` absentes de Nginx : l'API voit l'adresse de Cloudflare pour tous |
| Le client IA reçoit 401 | jeton différent de `MCP_ACCESS_TOKEN`, ou en-tête `Authorization` absent |
