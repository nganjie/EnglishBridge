# Design — Images des éléments

Date : 2026-12-19
Statut : Implémentée — validée par délégation (le propriétaire a demandé le 2026-12-19 de réaliser les fonctionnalités suivantes sans son aval)

## Besoin

Le cahier des charges prévoit une image pour chaque mot, avec une vraie photo pour les objets. L'image aide à retenir le sens sans passer par le français. Le contenu est ajouté par l'IA via le MCP et par l'administrateur.

## Décisions

| # | Décision |
| --- | --- |
| IM1 | Une image facultative par élément, sous forme de lien direct `https://upload.wikimedia.org/...` (jpg, jpeg, png, webp, gif, svg), comme l'enregistrement humain. Rien n'est stocké sur le serveur : pas de téléversement, pas d'espace disque, licences libres. |
| IM2 | Le crédit (auteur et licence, 200 caractères au plus) est obligatoire dès qu'une image est donnée, comme l'exigent les licences Creative Commons. Sans image, le crédit est effacé. |
| IM3 | Administration : champ « Image (Wikimedia) », champ « Crédit de l'image » et aperçu dans le formulaire d'un élément. |
| IM4 | Import JSON et MCP (`add_items`, `update_item`) acceptent `image_url` et `image_credit`. La description des outils demande une vraie photo pour les objets concrets, un lien vérifié, et aucune image pour les mots abstraits ou la grammaire. |
| IM5 | Affichage : grande image avec son crédit à la présentation d'un élément nouveau ; image comme indice sur la carte « comment dit-on » ; vignette dans la liste des mots d'un thème (crédit en infobulle). Les cartes « reconnaître » et « écouter » n'en montrent pas, pour ne pas donner la réponse. |
| IM6 | Les images se chargent à la demande, sans transmettre l'adresse de la page (`referrerpolicy="no-referrer"`). Une image qui ne se charge pas disparaît sans laisser de cadre vide. |

## Modèle

Deux colonnes facultatives sur `items` : `image_url` (500) et `image_credit` (200). Migration `AddItemImages`.

## Hors périmètre

- Téléversement d'images sur le serveur et images des mini-cours et des exercices : réalisés par la spec [`images-cours-exercices`](2026-12-31-images-cours-exercices-design.md).
