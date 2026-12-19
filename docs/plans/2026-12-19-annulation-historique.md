# Plan — Annulation depuis le journal

Spec : [`2026-12-19-annulation-historique-design.md`](../specs/2026-12-19-annulation-historique-design.md) · Branche : `feature/annulation-historique`

## Tâches

- [x] 1. `AuditAction.Restored` : une remise en place est journalisée comme telle.
- [x] 2. `EnglishBridgeDataContext.RestoreSnapshot` : remettre sur un contenu les valeurs d'un instantané du journal.
- [x] 3. `IAuditLogService.UndoAsync` et `can_undo` dans la liste ; route `POST api/admin/audit-log/{id}/undo` ; code `audit.not_latest`.
- [x] 4. Tests backend : modification annulée (valeurs et exemples), suppression annulée puis remise en place annulée, création annulée, refus (pas la dernière, parent supprimé, thème non vide, introuvable).
- [x] 5. Frontend : bouton « Annuler » dans le journal, message de confirmation ou de refus, libellés « Remise en place », « Exercice » et « Ressource » ; tests.
- [x] 6. Documentation : spec, plan, feuille de route.

## Écarts

- Les liens d'un exercice vers ses éléments sont dans l'exercice lui-même (`item_ids`) : ils sont bien rétablis par l'annulation d'une modification.
