# Design — Faux amis et pièges

Date : 2026-12-19
Statut : Implémentée — validée par délégation (le propriétaire a demandé le 2026-12-19 de réaliser les fonctionnalités suivantes sans son aval)

## Besoin

Le cahier des charges prévoit un domaine dédié aux pièges propres aux francophones (faux amis comme *actually* ou *library*, calques comme *I am agree*), qui s'enrichit automatiquement des erreurs de l'apprenant.

## Décisions

| # | Décision |
| --- | --- |
| FA1 | Le domaine « Faux amis et pièges » est du contenu ordinaire (domaine, thèmes, éléments, mini-cours), créé et enrichi par l'IA via le MCP, puis validé par l'administrateur. Aucun type d'élément nouveau. |
| FA2 | Chaque erreur corrigée par l'IA dans une rédaction ou une conversation est enregistrée comme piège de l'apprenant : texte fautif, correction, explication, catégorie (rédaction seulement), activité. La même erreur (même texte fautif et même correction, sans tenir compte de la casse ni des espaces) n'est comptée qu'une fois de plus. Une correction identique au texte est ignorée. |
| FA3 | Page Progression, section « Mes pièges » : les 30 pièges les plus fréquents puis les plus récents, avec le texte barré → la correction, l'explication et le nombre de fois. |
| FA4 | « Compris » retire un piège. S'il est refait, il revient avec un compteur remis à 1. |
| FA5 | L'IA lit via le MCP (`list_frequent_mistakes`) les erreurs les plus faites, tous apprenants confondus, **sans identifier personne** : texte, correction, explication, nombre d'apprenants, nombre de fois, et si un élément porte déjà la correction. Ses consignes l'invitent à couvrir les erreurs récurrentes dans le domaine « Faux amis et pièges ». |
| FA6 | Une erreur dont la correction est un élément publié renvoie toujours la carte « produire » de cet élément en révision (comportement existant de la rédaction et des conversations). |
| FA7 | Les erreurs aux quiz, tests et révisions restent suivies par la révision espacée et la liste « Points faibles » : pas de doublon dans « Mes pièges ». |

## Modèle

Table `learner_mistakes` : apprenant, texte fautif et correction (200 caractères, avec leurs formes normalisées), explication (500), catégorie, activité, nombre de fois, première et dernière date. Index unique (apprenant, texte normalisé, correction normalisée). Migration `AddLearnerMistakes`.

## API

- `GET /api/mistakes` : pièges de l'apprenant connecté (`total` et les 30 premiers).
- `DELETE /api/mistakes/{id}` : « Compris ».
- `GET /api/ai/mistakes?limit=` (MCP) : erreurs fréquentes, 50 par défaut, 100 au plus.

## Hors périmètre

- Révision espacée des pièges eux-mêmes (ce sont des phrases libres, pas des éléments).
- Écran d'administration des erreurs fréquentes : l'IA les traite via le MCP.
