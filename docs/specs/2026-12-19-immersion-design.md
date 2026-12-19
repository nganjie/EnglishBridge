# Design — Immersion

Date : 2026-12-19
Statut : Implémentée — validée par délégation (le propriétaire a demandé le 2026-12-19 de réaliser les fonctionnalités suivantes sans son aval)

## Besoin

Vidéos, podcasts et articles par niveau et par thème. Un clic sur un mot inconnu l'ajoute aux révisions de l'apprenant, avec sa phrase (cahier des charges).

## Décisions

| # | Décision |
| --- | --- |
| IM1 | Une **ressource d'immersion** (`ImmersionResource`, table `immersion_resources`) est rattachée à un thème et à un niveau. Elle est d'une de ces natures : vidéo, podcast, article ou lecture (texte original lu dans l'application). Elle porte un titre, un résumé en français, un nom de source et une durée facultatifs. Elle a un lien `https`, obligatoire sauf pour une lecture. Elle peut avoir un texte ou une transcription (6 000 caractères au plus), obligatoire pour une lecture. Le titre est unique par thème et niveau. |
| IM2 | C'est du contenu comme les autres : l'IA l'ajoute, la corrige ou la supprime par le MCP (`add_resource`, `update_resource`, `delete_resource`, `list_resources`). Elle passe par la file « À vérifier », où l'administrateur la valide ou la rejette (nature « Immersion », lien vers la source). Le journal d'audit est automatique. |
| IM3 | Page « Immersion » (`/immersion`, menu latéral, et lien depuis le profil sur mobile) : les ressources validées des thèmes actifs, filtrées par niveau, puis « Mes mots ». |
| IM4 | Page d'une ressource : le lien vers la source s'ouvre dans un nouvel onglet, et le texte s'affiche s'il y en a un. Chaque mot du texte se clique. Le mot choisi s'affiche avec sa phrase, un bouton d'écoute et « Ajouter à mes révisions ». Les mots déjà gardés sont soulignés. Les vidéos et podcasts ne sont pas intégrés dans la page : ils s'ouvrent chez leur éditeur. |
| IM5 | Garder un mot (`SavedWord`, table `saved_words`, un par apprenant et par forme normalisée) cherche un élément validé et visible dont l'anglais est le mot, ou une forme simple de celui-ci : pluriel, 3ᵉ personne, -ed, -ing, « to » + verbe. S'il en trouve un, les quatre cartes de l'élément entrent dans les révisions, comme pour un élément découvert en session. Sinon le mot est gardé en attente. |
| IM6 | « Mes mots » liste les mots gardés avec leur phrase : « En révision » avec la traduction quand un élément a été trouvé, « Bientôt ajouté » sinon. Un mot en attente est rattaché tout seul à l'affichage de la liste dès que l'élément existe. L'apprenant peut retirer un mot ; ses cartes restent. |
| IM7 | L'IA lit les mots les plus gardés (`list_saved_words`, sans identifier les apprenants), avec « covered » quand un élément existe déjà. Elle ajoute les mots manquants comme éléments, avec la phrase en exemple. |

## Hors périmètre

- Lecteur vidéo ou audio intégré, sous-titres synchronisés.
- Formes irrégulières (« went » → « go ») : sans dictionnaire, elles ne se rattachent qu'à un élément qui a cette forme.
- Formulaire d'édition des ressources dans l'administration : l'IA les corrige, l'administrateur valide, rejette ou garde.
