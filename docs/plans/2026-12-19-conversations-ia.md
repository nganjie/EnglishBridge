# Plan — Conversations avec l'IA

Spec : [`2026-12-19-conversations-ia-design.md`](../specs/2026-12-19-conversations-ia-design.md)
Branche : `feature/conversations-ia`

## Tâches

- [x] 1. Modèles `Models/Conversations` (situations, messages, corrections, DTO, codes d'erreur) et origine de révision `Chat`.
- [x] 2. Entité `Conversation` (messages en jsonb), configuration, migration `AddConversations`.
- [x] 3. Situations statiques `ConversationScenarios` (24) et leurs tests.
- [x] 4. Partenaire `IConversationPartner` / `ClaudeConversationPartner` (multi-tour, sortie structurée) et test du mappage.
- [x] 5. Règles partagées avec la rédaction : niveau travaillé et renvoi des erreurs en révision, extraits dans un utilitaire statique.
- [x] 6. `IConversationService` / `ConversationService` (options, démarrer, répondre, terminer, historique, détail) et tests d'intégration avec un faux partenaire.
- [x] 7. `ConversationsController` et codes HTTP.
- [x] 8. Frontend : API, module `conversation` (liste des situations, historique, discussion avec micro et lecture), route `/parler`, menu, lien du profil, specs.
- [x] 9. Captures 360 et 1280 px, documentation (glossaire, déploiement), feuille de route.

## Écarts

- Le rôle donné à l'IA reste côté serveur : l'API ne renvoie que le titre et le contexte de la situation.
- Le niveau de la conversation est le plus haut entre celui de la situation et le niveau travaillé : une situation d'un niveau inférieur reste au niveau de l'apprenant.
- Le quota de répliques suit le jour UTC, comme la rédaction.
- Le niveau travaillé et le renvoi des erreurs en révision sont partagés avec la rédaction (`LevelGates.WorkingLevelAsync`, `MistakeRevision`).
- Sur mobile, la zone de saisie reste collée au-dessus de la barre d'onglets.
- Non vérifié : un vrai appel à l'API Anthropic (pas d'accès réseau depuis l'environnement de développement) et la dictée au micro dans un vrai navigateur.

