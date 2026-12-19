# Plan — Prononciation

Spec : [`2026-12-19-prononciation-design.md`](../specs/2026-12-19-prononciation-design.md). Branche : `feature/prononciation`.

## Tâche 1 — API

- [x] Carte `Speak` créée avec les autres (PR6) ; migration qui l'ajoute aux éléments déjà vus.
- [x] Vérification d’une carte « dire » avec plusieurs transcriptions (PR2).
- [x] Tests.

## Tâche 2 — Interface

- [x] `RecognitionService` (`core/audio/`), plateforme simulable en test.
- [x] Carte « dire » (`shared/ui/review-card/speak-card`), dans la session et la page « Réviser ».
- [x] Tests, captures 360 et 1280 px.

## Tâche 3 — Documentation et PR

- [x] `GLOSSARY.md`, `FRONTEND.md` ; spec « Implémentée » ; PR vers `develop`.

## Écarts

- Aucun sur le fond. Le bouton « Sans micro » permet aussi de passer à l'auto-évaluation sans essayer le micro (pratique dans un lieu public).
