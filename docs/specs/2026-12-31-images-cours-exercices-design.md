# Design — Images des mini-cours et des exercices, envoi d'images

Date : 2026-12-31
Statut : Implémentée — demandée par le propriétaire le 2026-12-31 (« continues : Images des mini-cours et des exercices, envoi d'images sur le serveur »)

## Besoin

Seuls les éléments avaient une image, et uniquement un lien Wikimedia (spec [`images`](2026-12-19-images-design.md)). Une image aide aussi à poser le contexte d'un mini-cours ou d'un exercice, et l'administrateur doit pouvoir utiliser ses propres images quand Wikimedia n'a rien de bon.

## Décisions

| # | Décision |
| --- | --- |
| IC1 | Les mini-cours et les exercices ont une image facultative et son crédit, avec la règle des éléments (IM1, IM2) : colonnes `image_url` (500) et `image_credit` (200) sur `lessons` et `exercises`, migration `AddLessonExerciseImages`. |
| IC2 | **Envoi d'images** depuis l'administration : `POST /api/admin/media` (admin, formulaire `file`), JPEG, PNG, WebP ou GIF de **5 Mo** au plus. Le type est lu dans les premiers octets du fichier, pas dans son nom ni dans le type annoncé ; le SVG n'est pas accepté (il peut contenir du script). Le fichier reçoit un nom aléatoire et n'est jamais modifié. |
| IC3 | Les images envoyées sont servies par l'API à `/api/media/<nom>`, sans connexion, avec une mise en cache d'un an. Le champ `image_url` garde cette adresse relative ; l'interface y ajoute l'hôte de l'API (sous-domaine en production). Pour une image envoyée, le crédit est facultatif. |
| IC4 | En production, les images sont dans le volume Docker `englishbridge-media`, monté sur `/app/media`, et la sauvegarde hebdomadaire en fait une archive. Une image qui n'est plus utilisée n'est pas supprimée. |
| IC5 | Administration : un même champ « Image » dans les formulaires des éléments, des mini-cours et des exercices (lien collé ou bouton « Envoyer », crédit, aperçu, bouton pour retirer). |
| IC6 | Affichage : l'image d'un mini-cours en tête du cours (aperçu de l'administration compris), celle d'un exercice sous l'énoncé de la question (tests, quiz, exercice d'un mini-cours). |
| IC7 | MCP : `add_lesson`, `update_lesson`, `add_exercises`, `update_exercise` et l'import acceptent `image_url` et `image_credit` (liens Wikimedia : l'IA n'envoie pas de fichiers). La charte éditoriale précise quand mettre une image et interdit une image qui donne la réponse. |

## Hors périmètre

- Recadrage ou redimensionnement des images envoyées.
- Bibliothèque des images déjà envoyées et suppression des images qui ne sont plus utilisées.
