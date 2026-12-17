# Design — Modèle de contenu, import du cours et journal des actions

Date : 2026-12-17
Statut : Brouillon (décisions C1 à C4 à valider)
Branche : `feature/contenu`
Plan : `docs/plans/2026-12-17-contenu.md` (à écrire après validation)

## Objectif

Stocker tout ce qu'on apprend — domaines, thèmes, éléments, exemples, mini-cours — avec les règles qui protègent ce contenu (pas de doublon, statut « à vérifier », journal de chaque écriture), et pouvoir charger le contenu initial de mon cours en un seul import. C'est la base de toutes les fonctionnalités suivantes : serveur MCP, consultation, révision, tests.

Cahier des charges : « Organisation du contenu », « Explication des notions : mini-cours bilingues », « Enrichissement du contenu par l'IA » (règles), « Espace d'administration » (organisation, contenu, import, historique).

## État actuel

- `EnglishBridgeDataContext` existe, sans aucune entité ; `EntityBase` porte seulement l'identifiant.
- Aucune migration, aucun service métier hormis `HealthService`.
- Pas d'authentification : il n'y a pas encore d'utilisateur courant à inscrire dans le journal.

## Décisions

| # | Question | Proposition | État |
| --- | --- | --- | --- |
| C1 | Unicité d'un élément | Comme le dossier technique : un seul élément par (texte anglais normalisé, type), **tous thèmes confondus**. Un mot à plusieurs sens (*orange*, *bank*) n'existe qu'une fois ; ses autres sens passent par ses exemples. | **à valider** |
| C2 | Utilisateur courant avant l'authentification | `ICurrentUserService` renvoie un acteur fixe `User` (« propriétaire ») tant que l'authentification n'existe pas ; les endpoints `/api/admin/*` ne sont pas encore protégés, ce qui ne pose pas de problème tant que l'API ne tourne qu'en local. L'authentification arrive juste avant le serveur MCP (voir C4). | **à valider** |
| C3 | Écrans d'administration | **Pas d'écran dans cette fonctionnalité** : API + import JSON uniquement. Les écrans d'administration (arborescence, édition, journal) font l'objet d'une fonctionnalité dédiée, après la consultation apprenant. Le contenu initial arrive par l'import. | **à valider** |
| C4 | Ordre de la feuille de route | Insérer `authentification` (comptes, rôles `Learner` / `Admin`, JWT, jetons IA révocables) entre `contenu` et `serveur-mcp` : le MCP a besoin de l'acteur `Ai` et d'un jeton révocable. | **à valider** |
| C5 | Images | Hors périmètre (prévues en V2 par le cahier des charges) : la table `media` n'est pas créée maintenant. | proposée |
| C6 | Exercices et tests | Hors périmètre : modèle créé par la fonctionnalité `quiz-tests`. | proposée |

## Périmètre

### A. Données

Toutes les entités héritent de `EntityBase` enrichie des colonnes d'audit (`created_at`, `updated_at`, `created_by`, `updated_by`) ; les entités de **contenu** ont en plus `deleted_at` (suppression logique, filtre global).

| Entité (table) | Champs principaux | Règles |
| --- | --- | --- |
| `Domain` (`domains`) | `Name`, `Position`, `IsActive` | Nom unique parmi les domaines non supprimés |
| `Theme` (`themes`) | `DomainId`, `Name`, `Description?`, `Position`, `IsActive` | Nom unique dans son domaine ; `Position` = ordre dans le domaine et dans le parcours |
| `Item` (`items`) | `ThemeId`, `Level` (`CefrLevel`), `Type` (`ItemType`), `English`, `NormalizedEnglish`, `French`, `Phonetic?`, `HumanAudioUrl?`, `PronunciationCheckNeeded`, `Status` (`ContentStatus`), `Source` (`ContentSource`), `Notes?` | Index unique (`normalized_english`, `type`) hors supprimés (C1) |
| `Example` (`examples`) | `ItemId`, `English`, `French`, `Position` | Au moins un exemple par élément (règle du cahier des charges, vérifiée à la création) |
| `Lesson` (`lessons`) | `ThemeId`, `Level`, `Title`, `SummaryEn`, `SummaryFr`, `ExplanationEn`, `ExplanationFr`, `Examples` (jsonb : `[{ en, fr }]`), `Pitfalls` (jsonb : `[{ en, fr }]`), `Status`, `Source` | Structure du mini-cours du cahier des charges ; le mini-exercice de vérification arrive avec `quiz-tests` |
| `AuditLogEntry` (`audit_log`) | `OccurredAt`, `ActorType` (`User` / `Ai` / `System`), `ActorId?`, `EntityType`, `EntityId`, `Action` (`Created` / `Updated` / `Deleted`), `Before` (jsonb), `After` (jsonb) | Écrit automatiquement dans `SaveChangesAsync` pour toute entité de contenu ; jamais modifié ni supprimé |

Énumérations (projet `Models`, stockées en texte) : `CefrLevel` (A1…C2), `ItemType` (`Word`, `Expression`, `Chunk`, `GrammarRule`, `Dialogue`), `ContentStatus` (`PendingReview`, `Validated`, `Rejected`), `ContentSource` (`Course`, `Ai`, `Immersion`, `Manual`), `ActorType`.

**Données initiales** (seed idempotent) : les 6 domaines et leurs thèmes du cahier des charges, dans l'ordre du parcours.

### B. Services

| Service | Rôle |
| --- | --- |
| `ITextNormalizer` (extension pure dans `Entities/Extensions`) | Normalisation anti-doublon : minuscules, apostrophes typographiques unifiées, ponctuation retirée, espaces réduits. `"I'm looking forward to…"` → `"im looking forward to"` |
| `IDomainService` | Lister (avec thèmes), créer, renommer, réordonner, désactiver, supprimer (refusé si le domaine contient des thèmes) |
| `IThemeService` | Lister, créer, renommer, déplacer vers un autre domaine, réordonner, désactiver, supprimer (refusé si le thème contient des éléments ou mini-cours) |
| `IItemService` | Lister par thème et niveau, rechercher, créer (refus `content.duplicate` en 409 avec l'élément existant), modifier, supprimer (logique) ; statut et source fixés par le service, jamais par l'appelant |
| `ILessonService` | Lister par thème et niveau, créer, modifier, supprimer (logique) |
| `IContentImportService` | Import d'un fichier JSON (format ci-dessous) en une transaction ; mode `dry_run` ; rapport : créés, ignorés (doublons), erreurs par ligne |
| `IAuditLogService` | Consultation paginée et filtrée du journal |
| `ICurrentUserService` | Acteur de la requête (C2) |

Règles de statut : contenu créé par moi (admin ou import) → `Validated`, source `Manual` ou `Course` ; contenu créé par l'IA (fonctionnalité `serveur-mcp`) → `PendingReview`, source `Ai`. Seul le contenu `Validated` est visible côté apprenant.

### C. Contrôleurs

| Méthode | Route | Usage |
| --- | --- | --- |
| GET | `/api/domains` | Domaines actifs et leurs thèmes actifs, avec le nombre d'éléments validés par niveau |
| GET | `/api/themes/{id}/items?level=A1` | Éléments validés d'un thème à un niveau, avec leurs exemples |
| GET | `/api/themes/{id}/lessons?level=A1` | Mini-cours validés |
| GET | `/api/items/search?q=…` | Recherche d'un élément (texte anglais ou français) |
| POST / PUT / DELETE | `/api/admin/domains[/{id}]`, `PUT /api/admin/domains/order` | Gestion des domaines |
| POST / PUT / DELETE | `/api/admin/themes[/{id}]`, `PUT /api/admin/domains/{id}/themes/order` | Gestion des thèmes (déplacement = PUT avec un autre `domain_id`) |
| GET / POST / PUT / DELETE | `/api/admin/items[/{id}]` | Gestion des éléments, tous statuts |
| GET / POST / PUT / DELETE | `/api/admin/lessons[/{id}]` | Gestion des mini-cours, tous statuts |
| POST | `/api/admin/import?dry_run=true` | Import JSON |
| GET | `/api/admin/audit-log?entity_type=&entity_id=&actor_type=` | Journal paginé |

### D. Format d'import

Un fichier JSON versionné dans `content/` (par exemple `content/cours-a1-a2.json`) :

```json
{
  "domains": [
    {
      "name": "Vie quotidienne",
      "themes": [
        {
          "name": "Famille et relations",
          "items": [
            {
              "level": "A1",
              "type": "word",
              "english": "mother",
              "french": "mère",
              "phonetic": "/ˈmʌðə/",
              "examples": [{ "english": "My mother is a teacher.", "french": "Ma mère est enseignante." }]
            }
          ],
          "lessons": [
            {
              "level": "A1",
              "title": "Possessive adjectives",
              "summary_en": "…", "summary_fr": "…",
              "explanation_en": "…", "explanation_fr": "…",
              "examples": [{ "en": "…", "fr": "…" }],
              "pitfalls": [{ "en": "…", "fr": "…" }]
            }
          ]
        }
      ]
    }
  ]
}
```

Domaines et thèmes sont retrouvés par leur nom (créés s'ils n'existent pas) ; un élément déjà présent est ignoré et signalé ; une erreur de format annule tout l'import.

## Cas limites et erreurs

| Cas | Comportement |
| --- | --- |
| Élément en double (même texte normalisé et même type) | 409 `content.duplicate`, l'élément existant dans `data` ; ignoré et listé dans le rapport d'import |
| Élément sans exemple | 422 `content.example_required` |
| Supprimer un domaine ou un thème non vide | 422 `content.not_empty` |
| Nom de domaine ou de thème déjà pris | 409 `content.name_taken` |
| Niveau, type ou statut inconnu | 400 (validation de forme) |
| Import avec une erreur de format | 400, rien n'est écrit, rapport des lignes en erreur |
| Deux écritures concurrentes du même élément | 409 `content.concurrent_update` (jeton de concurrence `xmin` de PostgreSQL) |

## Tests attendus

- Unitaires : normalisation (casse, apostrophes, ponctuation, espaces).
- Services sur base réelle : doublon refusé et renvoyé ; contrainte unique en base même si le service est contourné ; un élément sans exemple refusé ; suppression logique invisible côté apprenant ; journal écrit pour création, modification, suppression avec avant / après ; contenu non validé invisible côté apprenant ; import complet, import à blanc, import rejoué sans doublon ; seed idempotent.
- Contrôleurs : codes HTTP et format JSON des principaux endpoints.

## Non-objectifs

- Écrans d'administration (C3), images (C5), exercices et tests (C6).
- Authentification (C2, C4) et file de validation du contenu IA (fonctionnalité `serveur-mcp`).
- Annulation d'une modification depuis le journal (fonctionnalité d'administration).
- Export du contenu et de la progression.

## Risques et limites connues

- Unicité globale (C1) : un mot polysémique n'a qu'une fiche.
- Tant que l'authentification n'existe pas, toute écriture est attribuée au propriétaire, et l'API ne doit pas être exposée hors du poste.
- **Le contenu de mon support de cours n'est pas encore disponible au format JSON** : l'import est livré et testé avec un échantillon ; la conversion du vrai support est un bloc à part, dès que le fichier (PDF, Word…) est fourni.
