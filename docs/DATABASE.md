# Conventions base de données (PostgreSQL / EF Core)

## Nommage

- Tables et colonnes en **snake_case**, tables au pluriel : `review_cards`, `next_due_at`. Appliqué automatiquement par `EFCore.NamingConventions` (`UseSnakeCaseNamingConvention()`) ; le code C# reste en PascalCase.
- Clés étrangères : `<entité>_id` (`theme_id`).
- Index : nom généré par EF, sauf index partiels ou fonctionnels, nommés explicitement `ix_<table>_<colonnes>`.

## Colonnes communes

| Colonne | Type | Règle |
| --- | --- | --- |
| `id` | `uuid` | Clé primaire, générée côté application avec `Guid.CreateVersion7()` (ordonnée dans le temps) |
| `created_at` / `updated_at` | `timestamptz` | Renseignées par l'intercepteur, toujours en UTC |
| `created_by` / `updated_by` | `uuid` | Utilisateur à l'origine de l'écriture |
| `deleted_at` | `timestamptz` null | Suppression logique, **uniquement sur les tables de contenu** ; filtre global EF |

Les tables de progression (`review_logs`, `test_results`…) ne sont jamais supprimées logiquement : elles sont l'historique.

## Types

- Énumérations stockées en **texte** (`HasConversion<string>()`), jamais en entier : la base reste lisible et l'ajout d'une valeur ne décale rien.
- Montants de temps : `interval` ou entier en secondes, nommé avec l'unité (`duration_seconds`).
- Données structurées figées (instantanés, réponses d'un test) : `jsonb`.
- Texte : `text` ; longueur maximale imposée seulement quand elle a un sens métier.

## Règles métier portées par la base

- **Anti-doublon** : index unique sur (`theme_id`, `normalized_english`, `type`) des éléments non supprimés : un élément est unique dans son thème. `normalized_english` est calculé par une extension pure de `Entities/Extensions/` (minuscules, sans ponctuation, espaces réduits) et stocké en colonne.
- Contraintes `CHECK` pour les invariants simples (note de révision dans l'intervalle attendu, niveau CECRL valide).

## Migrations

- Une migration par branche de fonctionnalité quand c'est possible, nommée en PascalCase par ce qu'elle fait : `AddContentModel`, `AddReviewCards`.
- **Ne jamais modifier une migration générée** déjà appliquée ailleurs. Si elle est fausse avant fusion : `dotnet ef migrations remove`, corriger le modèle, régénérer.
- Relire chaque migration générée : elle ne doit contenir que les changements attendus.
- Avant chaque PR : `dotnet ef migrations has-pending-model-changes` doit répondre « No changes ».
- Les données de référence (domaines et thèmes initiaux, paramètres par défaut) passent par un seed idempotent exécuté au démarrage, pas par `HasData`, sauf pour des valeurs vraiment fixes.

## Commandes

```bash
dotnet ef migrations add <Nom> --project EnglishBridgeBackend/src/EnglishBridge.Entities --startup-project EnglishBridgeBackend/src/EnglishBridge.Api
```

```bash
dotnet ef database update --project EnglishBridgeBackend/src/EnglishBridge.Entities --startup-project EnglishBridgeBackend/src/EnglishBridge.Api
```

```bash
dotnet ef migrations has-pending-model-changes --project EnglishBridgeBackend/src/EnglishBridge.Entities --startup-project EnglishBridgeBackend/src/EnglishBridge.Api
```

## Sauvegardes

En production : sauvegarde quotidienne (`pg_dump`) de la base et du dossier des images, avec une copie hors du serveur (détaillé dans la spec `mise-en-ligne`).
