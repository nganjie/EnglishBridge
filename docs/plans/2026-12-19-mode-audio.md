# Plan — Mode audio

Spec : [`2026-12-19-mode-audio-design.md`](../specs/2026-12-19-mode-audio-design.md) · Branche : `feature/mode-audio`

## Tâches

- [x] 1. `SpeechService.say` : lecture en anglais ou en français qui dit si elle est allée au bout ; voix française (`pickFrenchVoice`) ; tests.
- [x] 2. `AudioPage` (`/reviser/audio`) : choix repris de « Réviser », éléments sans doublon, déroulé question → silence → réponse → réponse ralentie → exemple, commandes, réglages gardés, écran allumé.
- [x] 3. Bouton « Mode audio » dans l'en-tête de « Réviser ».
- [x] 4. Tests de la page (déroulé avec minuteries simulées, arrêt, suivant, réglages, rien à écouter).
- [x] 5. Glossaire, feuille de route, convention sur le poids des icônes ; captures 360 et 1280 px.

## Écarts

- Les boutons utilisent des icônes déjà déclarées (carré pour arrêter, chevrons pour précédent et suivant) : trois icônes nouvelles faisaient dépasser de 4,6 ko le budget du bundle initial, car chaque icône Lucide y entre même depuis un module chargé à la demande. La règle est ajoutée à `FRONTEND.md`.
- Correction au passage : l'alerte « conversations non activées » de la page Parler n'avait pas de style.

## Vérification

- Frontend : 189 tests réussis, build (bundle initial 595 ko), lint des styles et des gabarits.
- Captures à 360 et 1280 px avec des données simulées. Non vérifié : l'écoute réelle avec les voix d'un téléphone.
