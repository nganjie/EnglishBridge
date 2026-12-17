# Design — Modèle de contenu, administration et journal des actions

Date : 2026-12-17
Statut : Validée
Branche : `feature/contenu`
Plan : [`docs/plans/2026-12-17-contenu.md`](../plans/2026-12-17-contenu.md)

## Objectif

Stocker tout ce qu'on apprend — domaines, thèmes, éléments, exemples, mini-cours — avec les règles qui protègent ce contenu (pas de doublon dans un thème, statut « à vérifier » pour l'IA, journal de chaque écriture), et le gérer depuis un espace d'administration. C'est la base de toutes les fonctionnalités suivantes : serveur MCP, consultation, révision, tests.

**Le contenu pédagogique n'est pas saisi dans cette fonctionnalité.** Il sera produit par l'IA, à travers le serveur MCP (fonctionnalité `serveur-mcp`), en s'appuyant sur des ouvrages et sites de référence de la langue anglaise (grammaires et dictionnaires reconnus, référentiel CECRL). Ici, on livre la structure, les règles, l'API et les écrans qui permettent de recevoir ce contenu, de le vérifier et de le corriger.

Cahier des charges : « Organisation du contenu », « Explication des notions : mini-cours bilingues », « Enrichissement du contenu par l'IA » (règles), « Espace d'administration » (organisation, contenu, import, historique).

## État actuel

- `EnglishBridgeDataContext` existe, sans aucune entité ; `EntityBase` porte seulement l'identifiant.
- Aucune migration, aucun service métier hormis `HealthService`.
- Frontend : `AppModule`, `SharedModule` et une page provisoire d'état de l'API ; aucune route.
- Pas d'authentification : il n'y a pas encore d'utilisateur courant à inscrire dans le journal.

## Décisions

| # | Question | Décision | État |
| --- | --- | --- | --- |
| C1 | Unicité d'un élément | Un élément est unique **dans son thème** : index unique (`theme_id`, `normalized_english`, `type`) hors supprimés. Le même mot peut exister dans deux thèmes avec un sens différent (*bank* dans « Argent » et dans « Nature »). | validée |
| C2 | Utilisateur courant avant l'authentification | `ICurrentUserService` renvoie l'acteur `User` « propriétaire » (identifiant fixe) tant que l'authentification n'existe pas. Les endpoints `/api/admin/*` ne sont pas protégés : l'API ne tourne qu'en local jusqu'à la mise en ligne. | validée |
| C3 | Écrans d'administration | **Inclus** : organisation (domaines, thèmes), éléments, mini-cours avec aperçu, import, journal. La file de validation du contenu IA arrive avec `serveur-mcp`. | validée |
| C4 | Authentification | Faite avec la fonctionnalité `mise-en-ligne`. En attendant, le serveur MCP utilisera un jeton fixe en configuration, qui fera passer `ICurrentUserService` à l'acteur `Ai` (spec `serveur-mcp`). | validée |
| C5 | Source du contenu | Pas de support de cours : la valeur `Course` disparaît de `ContentSource`, qui devient `Manual`, `Ai`, `Immersion`. La source et le statut sont fixés par le service d'après l'acteur, jamais par l'appelant. | validée |
| C6 | Import JSON | Conservé comme outil générique : chargement en masse (par moi ou, plus tard, par l'IA via le MCP), avec rapport et import à blanc. | validée |
| C7 | Images | Hors périmètre (V2 du cahier des charges) : la table `media` n'est pas créée maintenant. | validée |
| C8 | Exercices et tests | Hors périmètre : modèle créé par la fonctionnalité `quiz-tests`. | validée |

## Périmètre

### A. Données

Toutes les entités héritent de `EntityBase` enrichie des colonnes d'audit (`created_at`, `updated_at`, `created_by`, `updated_by`, remplies dans `SaveChangesAsync`) ; les entités de **contenu** ont en plus `deleted_at` (suppression logique, filtre global) et un jeton de concurrence (`xmin` de PostgreSQL).

| Entité (table) | Champs principaux | Règles |
| --- | --- | --- |
| `Domain` (`domains`) | `Name`, `Position`, `IsActive` | Nom unique parmi les domaines non supprimés |
| `Theme` (`themes`) | `DomainId`, `Name`, `Description?`, `Position`, `IsActive` | Nom unique dans son domaine ; `Position` = ordre dans le domaine, qui donne l'ordre du parcours |
| `Item` (`items`) | `ThemeId`, `Level` (`CefrLevel`), `Type` (`ItemType`), `English`, `NormalizedEnglish`, `French`, `Phonetic?`, `HumanAudioUrl?`, `PronunciationCheckNeeded`, `Status` (`ContentStatus`), `Source` (`ContentSource`), `Notes?` | Index unique (`theme_id`, `normalized_english`, `type`) hors supprimés (C1) ; au moins un exemple |
| `Example` (`examples`) | `ItemId`, `English`, `French`, `Position` | Remplacés en bloc à chaque modification de l'élément |
| `Lesson` (`lessons`) | `ThemeId`, `Level`, `Title`, `SummaryEn`, `SummaryFr`, `ExplanationEn`, `ExplanationFr`, `Examples` (jsonb : `[{ english, french }]`), `Pitfalls` (jsonb : `[{ english, french }]`), `Status`, `Source` | Structure du mini-cours du cahier des charges ; titre unique par (thème, niveau) hors supprimés ; le mini-exercice de vérification arrive avec `quiz-tests` |
| `AuditLogEntry` (`audit_log`) | `OccurredAt`, `ActorType` (`User` / `Ai` / `System`), `ActorId?`, `EntityType`, `EntityId`, `Action` (`Created` / `Updated` / `Deleted`), `Before` (jsonb), `After` (jsonb) | Écrit automatiquement dans `SaveChangesAsync` pour toute entité de contenu, dans la même transaction ; jamais modifié ni supprimé |

Énumérations (projet `Models`, stockées en texte) : `CefrLevel` (`A1`…`C2`), `ItemType` (`Word`, `Expression`, `Chunk`, `GrammarRule`, `Dialogue`), `ContentStatus` (`PendingReview`, `Validated`, `Rejected`), `ContentSource` (`Manual`, `Ai`, `Immersion`), `ActorType`, `AuditAction`.

**Données initiales** (seed idempotent au démarrage de l'API, acteur `System`) : les 6 domaines et leurs thèmes du cahier des charges, dans l'ordre du parcours. Ce sont des structures vides : aucun élément ni mini-cours.

| Domaine | Thèmes |
| --- | --- |
| Fondamentaux | Alphabet ; Prononciation et sons de l'anglais ; Nombres et ordinaux ; Lecture de l'heure ; Jours, mois et saisons ; Couleurs |
| Vie quotidienne | Salutations ; Se présenter ; Famille et relations ; Maison ; Corps humain ; Matin, journée et soir ; Nourriture ; Vêtements ; Animaux ; Lieux et directions ; Outils numériques |
| Grammaire et conjugaison | Articles ; Pronoms ; Adjectifs ; Adverbes ; Prépositions ; Verbes modaux ; Présent ; Passé ; Futur ; Temps parfaits ; Comparatif et superlatif |
| Communication | Mener une conversation ; Poser des questions ; Donner son avis ; Raconter un événement ; Téléphoner ; Échanger au travail |
| Anglais professionnel | Informatique et développement ; Réunions ; E-mails professionnels ; Présentation de projet ; Entretien d'embauche |
| Faux amis et pièges | Mots trompeurs ; Tournures calquées sur le français ; Mes erreurs fréquentes |

Le seed ne s'exécute que si aucun domaine n'existe (supprimés compris) : il ne recrée donc jamais un domaine que j'ai renommé ou supprimé.

### B. Services (API)

| Service | Rôle |
| --- | --- |
| `TextNormalization` (extension pure dans `Entities/Extensions`) | Normalisation anti-doublon : minuscules, apostrophes typographiques unifiées, ponctuation retirée, espaces réduits. `"I’m looking forward to…"` → `"im looking forward to"` |
| `ICurrentUserService` | Acteur de la requête (C2) |
| `IDomainService` | Lister (avec thèmes et compteurs), créer, renommer, activer / désactiver, réordonner, supprimer (refusé si le domaine contient des thèmes) |
| `IThemeService` | Créer, renommer, décrire, déplacer vers un autre domaine (placé en dernier), activer / désactiver, réordonner dans un domaine, supprimer (refusé si le thème contient des éléments ou des mini-cours) |
| `IItemService` | Lister par thème, niveau, type, statut, texte (pagination) ; détail ; créer (refus `content.duplicate` avec l'élément existant) ; modifier ; supprimer (logique). Statut et source fixés d'après l'acteur |
| `ILessonService` | Lister par thème et niveau ; détail ; créer ; modifier ; supprimer (logique) |
| `IContentImportService` | Import d'un document JSON (format ci-dessous) en une transaction ; mode `dry_run` ; rapport : créés, ignorés (doublons), erreurs avec leur chemin |
| `IAuditLogService` | Consultation paginée et filtrée du journal |
| `IContentSeedService` | Données initiales : domaines et thèmes du tableau ci-dessus |

Règles de statut (C5) : acteur `User` → `Validated`, source `Manual` ; acteur `Ai` → `PendingReview`, source `Ai` (activé par `serveur-mcp`). Modifier un élément ne change ni sa source ni son statut dans cette fonctionnalité. Seul le contenu `Validated`, d'un thème et d'un domaine actifs, est visible côté apprenant.

### C. Contrôleurs

Côté apprenant (contenu validé uniquement) :

| Méthode | Route | Usage |
| --- | --- | --- |
| GET | `/api/domains` | Domaines actifs et leurs thèmes actifs, avec le nombre d'éléments validés par niveau |
| GET | `/api/themes/{id}/items?level=A1` | Éléments validés d'un thème à un niveau, avec leurs exemples |
| GET | `/api/themes/{id}/lessons?level=A1` | Mini-cours validés |

Administration (tous statuts) :

| Méthode | Route | Usage |
| --- | --- | --- |
| GET | `/api/admin/domains` | Arborescence complète (actifs et inactifs) avec compteurs |
| POST / PUT / DELETE | `/api/admin/domains[/{id}]` | Créer, modifier (nom, actif), supprimer |
| PUT | `/api/admin/domains/order` | Nouvel ordre des domaines (liste d'identifiants) |
| POST / PUT / DELETE | `/api/admin/themes[/{id}]` | Créer, modifier (nom, description, actif, `domain_id` pour déplacer), supprimer |
| PUT | `/api/admin/domains/{id}/themes/order` | Nouvel ordre des thèmes d'un domaine |
| GET | `/api/admin/items?theme_id=&level=&type=&status=&q=&offset=&limit=` | Liste paginée |
| GET / POST / PUT / DELETE | `/api/admin/items[/{id}]` | Détail, création, modification, suppression |
| GET | `/api/admin/lessons?theme_id=&level=` | Liste |
| GET / POST / PUT / DELETE | `/api/admin/lessons[/{id}]` | Détail, création, modification, suppression |
| POST | `/api/admin/import?dry_run=true` | Import JSON (corps de la requête) |
| GET | `/api/admin/audit-log?entity_type=&entity_id=&actor_type=&offset=&limit=` | Journal paginé |

Chaque modification envoie le jeton de concurrence (`version`) reçu à la lecture.

### D. Format d'import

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
              "level": "a1",
              "type": "word",
              "english": "mother",
              "french": "mère",
              "phonetic": "/ˈmʌðə/",
              "examples": [{ "english": "My mother is a teacher.", "french": "Ma mère est enseignante." }]
            }
          ],
          "lessons": [
            {
              "level": "a1",
              "title": "Possessive adjectives",
              "summary_en": "…", "summary_fr": "…",
              "explanation_en": "…", "explanation_fr": "…",
              "examples": [{ "english": "…", "french": "…" }],
              "pitfalls": [{ "english": "…", "french": "…" }]
            }
          ]
        }
      ]
    }
  ]
}
```

Domaines et thèmes sont retrouvés par leur nom (créés s'ils n'existent pas) ; un élément ou un mini-cours déjà présent est ignoré et signalé ; une erreur de validation annule tout l'import et le rapport indique le chemin de chaque erreur (`domains[0].themes[2].items[5].examples`).

### E. Frontend — espace d'administration

`AdminModule` chargé à la demande sur `/admin`, avec une mise en page à navigation latérale (Organisation, Éléments, Mini-cours, Import, Journal). Interface dense et utilitaire, selon la partie 2 de `FRONTEND.md`. L'application reçoit une barre de navigation minimale (lien « Administration ») ; la page d'accueil reste provisoire jusqu'à `consultation-audio`.

| Écran | Contenu |
| --- | --- |
| Organisation | Arborescence domaines → thèmes : ajouter, renommer (édition en place), activer / désactiver (interrupteur), réordonner (glisser-déposer CDK et boutons monter / descendre pour le clavier), déplacer un thème (menu « Déplacer vers »), supprimer (confirmation). Compteurs d'éléments et de mini-cours |
| Éléments | Tableau filtrable (thème, niveau, type, statut, recherche) et paginé ; formulaire de création / modification en panneau latéral (exemples ajoutables / supprimables, au moins un) ; doublon signalé avec lien vers l'élément existant |
| Mini-cours | Liste par thème et niveau ; éditeur en deux colonnes : formulaire et **aperçu** tel qu'il apparaîtra à l'apprenant (sur mobile : onglets Formulaire / Aperçu) |
| Import | Choix ou collage d'un fichier JSON → import à blanc → rapport (créés, ignorés, erreurs) → confirmer l'import |
| Journal | Tableau paginé filtrable (acteur, type d'entité) ; une ligne s'ouvre sur le détail avant / après, champ par champ |

Composants partagés créés dans `shared/ui` au besoin : bouton icône avec infobulle, boîte de confirmation, badge de statut, pagination.

## Cas limites et erreurs

| Cas | Comportement |
| --- | --- |
| Élément en double dans le thème (même texte normalisé et même type) | 409 `content.duplicate`, l'élément existant dans `data` ; ignoré et listé dans le rapport d'import |
| Élément sans exemple | 422 `content.example_required` |
| Supprimer un domaine ou un thème non vide | 422 `content.not_empty` |
| Nom de domaine, de thème ou titre de mini-cours déjà pris | 409 `content.name_taken` |
| Ressource absente ou supprimée | 404 `content.not_found` |
| Thème ou domaine cible inexistant | 422 `content.parent_not_found` |
| Ordre incomplet (liste qui ne contient pas exactement les identifiants attendus) | 422 `content.invalid_order` |
| Niveau, type ou champ obligatoire invalide | 400 `validation.invalid` avec le détail par champ |
| Import invalide | 400 `import.invalid`, rien n'est écrit, rapport des erreurs |
| Deux écritures concurrentes de la même ressource | 409 `content.concurrent_update` |

## Tests attendus

- Unitaires : normalisation (casse, apostrophes, ponctuation, espaces, accents conservés).
- Services sur base réelle : doublon refusé dans un thème et accepté dans un autre ; contrainte unique en base même si le service est contourné ; élément sans exemple refusé ; suppression logique invisible ; journal écrit pour création, modification, suppression avec avant / après et acteur ; colonnes d'audit remplies ; contenu non validé ou thème inactif invisible côté apprenant ; réordonnancement et déplacement ; suppression d'un parent non vide refusée ; concurrence détectée ; import complet, import à blanc (rien d'écrit), import rejoué sans doublon, import invalide sans écriture ; seed idempotent et respectueux d'un renommage.
- Contrôleurs : codes HTTP et format JSON des principaux endpoints.
- Frontend : services HTTP d'administration ; formulaire d'élément (au moins un exemple, erreurs serveur affichées) ; vérification visuelle des écrans à 360 et 1280 px.

## Non-objectifs

- Production du contenu pédagogique (fonctionnalité `serveur-mcp` et suivantes).
- File de validation et validation / rejet par lot du contenu IA (`serveur-mcp`).
- Authentification et rôles (`mise-en-ligne`).
- Images (C7), exercices et tests (C8), audio et prononciation (`consultation-audio`).
- Annulation d'une modification depuis le journal, export du contenu.

## Risques et limites connues

- Tant que l'authentification n'existe pas, toute écriture est attribuée au propriétaire et l'API ne doit pas être exposée hors du poste.
- Unicité par thème (C1) : un même mot peut être révisé plusieurs fois s'il apparaît dans plusieurs thèmes ; la fonctionnalité `revision-fsrs` pourra regrouper les cartes par texte normalisé si cela gêne.
- Fonctionnalité volumineuse : elle est réalisée en trois blocs (données et API, import et journal, écrans), chacun commité et poussé.
