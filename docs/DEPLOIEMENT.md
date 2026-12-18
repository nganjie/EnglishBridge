# Déploiement sur le VPS

Procédure manuelle de mise en ligne d'EnglishBridge (spec [`mise-en-ligne`](specs/2026-12-18-mise-en-ligne-design.md)). Le dépôt fournit tout ce qu'il faut ; chaque déploiement se lance à la main, sur le VPS.

## Vue d'ensemble

```
Visiteur ──HTTPS──▶ Cloudflare ──HTTPS──▶ Nginx (hôte) ──HTTP──▶ 127.0.0.1:5224  conteneur api  (frontend + API)
                    (Full strict)                     └─HTTP──▶ 127.0.0.1:5280  conteneur mcp  (serveur MCP)
                                                                     │
                                               réseau Docker repetitionlink-prod-network
                                                                     │
                                                       conteneur PostgreSQL 16 existant
```

| Élément | Où | Géré par |
| --- | --- | --- |
| Conteneurs `api` et `mcp` | `deploy/docker-compose.yml` | ce dépôt |
| PostgreSQL | conteneur existant | hors du dépôt (base dédiée créée par `deploy/create-database.sql`) |
| Nginx, certificats | hôte | toi (exemple : `deploy/nginx.conf.example`) |
| Secrets | `deploy/.env` sur le VPS (jamais dans Git) | toi (modèle : `deploy/.env.example`) |
| Sauvegardes | `deploy/backup.sh` + cron hebdomadaire | toi |

Dans ce document, `app.example.com` et `mcp.example.com` désignent tes deux sous-domaines, et `<conteneur-postgres>` le nom de ton conteneur PostgreSQL (`docker ps` le donne).

## Première installation

### 1. Cloudflare

1. Crée deux enregistrements DNS `A` (et `AAAA` si le VPS a une IPv6) vers l'adresse du VPS, **proxifiés** (nuage orange) : un pour l'application, un pour le MCP.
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

Choisis un mot de passe pour l'utilisateur `englishbridge` (par exemple `openssl rand -hex 24`), puis :

```bash
docker exec -i <conteneur-postgres> psql -U postgres -v ON_ERROR_STOP=1 -v password="'<mot-de-passe>'" < deploy/create-database.sql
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

La chaîne de connexion a cette forme, avec le nom du conteneur PostgreSQL comme hôte :

```
DATABASE_CONNECTION_STRING=Host=<conteneur-postgres>;Port=5432;Database=englishbridge;Username=englishbridge;Password=<mot-de-passe>
```

Si les ports 5224 ou 5280 sont déjà pris sur l'hôte, change `API_PORT` ou `MCP_PORT` (et reporte-les dans Nginx).

### 5. Construire et démarrer

```bash
docker compose -f deploy/docker-compose.yml up -d --build
```

La première construction prend quelques minutes. Vérifie que les deux conteneurs passent à `healthy` (environ une minute) :

```bash
docker compose -f deploy/docker-compose.yml ps
```

```bash
curl -s http://127.0.0.1:5224/api/health
```

La réponse attendue contient `"status":"healthy","database":true`.

### 6. Nginx

1. Copie l'exemple et remplace les sous-domaines, les chemins de certificats et, si besoin, les ports :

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

Le script garde les 8 dernières sauvegardes (environ deux mois). Pense à copier de temps en temps une sauvegarde hors du VPS.

## Mettre à jour

```bash
cd ~/englishbridge
```

```bash
git pull
```

```bash
docker compose -f deploy/docker-compose.yml up -d --build
```

Les migrations de la base s'appliquent au démarrage. Un `index.html` n'étant jamais mis en cache, les visiteurs voient la nouvelle version au rechargement suivant.

Avant une mise à jour importante, une sauvegarde manuelle ne coûte rien (étape 9).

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
   docker compose -f deploy/docker-compose.yml up -d --build
   ```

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

Redémarrer un service : `docker compose -f deploy/docker-compose.yml restart api`. Tout arrêter : `docker compose -f deploy/docker-compose.yml down` (la base n'est pas touchée).

## Restaurer une sauvegarde

1. Arrête l'application :

   ```bash
   docker compose -f deploy/docker-compose.yml stop api mcp
   ```

2. Restaure (remplace le fichier par la sauvegarde choisie) :

   ```bash
   sudo sh -c 'docker exec -i <conteneur-postgres> pg_restore -U postgres -d englishbridge --clean --if-exists --no-owner --role=englishbridge --single-transaction < /var/backups/englishbridge/englishbridge-AAAAMMJJ-HHMMSS.dump'
   ```

3. Redémarre :

   ```bash
   docker compose -f deploy/docker-compose.yml start api mcp
   ```

La restauration se fait en une transaction : en cas d'erreur, la base reste telle qu'avant.

## En cas de problème

| Symptôme | Piste |
| --- | --- |
| `api` reste `unhealthy` ou redémarre en boucle | `logs api` : chaîne de connexion, mot de passe, réseau `DATABASE_NETWORK` |
| `required variable … is missing` au démarrage | une ligne de `deploy/.env` est vide |
| Erreur 502 dans le navigateur | conteneurs arrêtés, ou ports de Nginx différents de `API_PORT` / `MCP_PORT` |
| Erreur 525 / 526 (Cloudflare) | certificat de Nginx absent, expiré ou ne couvrant pas le sous-domaine |
| Tout le monde bloqué après quelques connexions (429) | lignes `real_ip` absentes de Nginx : l'API voit l'adresse de Cloudflare pour tous |
| Le client IA reçoit 401 | jeton différent de `MCP_ACCESS_TOKEN`, ou en-tête `Authorization` absent |
