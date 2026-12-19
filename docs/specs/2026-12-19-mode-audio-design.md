# Design — Mode audio

Date : 2026-12-19
Statut : Implémentée — validée par délégation (le propriétaire a demandé le 2026-12-19 de réaliser les fonctionnalités suivantes sans son aval)

## Besoin

Réviser pendant un trajet, sans regarder l'écran : l'audio pose la question, laisse un temps pour répondre, puis donne la réponse.

## Décisions

| # | Décision |
| --- | --- |
| MA1 | Le mode audio est une page de « Réviser » (`/reviser/audio`), ouverte par un bouton « Mode audio » dans son en-tête. Il reprend les mêmes choix : erreurs récentes, un niveau, un thème. Aucun nouvel appel à l'API. |
| MA2 | Chaque élément n'est lu qu'une fois par écoute, même s'il a plusieurs cartes. |
| MA3 | Déroulé d'un élément : la question (le mot français, lu par une voix française), un silence pour répondre à voix haute, la réponse en anglais (enregistrement humain s'il existe), la même réponse ralentie, puis le premier exemple. On passe seul à l'élément suivant. |
| MA4 | Réglages gardés sur l'appareil : sens (FR → EN par défaut, ou EN → FR) et temps pour répondre (3, 5 ou 8 secondes ; 5 par défaut). |
| MA5 | Commandes : écouter / arrêter, élément précédent, élément suivant. Arrêter puis reprendre relance l'élément depuis sa question. |
| MA6 | L'écoute **ne note aucune carte** : sans réponse vérifiée, une note fausserait la révision espacée. |
| MA7 | L'écran affiche aussi la question puis la réponse, pour qui y jette un œil. L'écran reste allumé pendant l'écoute quand le navigateur le permet (sinon la synthèse vocale peut s'arrêter). |
| MA8 | Sans voix anglaise sur l'appareil, la page le dit et le bouton d'écoute est désactivé. Sans voix française, le texte français est lu par la voix par défaut avec la langue française indiquée. |

## Hors périmètre

- Lecture écran verrouillé ou en arrière-plan (dépend du navigateur et du système).
- Reconnaissance de la réponse dite à voix haute.
