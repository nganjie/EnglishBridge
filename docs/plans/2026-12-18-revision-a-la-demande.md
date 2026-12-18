# Plan — Révision à la demande et carte « écouter »

Spec : [`2026-12-18-revision-a-la-demande-design.md`](../specs/2026-12-18-revision-a-la-demande-design.md)
Branche : `feature/revision-a-la-demande`

### Tâche 1 : carte « écouter » (backend)

- [x] Tests : trois cartes à la présentation, « écouter » après « produire », vérification de la réponse tapée, états calculés sans « écouter » (A7).
- [x] `MarkSeenAsync` crée la carte `Listen` ; `CheckAsync` accepte « écouter » ; filtres de compétence dans `ProgressService`, `DashboardService`, `TestService`.
- [x] Migration `AddListenCards` : carte « écouter » due tout de suite pour chaque élément déjà vu (A6). Vérifiée sur une base au niveau de la migration précédente.
- Écart : dans la session, une carte jamais notée passe avant une carte ratée à reprendre (règle existante) ; la carte « écouter » d'un élément nouveau arrive donc avant la reprise d'une carte ratée.

### Tâche 2 : révision à la demande (backend)

- [x] Tests : choix disponibles, séance thème / niveau / erreurs (fenêtre de 14 jours, sortie après réponse juste), plafond de 20, ordre par fragilité, réponse en avance hors quota, 401 / 403 / 404 / 409.
- [x] `ReviewOrigin.Practice`, modèles `Practice*`, `IPracticeService` / `PracticeService`, `PracticeController`, options `Learning:PracticeCards` et `Learning:MistakesDays`.

### Tâche 3 : frontend

- [x] Carte « écouter » (lecture automatique, réécoute, réponse tapée, repli « produire » sans audio) dans la session du jour.
- [x] `PracticeModule` (`/reviser`) : choix, séance, bilan ; entrée de menu ; bouton « Réviser ce niveau » sur la page d'un thème.
- [x] Tests, captures 360 et 1280 px.

### Tâche 4 : vérification, documentation, PR

- [x] Suites complètes, parcours dans un navigateur.
- [x] `GLOSSARY.md`, `FRONTEND.md` si besoin ; spec « Implémentée ».
- [x] PR vers `develop`.
