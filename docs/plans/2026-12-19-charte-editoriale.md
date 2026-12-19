# Plan — Charte éditoriale

Spec : [`2026-12-19-charte-editoriale-design.md`](../specs/2026-12-19-charte-editoriale-design.md) · Branche : `feature/charte-editoriale`

## Tâches

- [x] 1. Motif de rejet : colonne `rejection_reason` sur les contenus (migration `AddRejectionReason`), `ReviewSelection.Reason`, stocké au rejet et effacé à la validation ; tests.
- [x] 2. API pour l'IA : `GET api/ai/coverage` et `GET api/ai/rejections` dans `AiContentService` ; tests.
- [x] 3. Charte éditoriale embarquée dans le serveur MCP ; outils `get_editorial_guide`, `get_coverage`, `list_rejections` ; ressource et prompts ; consignes du serveur ; tests.
- [x] 4. Frontend : champ « Motif du rejet » dans l'écran « À valider » ; test.
- [x] 5. Documentation : spec, plan, feuille de route, glossaire, conventions (ARCHITECTURE, BACKEND).

## Écarts

- Aucun.
