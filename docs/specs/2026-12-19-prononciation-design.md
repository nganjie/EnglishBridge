# Design — Prononciation

Date : 2026-12-19
Statut : Implémentée — validée par délégation (le propriétaire a demandé, le 2026-12-19, de réaliser les fonctionnalités suivantes sans attendre son aval)

## Besoin

Cahier des charges, « À l'oral » : « répéter et voir si ma prononciation est comprise » ; « Shadowing : j'écoute une phrase et je la répète en même temps que l'audio […] proposé régulièrement dans les sessions ». Critère de réussite : tenir une conversation simple de 5 minutes.

## Décisions

| # | Sujet | Décision |
| --- | --- | --- |
| PR1 | Carte « dire » | Quatrième angle de révision (`Skill.Speak`) : l'anglais écrit, sa phonétique et son sens, avec « Écouter » et « Écouter lentement ». L'apprenant appuie sur le micro et répète. |
| PR2 | Vérification | Reconnaissance vocale du navigateur (Web Speech API, accent UK ou US choisi dans l'en-tête), sans serveur tiers ajouté par la plateforme. Les transcriptions proposées (3 au plus) sont vérifiées par l'API avec la même tolérance que « produire » : compris si l'une d'elles correspond. |
| PR3 | Résultat | Compris : Difficile, Bien (par défaut) ou Facile. Pas compris : « On a entendu : … », 3 essais, puis À revoir ; « Réessayer » reste possible. |
| PR4 | Shadowing | Intégré à la carte « dire » : « Écouter lentement » puis répéter en même temps que l'audio. Pas d'écran séparé. |
| PR5 | Sans reconnaissance | Navigateur sans reconnaissance vocale (Firefox, iPhone hors Safari récent) ou micro refusé : la carte devient une auto-évaluation (« Répète à voix haute, puis note-toi » : À revoir, Bien, Facile). |
| PR6 | Création | Un élément vu reçoit sa carte « dire » 15 minutes après les autres. Les éléments déjà vus la reçoivent tout de suite ; le plafond de 100 révisions par jour les étale. |
| PR7 | État des éléments | « Acquis » et « maîtrisé » restent calculés sur « reconnaître » et « produire » : la carte « dire » ne fait rien régresser. |
| PR8 | Révision à la demande | La carte « dire » apparaît aussi dans la page « Réviser ». |

## Hors périmètre

- Note de prononciation par phonème (demanderait un service d'évaluation dédié).
- Réponses orales à des questions : fonctionnalité `conversations-ia`.
