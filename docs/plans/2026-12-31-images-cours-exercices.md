# Plan — Images des mini-cours et des exercices, envoi d'images

Spec : [`2026-12-31-images-cours-exercices-design.md`](../specs/2026-12-31-images-cours-exercices-design.md) · Branche : `feature/images-cours-exercices`

## Tâches

- [x] 1. Colonnes `image_url` / `image_credit` sur `lessons` et `exercises` (migration `AddLessonExerciseImages`) ; modèles, services, import, questions de test.
- [x] 2. Validation commune `RequestValidation.Image` : lien Wikimedia avec crédit, ou image envoyée (`/api/media/…`).
- [x] 3. `IMediaService` / `MediaService` (vérification par les premiers octets, 5 Mo, nom aléatoire) et `MediaController` (envoi admin, lecture publique en cache) ; options `Media:Path`.
- [x] 4. Outils MCP et charte éditoriale.
- [x] 5. Tests : envoi et lecture, refus (pas une image, trop grande, non admin, nom invalide), validation des images d'un mini-cours, image d'un exercice jusqu'à la question.
- [x] 6. Frontend : composant `ImageField` dans les trois formulaires, adresse des images envoyées résolue par `ItemImage`, image dans l'aperçu du mini-cours et sous l'énoncé des questions ; tests.
- [x] 7. Déploiement : volume `englishbridge-media`, dossier créé dans l'image de l'API, archive des images dans `backup.sh` ; documentation.

## Écarts

- Aucun.
