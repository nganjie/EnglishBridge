# Plan — Immersion

Spec : [`2026-12-19-immersion-design.md`](../specs/2026-12-19-immersion-design.md) · Branche : `feature/immersion`

## Tâches

- [x] 1. Modèles (`Models/Immersion`), entités `ImmersionResource` (contenu audité) et `SavedWord`, configuration, migration `AddImmersion`.
- [x] 2. `CardReviews.Introduce` : création des quatre cartes d'un élément, partagée par la session et l'immersion.
- [x] 3. `IImmersionService` / `ImmersionService` : ressources (visibles, administration, IA), mots gardés et rattachement aux éléments (`WordForms`), mots fréquents pour l'IA.
- [x] 4. Routes : `api/immersion` (apprenant), `api/admin/immersion/resources`, `api/ai/immersion/…` ; ressources dans la file « À vérifier » (`ReviewKind.Resource`).
- [x] 5. Outils MCP `ImmersionTools` et consigne du serveur.
- [x] 6. Tests backend : cycle de validation, règles de lien et de texte, version, rattachement par forme fléchie, mot en attente puis rattaché, mots fréquents, formes simples.
- [x] 7. Frontend : `ImmersionApi`, module `immersion` (liste, ressource avec mots cliquables, « Mes mots »), entrée du menu latéral et lien du profil, nature « Immersion » dans la file de validation.
- [x] 8. Tests frontend, glossaire, feuille de route ; captures 360 et 1280 px.

## Écarts

- Pas de page d'administration dédiée : les ressources sont validées dans la file « À vérifier » existante, sans formulaire d'édition. Les routes d'administration permettent de les lister et de les supprimer.
- Les icônes « lecture » et « vidéo » réutilisent des icônes déjà présentes dans le bundle (`bookmark`, `play`), ajoutées au registre des icônes par nom.

## Vérification

- Backend : 412 tests réussis (dont 16 pour l'immersion).
- Frontend : 199 tests réussis, build (bundle initial 595 ko), lint des styles et des gabarits.
- Captures à 360 et 1280 px avec des données simulées. Non vérifié : de vraies ressources ajoutées par l'IA par le MCP.
