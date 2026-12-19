# Design — Annulation depuis le journal

Date : 2026-12-19
Statut : Implémentée — validée par délégation (le propriétaire a demandé le 2026-12-19 de réaliser les fonctionnalités 25 à 29 sans son aval)

## Besoin

Depuis le journal d'administration, annuler une modification du contenu, qu'elle vienne de l'administrateur ou de l'IA (cahier des charges : historique et annulation). Jusqu'ici le journal se consultait seulement.

## Décisions

| # | Décision |
| --- | --- |
| AH1 | Seule la **dernière** action sur un contenu peut être annulée. Les plus anciennes dépendent de celles qui ont suivi. Le journal indique `can_undo` sur chaque ligne et n'affiche le bouton « Annuler » que sur celles-là. |
| AH2 | Annuler une **création** supprime le contenu ; c'est refusé pour un domaine ou un thème qui contient encore quelque chose (`content.not_empty`). Annuler une **suppression** remet le contenu en place ; c'est refusé si son domaine ou son thème n'existe plus (`content.parent_not_found`) ou si un contenu identique a été créé depuis (`content.duplicate`). Annuler une **modification** redonne au contenu toutes les valeurs de l'avant, statut compris. |
| AH3 | L'annulation est une écriture comme une autre : elle est journalisée à son nom (une remise en place est une nouvelle action, « Remise en place » / `restored`). Elle peut donc à son tour être annulée. |
| AH4 | Route `POST /api/admin/audit-log/{id}/undo` (administrateur). Une action qui n'est plus la dernière est refusée (`audit.not_latest`, 409). |
| AH5 | Concerne les six natures du journal : domaines, thèmes, éléments, mini-cours, exercices et ressources d'immersion. |
