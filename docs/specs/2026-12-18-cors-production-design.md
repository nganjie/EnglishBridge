# Design — Origine du site de production dans l'API (CORS)

Date : 2026-12-18
Statut : Implémentée (demande du propriétaire, 2026-12-18 : erreurs CORS depuis `https://englishbridge.mikroteknetwork.com`)
Dépend de : `environnement-prod`, `conteneur-frontend` (remplace la variable `APP_URL`)

## Objectif

L'API de production accepte les appels du site de production sans dépendre d'une variable à recopier à la main, symétriquement à `environment.prod.ts` côté frontend.

## Décisions

| # | Décision |
| --- | --- |
| K1 | `appsettings.Production.json` : `Cors:Origins = ["https://englishbridge.mikroteknetwork.com"]`. L'image de l'API tourne en `Production` : l'origine est donc prise en compte sans configuration sur le VPS. |
| K2 | Les origines configurées sont normalisées (espaces et `/` final retirés) : `https://site/` vaut `https://site`. |
| K3 | Au démarrage, l'API journalise les origines autorisées ; aucune origine hors développement donne un avertissement. |
| K4 | La variable `APP_URL` est retirée du compose et de `.env.example`. Une origine supplémentaire reste possible par variable d'environnement (`Cors__Origins__1`). |

## Tests attendus

- Une origine configurée avec `/` final autorise l'origine sans `/`.
- La configuration `Production` autorise l'origine du site de production et pas une autre.
