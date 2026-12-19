# Design — Ressources d'immersion dans l'administration

Date : 2026-12-19
Statut : Implémentée — validée par délégation (le propriétaire a demandé le 2026-12-19 de réaliser les fonctionnalités 25 à 29 sans son aval)

## Besoin

Ajouter, corriger ou retirer soi-même une vidéo, un podcast, un article ou une lecture. Jusqu'ici seule l'IA en ajoutait ; l'administrateur pouvait seulement valider ou rejeter.

## Décisions

| # | Décision |
| --- | --- |
| SI1 | Une page **Administration > Ressources** (menu Contenu), sur le modèle des mini-cours : choix du thème et du niveau, liste avec nature, niveau et statut, lien vers la source, modification et suppression avec confirmation. |
| SI2 | Le formulaire reprend les règles de l'immersion (IM1). Une lecture demande un texte, le lien est alors facultatif. Les autres natures demandent un lien `https`, la transcription est alors facultative. L'API reste juge et renvoie les erreurs par champ. |
| SI3 | Une ressource ajoutée ou corrigée par l'administrateur est **validée d'office** (origine « manuelle »), comme les autres contenus. Corriger une ressource de l'IA la valide. Version obligatoire à la modification (écritures concurrentes). |
| SI4 | Routes `POST /api/admin/immersion/resources` et `PUT /api/admin/immersion/resources/{id}`, à côté de la liste, du détail et de la suppression existants. Le journal et l'annulation (fonctionnalité 26) s'appliquent. |
