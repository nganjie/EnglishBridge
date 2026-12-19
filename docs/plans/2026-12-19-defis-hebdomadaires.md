# Plan — Défis hebdomadaires

Spec : [`2026-12-19-defis-hebdomadaires-design.md`](../specs/2026-12-19-defis-hebdomadaires-design.md)
Branche : `feature/defis-hebdomadaires`

## Tâches

- [x] 1. Modèles `Models/Challenges` (défi, semaine, codes).
- [x] 2. Choix pur des défis (`WeeklyChallenges`) : semaine ISO, situation, sujet, objectifs ; tests unitaires.
- [x] 3. `IChallengeService` / `ChallengeService` : progression de la semaine et de la précédente à partir de l'activité ; tests d'intégration.
- [x] 4. `ChallengesController` (`GET api/challenges?tz=`).
- [x] 5. Frontend : API, section « Défis de la semaine » dans la page Progression ; liens vers « Parler » (situation) et « Écrire » (sujet) ; specs.
- [x] 6. Captures 360 et 1280 px, glossaire, feuille de route.

## Écarts

- La semaine passée est évaluée avec le niveau travaillé d'aujourd'hui : si l'apprenant a changé de niveau entre-temps, son résultat peut différer de ce qu'il voyait la semaine dernière.
- Le bouton du défi oral démarre directement une conversation dans la situation du défi ; celui du défi écrit ouvre « Écrire » sur le sujet (`?sujet=`).
- Les défis sont en tête de la page Progression, juste après « Cette semaine », et se chargent indépendamment du tableau de bord.

