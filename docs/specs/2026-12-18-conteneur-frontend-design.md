# Design — Conteneur frontend séparé

Date : 2026-12-18
Statut : Brouillon (décisions F1 à F4 à valider)
Dépend de : `mise-en-ligne`
Branche : `feature/conteneur-frontend`
Plan : à écrire après validation

## Objectif

Mettre à jour le frontend et l'API **indépendamment** sur le VPS, avec une mise en place **la plus simple possible**. Demandé par le propriétaire le 2026-12-18.

## État actuel

Le frontend est compilé dans l'image de l'API, qui le sert. Changer un écran oblige à reconstruire et redémarrer l'API.

## Décisions (à valider)

| # | Décision |
| --- | --- |
| F1 | **Conteneur `web`** : image `nginx:alpine` avec le site Angular compilé (`deploy/Dockerfile.web`, configuration `deploy/nginx.web.conf`). Il sert le site et transmet `/api/` au conteneur `api`. |
| F2 | **Rien ne change dans le Nginx du VPS** : le sous-domaine de l'application pointe toujours vers un seul port (`127.0.0.1:5224`), qui est maintenant celui du conteneur `web`. L'API n'est plus publiée sur l'hôte. |
| F3 | **L'API ne sert plus le site** : son image perd l'étape Node (plus légère, plus rapide à construire). Elle garde le 404 JSON pour une route `/api` inconnue et la lecture de l'adresse réelle du visiteur. |
| F4 | **Mises à jour** : `docker compose -f deploy/docker-compose.yml up -d --build web` pour le frontend seul, `… api` pour l'API seule. Si une modification touche les deux : API d'abord. |

## Ce qui reste comme aujourd'hui

- Même adresse pour le site et l'API : pas de CORS, cookie de connexion et code Angular inchangés.
- Règles de cache (`index.html` jamais en cache, fichiers à empreinte un an) et affichage des routes comme `/progression`, désormais faits par le Nginx du conteneur `web`.
- Développement local (`ng serve`), serveur MCP, base, sauvegardes.

## Tests attendus

- API : route `/api` inconnue → 404 JSON ; adresse réelle du visiteur toujours lue.
- Local : trois conteneurs `healthy` ; `/`, `/progression`, un script à empreinte et `/api/health` répondent par le port 5224 ; reconstruire `web` ne redémarre pas `api`.

## Limite

Pendant le redémarrage du conteneur `web` (une ou deux secondes), le site ne répond pas ; l'API et le serveur MCP continuent de tourner.
