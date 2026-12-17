# Design — Serveur MCP et file de validation

Date : 2026-12-17
Statut : Implémentée
Branche : `feature/serveur-mcp`
Plan : [`docs/plans/2026-12-17-serveur-mcp.md`](../plans/2026-12-17-serveur-mcp.md)

## Objectif

Permettre à **n'importe quel assistant IA compatible MCP** (Claude, ChatGPT, Cursor, Copilot…) de gérer le contenu de la plateforme : consulter ce qui existe, organiser les domaines et les thèmes, ajouter, corriger et supprimer des éléments (mots, expressions, blocs de phrases, avec phonétique et exemples) et des mini-cours, en s'appuyant sur des ouvrages et sites de référence de la langue anglaise. Ce que l'IA ajoute ou modifie arrive « à vérifier » : je le valide ou le rejette dans une **file de validation**, et un contenu n'est visible côté apprenant qu'une fois validé.

Cahier des charges : « Enrichissement du contenu par l'IA », « Espace d'administration » (file de validation). Dossier technique : « Serveur MCP ».

## État actuel

- `EnglishBridge.Mcp` est un squelette (`Program.cs` avec un hôte vide), qui ne référence que `Models`.
- L'API applique déjà la règle de l'IA à la création : `ContentAuthorship` donne le statut `PendingReview` et la source `Ai` quand l'acteur courant est `Ai`, et le journal enregistre l'acteur. Mais `CurrentUserService` ne renvoie jamais `Ai` : aucun appelant ne peut encore se présenter comme l'IA.
- `ContentStatus` a déjà les trois valeurs `PendingReview`, `Validated`, `Rejected`. Les endpoints apprenant ne montrent que le contenu `Validated`.
- Les endpoints `/api/admin/*` ne sont pas protégés (décision C2 de la spec `contenu`) ; il n'y a pas d'écran pour traiter le contenu « à vérifier ».

## Décisions

| # | Question | Décision | État |
| --- | --- | --- | --- |
| M1 | Clients et transport | **N'importe quelle IA compatible MCP doit pouvoir se connecter.** Le serveur, construit avec le SDK officiel C# (`ModelContextProtocol.AspNetCore`), expose les deux transports standard du protocole : **HTTP « streamable »** sur `/mcp` (clients distants : Claude, ChatGPT, Claude Code, Cursor, MCP Inspector…) et **stdio** (option `--stdio`, pour les clients de bureau qui lancent le serveur eux-mêmes). Les outils sont les mêmes dans les deux modes. | validée |
| M2 | Authentification serveur MCP → API | Un **jeton secret partagé**, lu en configuration des deux côtés (`Ai:Token` dans l'API, `Api:Token` dans le serveur MCP), jamais dans le dépôt. Le serveur MCP l'envoie en `Authorization: Bearer`. L'API le compare en temps constant ; s'il correspond, l'acteur courant est `Ai`. Un jeton présent mais faux est refusé (401). Les jetons révocables gérés à l'écran (« Accès IA ») viennent avec l'authentification (`mise-en-ligne`). | validée |
| M3 | Authentification IA → serveur MCP | **Obligatoire.** En HTTP, chaque requête porte `Authorization: Bearer <jeton d'accès>` ; le jeton est lu en configuration (`Mcp:AccessToken`), comparé en temps constant ; sans jeton ou avec un jeton faux : 401 avec l'en-tête `WWW-Authenticate: Bearer`. Si `Mcp:AccessToken` n'est pas configuré, le serveur refuse de démarrer en mode HTTP. En stdio, le client lance lui-même le processus sur la machine : pas de jeton d'accès (le jeton vers l'API reste exigé). OAuth 2.1, exigé par certains clients web (connecteurs personnalisés de claude.ai, ChatGPT), est ajouté avec `mise-en-ligne`, en même temps que HTTPS. | validée |
| M4 | Endpoints utilisés par le MCP | Un contrôleur dédié **`/api/ai/*`**, réservé à l'acteur `Ai` (403 pour tout autre). Les endpoints `/api/admin/*` refusent l'acteur `Ai` (403). Ces routes réutilisent les services existants (`IDomainService`, `IThemeService`, `IItemService`, `ILessonService`, `IContentImportService`) : aucune règle dupliquée. | validée |
| M5 | Thèmes et domaines | L'IA crée, renomme, déplace, réordonne, **active et désactive** elle-même les domaines et les thèmes. Un thème n'a pas de statut : il est visible côté apprenant dès qu'il est actif, mais n'y montre que le contenu validé. | validée |
| M6 | Rejet | Un contenu rejeté passe au statut **`Rejected`** et reste en base (masqué partout sauf dans la file, filtre « Rejetés »). Il continue d'occuper sa place dans l'index anti-doublon : si l'IA le propose à nouveau, elle reçoit le doublon **avec son statut « rejeté »**. Je peux le supprimer pour libérer la place. | validée |
| M7 | Périmètre des outils | Contenu uniquement dans cette fonctionnalité. Les outils d'exercices, de progression, de conversation et d'immersion arriveront avec leurs fonctionnalités respectives. | validée |
| M8 | Droits de l'IA | **L'IA peut tout faire sur le contenu** : créer, modifier, supprimer, réordonner, importer, sur les domaines, thèmes, éléments et mini-cours, quel que soit leur statut. Deux garde-fous restent appliqués par l'API (voir M9 et M10). | validée |
| M9 | Modification par l'IA d'un contenu | Un élément ou un mini-cours **modifié par l'IA repasse « à vérifier »**, comme un ajout : la règle « tout contenu de l'IA est vérifié » du cahier des charges s'applique aussi aux corrections. Une modification par moi ne change pas le statut. La suppression par l'IA est une suppression logique, inscrite au journal avec l'état d'avant. | proposée (interprétation de M8) |
| M10 | Validation | **Valider ou rejeter reste réservé au propriétaire** (file de validation). Si l'IA pouvait valider son propre contenu, la file de validation n'aurait plus d'effet. | proposée (interprétation de M8) |

## Périmètre

### A. Données

Aucune nouvelle table, aucune migration : `status` existe déjà sur `items` et `lessons`, `is_active` sur `domains` et `themes`, et le journal enregistre l'acteur `Ai`.

### B. Services (API)

| Service | Responsabilité |
| --- | --- |
| `CurrentUserService` (modifié) | Lit l'en-tête `Authorization`. Jeton égal à `Ai:Token` (comparaison en temps constant) → acteur `Ai`, identifiant `null`. Pas d'en-tête → propriétaire (comme aujourd'hui, C2). Jeton présent et différent → l'appel est refusé avant d'atteindre un contrôleur (401 `auth.invalid_token`). Si `Ai:Token` n'est pas configuré, aucun appel ne peut être celui de l'IA. |
| `IItemService`, `ILessonService` (modifiés) | `UpdateAsync` par l'acteur `Ai` → statut `PendingReview` (M9). Recherche d'éléments par texte (anglais normalisé ou français), tous thèmes. |
| `IAiContentService` (nouveau) | Vues destinées à l'IA, qui voit **tous les statuts** (pour ne pas reproposer ce qui attend ou a été rejeté) : catalogue avec compteurs par niveau et par statut ; contenu d'un thème à un niveau. Ajout d'éléments **par lot** (50 au plus) : chaque élément passe par `IItemService.CreateAsync` ; le rapport donne, élément par élément, « créé », « doublon » (avec l'élément existant et son statut) ou « invalide » (avec les champs en erreur). Un lot n'est pas tout ou rien. |
| `IReviewService` (nouveau) | File de validation : liste paginée du contenu `PendingReview` (ou `Rejected`), éléments et mini-cours, filtrable par thème, niveau, type ; **valider** et **rejeter** une sélection (identifiant + version de chaque ligne, contrôle de concurrence) ; chaque changement de statut est journalisé. Une ligne déjà dans le statut demandé est refusée sans bloquer les autres. |

### C. Contrôleurs

**IA** (`AiController`, préfixe `/api/ai`, acteur `Ai` exigé) :

| Méthode | Route | Corps / réponse |
| --- | --- | --- |
| GET | `/catalog` | Domaines → thèmes (actifs ou non), compteurs par niveau et statut |
| GET | `/themes/{id}/content?level=` | Éléments et mini-cours du thème (tous statuts), avec statut |
| GET | `/items/search?q=&theme_id=` | 20 résultats au plus, avec thème et statut |
| POST, PUT, DELETE | `/domains`, `/domains/{id}` ; PUT `/domains/order` | Comme l'administration |
| POST, PUT, DELETE | `/themes`, `/themes/{id}` ; PUT `/domains/{id}/themes/order` | Comme l'administration (activation et déplacement inclus) |
| POST | `/themes/{id}/items` | `{ level, items: [...] }` → rapport par élément |
| PUT, DELETE | `/items/{id}` | Modifier (repasse « à vérifier »), supprimer |
| POST, PUT, DELETE | `/lessons`, `/lessons/{id}` | Créer, modifier (repasse « à vérifier »), supprimer |
| POST | `/import?dry_run=` | Import JSON (même format que l'administration) |

**Administration** (`AdminReviewController`, refusé à l'acteur `Ai`) :

| Méthode | Route | Corps / réponse |
| --- | --- | --- |
| GET | `/api/admin/review?status=&kind=&theme_id=&level=&type=&offset=&limit=` | Liste paginée (éléments et mini-cours), `status` = `pending_review` par défaut |
| GET | `/api/admin/review/count` | Nombre de contenus en attente (badge de navigation) |
| POST | `/api/admin/review/validate` | `{ items: [{id, version}], lessons: [{id, version}] }` → rapport par ligne |
| POST | `/api/admin/review/reject` | Même corps → rapport par ligne |

Deux filtres d'autorisation dans `Extensions/` (`[AiOnly]`, `[OwnerOnly]`) appliquent la règle d'acteur : `[AiOnly]` sur `AiController`, `[OwnerOnly]` sur tous les `Admin*Controller`.

### D. Serveur MCP (`EnglishBridge.Mcp`)

```
EnglishBridge.Mcp/
├── Program.cs              mode HTTP (par défaut, /mcp, jeton d'accès exigé) ou --stdio
├── Extensions/             câblage : enregistrement des outils et du client, vérification du jeton d'accès
├── Tools/                  CatalogTools.cs, OrganisationTools.cs, ItemTools.cs, LessonTools.cs, ImportTools.cs
└── Services/               IEnglishBridgeApiClient + implémentation (HttpClient typé, jeton Bearer vers l'API)
```

| Outil | Ce qu'il fait |
| --- | --- |
| `get_catalog` | Domaines et thèmes (identifiant, actif), compteurs par niveau et statut |
| `get_theme_content` | Éléments et mini-cours existants d'un thème, avec statut |
| `search_items` | Éléments correspondant à un texte, tous thèmes |
| `create_domain`, `update_domain`, `delete_domain`, `reorder_domains` | Domaines (renommer, activer) |
| `create_theme`, `update_theme`, `delete_theme`, `reorder_themes` | Thèmes (renommer, décrire, activer, déplacer) |
| `add_items` | Ajout par lot ; rapport par élément : créé, doublon (existant + statut), invalide (champs) |
| `update_item`, `delete_item` | Corriger ou supprimer un élément |
| `add_lesson`, `update_lesson`, `delete_lesson` | Mini-cours |
| `import_content` | Import JSON, avec import à blanc |

- Les **descriptions des outils** (en anglais) guident l'IA : vérifier l'existant avant d'ajouter, un niveau CECRL par lot, au moins un exemple par élément, phonétique API entre barres obliques, contenu fondé sur des références reconnues (grammaires et dictionnaires de référence, référentiel CECRL). Les outils de suppression sont annotés « destructifs » (`Destructive = true`), pour que le client demande confirmation. Les descriptions ne contiennent aucune règle que l'API n'applique pas déjà.
- Une erreur de l'API est renvoyée à l'IA comme résultat d'outil en erreur, avec le code et le message (`content.duplicate`, `validation.invalid` + champs), pour qu'elle puisse corriger.
- Aucune règle métier dans le serveur MCP : il traduit des appels.

### E. Frontend — file de validation

Nouvel écran `/admin/review`, « À valider », en tête de la navigation de l'administration, avec le nombre de contenus en attente.

- Filtres : statut (segmenté « À vérifier » / « Rejetés »), type de contenu (éléments / mini-cours), thème, niveau.
- Tableau dense : case à cocher, anglais, français, type, niveau, thème, date. Un mini-cours affiche son titre et s'ouvre en aperçu (composant `lesson-preview`).
- Actions par ligne (icônes avec infobulle) : valider, modifier (formulaire existant, puis retour à la file), rejeter.
- Actions par lot sur la sélection : « Valider la sélection », « Rejeter la sélection » (confirmation). Le rapport signale les lignes refusées (modifiées entre-temps).
- Le journal affiche déjà l'acteur « IA » : rien à changer.

## Cas limites et erreurs

| Cas | Comportement |
| --- | --- |
| Client sans jeton d'accès (MCP en HTTP) | 401 + `WWW-Authenticate: Bearer` |
| Serveur MCP lancé en HTTP sans `Mcp:AccessToken` | Refus de démarrer, message explicite |
| Jeton vers l'API présent mais faux | 401 `auth.invalid_token`, aucun traitement |
| `Ai:Token` absent de la configuration de l'API | Aucun appel n'est celui de l'IA ; `/api/ai/*` répond 403 |
| L'IA appelle `/api/admin/*` | 403 `auth.forbidden` |
| Lot de plus de 50 éléments | 400 `validation.invalid` (`items` : `too_long`), rien n'est créé |
| Doublon dans le lot lui-même | Le premier est créé, le second est signalé « doublon » |
| Doublon d'un élément rejeté | « doublon » avec `status: rejected` |
| Thème cible inexistant ou supprimé | 404 `content.not_found` |
| L'IA modifie un élément validé | Modifié et repasse « à vérifier » : il disparaît du côté apprenant jusqu'à validation |
| Valider une ligne modifiée entre-temps | Ligne refusée `content.concurrent_update`, les autres sont traitées |
| Valider un contenu déjà validé | Ligne refusée `content.invalid_status` (nouveau code) |
| API injoignable depuis le MCP | Résultat d'outil en erreur « API indisponible », sans détail technique |

## Tests attendus

- Services (base réelle) : acteur `Ai` → élément `PendingReview` / `Ai` ; modification par l'IA → `PendingReview` ; modification par moi → statut inchangé ; lot avec créé + doublon + invalide ; doublon interne au lot ; validation et rejet par lot avec une ligne en conflit ; journal des changements de statut.
- API / intégration : jeton valide → acteur `Ai` ; jeton faux → 401 ; IA sur `/api/admin/*` → 403 ; propriétaire sur `/api/ai/*` → 403 ; contenu IA invisible côté apprenant puis visible après validation.
- Serveur MCP : client API testé contre un `HttpMessageHandler` simulé (en-tête Bearer, traduction des erreurs) ; jeton d'accès HTTP (absent, faux, correct) ; liste des outils exposés ; un appel d'outil de bout en bout.
- Frontend : file de validation (sélection, actions par lot, rapport d'erreurs).

## Non-objectifs

- Outils d'exercices, de progression, de conversation, d'immersion et d'images (fonctionnalités suivantes).
- Comptes, rôles, jetons révocables, HTTPS, OAuth 2.1 (`mise-en-ligne`).
- Validation du contenu par l'IA (M10).
- Génération de contenu par la plateforme elle-même : c'est l'IA connectée au serveur MCP qui produit le contenu.

## Risques et limites connues

- **Tant que l'API n'a pas d'authentification, elle ne doit tourner qu'en local** : le jeton vers l'API ne protège que l'identité « IA », pas l'accès à l'administration. Le serveur MCP, lui, est protégé par son jeton d'accès.
- **Les connecteurs web de claude.ai et de ChatGPT exigent OAuth et HTTPS** : en attendant `mise-en-ligne`, on se connecte avec les clients qui acceptent un jeton Bearer (Claude Code, Claude Desktop via stdio, Cursor, MCP Inspector…).
- L'IA peut supprimer du contenu validé (M8) : la suppression est logique et l'état d'avant reste dans le journal ; une restauration depuis le journal pourra être ajoutée si le besoin apparaît.
- Le SDK MCP C# évolue vite (version 2.x) : la version est épinglée dans `Directory.Packages.props`.
