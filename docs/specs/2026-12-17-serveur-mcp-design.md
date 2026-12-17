# Design — Serveur MCP et file de validation

Date : 2026-12-17
Statut : Brouillon (décisions M1 à M8 à valider)
Branche : `feature/serveur-mcp`
Plan : `docs/plans/2026-12-17-serveur-mcp.md` (à écrire après validation)

## Objectif

Permettre à Claude d'**enrichir la plateforme** : consulter ce qui existe déjà, puis ajouter des thèmes, des éléments (mots, expressions, blocs de phrases, avec phonétique et exemples) et des mini-cours, en s'appuyant sur des ouvrages et sites de référence de la langue anglaise. Tout ce que l'IA ajoute arrive « à vérifier » : je le valide, le corrige ou le rejette dans une **file de validation**, et rien n'est visible côté apprenant avant ma validation.

Cahier des charges : « Enrichissement du contenu par l'IA », « Espace d'administration » (file de validation). Dossier technique : « Serveur MCP ».

## État actuel

- `EnglishBridge.Mcp` est un squelette (`Program.cs` avec un hôte vide), qui ne référence que `Models`.
- L'API applique déjà les règles de l'IA : `ContentAuthorship` donne le statut `PendingReview` et la source `Ai` quand l'acteur courant est `Ai`, et le journal enregistre l'acteur. Mais `CurrentUserService` ne renvoie jamais `Ai` : aucun appelant ne peut encore se présenter comme l'IA.
- `ContentStatus` a déjà les trois valeurs `PendingReview`, `Validated`, `Rejected`. Les endpoints apprenant ne montrent que le contenu `Validated`.
- Les endpoints `/api/admin/*` ne sont pas protégés (décision C2 de la spec `contenu`) ; il n'y a pas d'écran pour traiter le contenu « à vérifier ».

## Décisions

| # | Question | Proposition | État |
| --- | --- | --- | --- |
| M1 | Transport MCP | **HTTP « streamable »** avec le SDK officiel C# (`ModelContextProtocol.AspNetCore`) : le serveur MCP devient une petite application ASP.NET Core, le second conteneur prévu sur le VPS. En local, on le branche à Claude Code (`claude mcp add --transport http`) ou à MCP Inspector. Pas de transport stdio. | à valider |
| M2 | Authentification MCP → API | Un **jeton secret partagé**, lu en configuration des deux côtés (`Ai:Token` dans l'API, `Api:Token` dans le serveur MCP), jamais dans le dépôt. Le serveur MCP l'envoie en `Authorization: Bearer`. L'API le compare en temps constant ; s'il correspond, l'acteur courant est `Ai`. Jeton absent ou faux : l'appel reste celui du propriétaire en local (C2), mais un jeton présent et faux est refusé (401). Les jetons révocables gérés à l'écran (« Accès IA ») viennent avec l'authentification (`mise-en-ligne`). | à valider |
| M3 | Authentification Claude → serveur MCP | Aucune pour l'instant : le serveur MCP n'écoute que sur `localhost` tant que la plateforme n'est pas en ligne. OAuth ou jeton, selon ce qu'exige Claude, avec `mise-en-ligne`. | à valider |
| M4 | Endpoints utilisés par le MCP | Un contrôleur dédié **`/api/ai/*`**, réservé à l'acteur `Ai` (403 pour tout autre). Les endpoints `/api/admin/*` refusent l'acteur `Ai` (403), conformément à ARCHITECTURE.md. Ce contrôleur réutilise les services existants (`IItemService`, `ILessonService`, `IThemeService`…) : aucune règle dupliquée. | à valider |
| M5 | Thème créé par l'IA | Créé **inactif** : il n'apparaît pas côté apprenant tant que je ne l'ai pas activé dans l'écran Organisation. Un thème n'a pas de statut propre ; l'activation sert de validation. | à valider |
| M6 | Rejet | Un contenu rejeté passe au statut **`Rejected`** et reste en base (masqué partout sauf dans la file, filtre « Rejetés »). Il continue d'occuper sa place dans l'index anti-doublon : si l'IA propose à nouveau le même mot, elle reçoit le doublon **avec son statut « rejeté »** et sait qu'il ne faut pas insister. Je peux le supprimer pour libérer la place. | à valider |
| M7 | Outils de la V1 | Contenu uniquement : `get_catalog`, `get_theme_content`, `search_items`, `create_theme`, `add_items`, `add_lesson`. Les outils d'exercices, de progression, de conversation et d'immersion arriveront avec leurs fonctionnalités respectives (chacune ajoutera ses outils). | à valider |
| M8 | Modification par l'IA | L'IA **ne modifie ni ne supprime rien** dans la V1 : elle ajoute seulement. Les corrections passent par moi, dans la file de validation. | à valider |

## Périmètre

### A. Données

Aucune nouvelle table, aucune migration : `status` existe déjà sur `items` et `lessons`, `is_active` sur `themes`, et le journal enregistre l'acteur `Ai`.

### B. Services (API)

| Service | Responsabilité |
| --- | --- |
| `CurrentUserService` (modifié) | Lit l'en-tête `Authorization`. Jeton égal à `Ai:Token` (comparaison en temps constant) → acteur `Ai`, identifiant `null`. Pas d'en-tête → propriétaire (comme aujourd'hui). Jeton présent et différent → l'appel est refusé avant d'atteindre un contrôleur (401 `auth.invalid_token`). Si `Ai:Token` n'est pas configuré, aucun appel ne peut être celui de l'IA. |
| `IThemeService` (modifié) | `CreateAsync` crée le thème inactif quand l'acteur est `Ai` (M5). |
| `IAiContentService` (nouveau) | Vues destinées à l'IA, qui voit **tous les statuts** (pour ne pas reproposer ce qui attend ou a été rejeté) : catalogue avec compteurs par niveau et par statut ; contenu d'un thème à un niveau ; recherche d'éléments par texte (anglais normalisé ou français), tous thèmes, avec thème et statut. Ajout d'éléments **par lot** (50 au plus) : chaque élément passe par `IItemService.CreateAsync` ; le rapport donne, élément par élément, « créé », « doublon » (avec l'élément existant et son statut) ou « invalide » (avec les champs en erreur). Un lot n'est pas tout ou rien. |
| `IReviewService` (nouveau) | File de validation : liste paginée du contenu `PendingReview` (ou `Rejected`), éléments et mini-cours, filtrable par thème, niveau, type ; **valider** et **rejeter** une sélection (identifiant + version de chaque ligne, contrôle de concurrence) ; chaque changement de statut est journalisé (`Update`, avant / après). Valider un contenu déjà validé ou rejeté est refusé pour cette ligne, sans bloquer les autres. |

L'édition d'un contenu « à vérifier » réutilise les formulaires existants (`PUT /api/admin/items/{id}`, `PUT /api/admin/lessons/{id}`) : modifier ne change pas le statut, je valide ensuite.

### C. Contrôleurs

**IA** (`AiController`, acteur `Ai` exigé) :

| Méthode | Route | Corps / réponse |
| --- | --- | --- |
| GET | `/api/ai/catalog` | Domaines → thèmes (actifs ou non), compteurs par niveau et statut |
| GET | `/api/ai/themes/{id}/content?level=` | Éléments et mini-cours du thème (tous statuts), avec statut |
| GET | `/api/ai/items/search?q=&theme_id=` | 20 résultats au plus, avec thème et statut |
| POST | `/api/ai/themes` | `{ domain_id, name, description }` → thème créé inactif |
| POST | `/api/ai/themes/{id}/items` | `{ level, items: [...] }` → rapport par élément |
| POST | `/api/ai/themes/{id}/lessons` | Mini-cours → créé « à vérifier » |

**Administration** (`AdminReviewController`, refusé à l'acteur `Ai`) :

| Méthode | Route | Corps / réponse |
| --- | --- | --- |
| GET | `/api/admin/review?status=&kind=&theme_id=&level=&type=&offset=&limit=` | Liste paginée (éléments et mini-cours), `status` = `pending_review` par défaut |
| POST | `/api/admin/review/validate` | `{ items: [{id, version}], lessons: [{id, version}] }` → rapport par ligne |
| POST | `/api/admin/review/reject` | Même corps → rapport par ligne |

Un filtre d'autorisation dans `Extensions/` (`AiOnlyAttribute`, `NotAiAttribute`) applique la règle d'acteur sur ces contrôleurs et sur tous les `Admin*Controller`.

### D. Serveur MCP (`EnglishBridge.Mcp`)

```
EnglishBridge.Mcp/
├── Program.cs           hôte ASP.NET Core, MapMcp() sur /mcp, écoute localhost
├── Tools/ContentTools.cs les six outils (attributs [McpServerTool], descriptions en anglais)
└── Services/            IEnglishBridgeApiClient + implémentation (HttpClient typé, jeton Bearer)
```

| Outil | Paramètres | Ce qu'il renvoie |
| --- | --- | --- |
| `get_catalog` | — | Domaines, thèmes (identifiant, actif), compteurs par niveau et statut |
| `get_theme_content` | `theme_id`, `level?` | Éléments et mini-cours existants, avec statut |
| `search_items` | `query`, `theme_id?` | Éléments correspondants, tous thèmes |
| `create_theme` | `domain_id`, `name`, `description?` | Le thème créé (inactif) |
| `add_items` | `theme_id`, `level`, `items[]` (english, french, type, phonetic?, examples[], notes?) | Rapport par élément : créé, doublon (existant + statut), invalide (champs) |
| `add_lesson` | `theme_id`, `level`, titre, résumés, explications, exemples, pièges | Le mini-cours créé |

- Les **descriptions des outils** guident l'IA : vérifier l'existant avant d'ajouter, un niveau CECRL par lot, au moins un exemple par élément, phonétique API entre barres obliques, contenu fondé sur des références reconnues (grammaires et dictionnaires de référence, référentiel CECRL). Elles ne contiennent aucune règle que l'API n'applique pas déjà.
- Une erreur de l'API est renvoyée à l'IA comme résultat d'outil en erreur, avec le code et le message (`content.duplicate`, `validation.invalid` + champs), pour qu'elle puisse corriger.
- Aucune règle métier dans le serveur MCP : il traduit des appels.

### E. Frontend — file de validation

Nouvel écran `/admin/review`, « À valider », dans la navigation de l'administration, avec le nombre d'éléments en attente.

- Filtres : statut (segmenté « À vérifier » / « Rejetés »), type de contenu (éléments / mini-cours), thème, niveau.
- Tableau dense : case à cocher, anglais, français, type, niveau, thème, date d'ajout. Un mini-cours affiche son titre et s'ouvre en aperçu (composant `lesson-preview`).
- Actions par ligne (icônes avec infobulle) : valider, modifier (ouvre le formulaire existant, puis revient à la file), rejeter.
- Actions par lot sur la sélection : « Valider la sélection », « Rejeter la sélection » (confirmation). Le rapport signale les lignes refusées (modifiées entre-temps).
- Écran Organisation : un thème inactif créé par l'IA porte un badge « IA ».

## Cas limites et erreurs

| Cas | Comportement |
| --- | --- |
| Jeton présent mais faux | 401 `auth.invalid_token`, aucun traitement |
| `Ai:Token` absent de la configuration de l'API | Aucun appel n'est celui de l'IA ; `/api/ai/*` répond 403 |
| L'IA appelle `/api/admin/*` | 403 `auth.forbidden` |
| Lot de plus de 50 éléments | 400 `validation.invalid` (`items` : `too_long`), rien n'est créé |
| Doublon dans le lot lui-même | Le premier est créé, le second est signalé « doublon » |
| Doublon d'un élément rejeté | « doublon » avec `status: rejected` |
| Thème cible inexistant ou supprimé | 404 `content.not_found` |
| Valider une ligne modifiée entre-temps | Ligne refusée `content.concurrent_update`, les autres sont traitées |
| Valider un contenu déjà validé | Ligne refusée `content.invalid_status` (nouveau code) |
| API injoignable depuis le MCP | Résultat d'outil en erreur « API indisponible », sans détail technique |

## Tests attendus

- Services (base réelle) : acteur `Ai` → élément `PendingReview` / `Ai` ; thème IA inactif ; lot avec créé + doublon + invalide ; doublon interne au lot ; validation et rejet par lot avec une ligne en conflit ; journal des changements de statut.
- API / intégration : jeton valide → acteur `Ai` ; jeton faux → 401 ; IA sur `/api/admin/*` → 403 ; propriétaire sur `/api/ai/*` → 403 ; contenu IA invisible côté apprenant puis visible après validation.
- Serveur MCP : client API testé contre un `HttpMessageHandler` simulé (en-tête Bearer, traduction des erreurs) ; liste des outils exposés (noms et schémas) ; un appel d'outil de bout en bout sur l'API de test.
- Frontend : file de validation (sélection, actions par lot, rapport d'erreurs).

## Non-objectifs

- Outils d'exercices, de progression, de conversation, d'immersion et d'images (fonctionnalités suivantes).
- Comptes, rôles, jetons révocables, HTTPS, OAuth (`mise-en-ligne`).
- Modification ou suppression de contenu par l'IA (M8).
- Génération de contenu par la plateforme elle-même : c'est Claude, connecté au serveur MCP, qui produit le contenu.

## Risques et limites connues

- **Sans authentification, l'API et le serveur MCP ne doivent tourner qu'en local** : un jeton partagé protège seulement l'identité « IA », pas l'accès à l'administration.
- La qualité du contenu dépend de l'IA : la file de validation est le garde-fou, et l'import JSON reste disponible pour des corrections en masse.
- Le SDK MCP C# évolue vite (version 2.x) : la version est épinglée dans `Directory.Packages.props`.
