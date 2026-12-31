# Documentation – EnglishBridge

Ce dossier est la référence du projet. Tout ce qui guide le code (conventions, décisions, fonctionnalités prévues) est écrit ici avant d'être codé.

## Organisation

```
docs/
├── README.md            ce fichier : méthode de travail et index
├── ARCHITECTURE.md      structure de la solution, couches, règles de dépendance
├── BACKEND.md           conventions C# / ASP.NET Core / API REST
├── DATABASE.md          conventions PostgreSQL / EF Core / migrations
├── FRONTEND.md          conventions Angular et style de l'interface
├── TESTING.md           stratégie et conventions de tests
├── GIT_WORKFLOW.md      branches, commits, pull requests, versions
├── GLOSSARY.md          vocabulaire métier français ↔ noms dans le code
├── DEPLOIEMENT.md       mise en ligne sur le VPS : installation, mise à jour, sauvegardes
├── produit/             cahier des charges et dossier technique (le « quoi » et le « avec quoi »)
├── specs/               une spec (design) par fonctionnalité
└── plans/               un plan d'implémentation par fonctionnalité
```

Les fichiers à la racine de `docs/` sont **génériques** : ils valent pour toutes les fonctionnalités. Une règle propre à une seule fonctionnalité va dans sa spec, pas ici.

## Cycle d'une fonctionnalité

Chaque grande fonctionnalité suit le même cycle, sans sauter d'étape :

1. **Spec** (`docs/specs/AAAA-MM-JJ-<slug>-design.md`) — le problème, l'état actuel, les décisions prises avec le propriétaire du projet, le périmètre, les cas limites, les tests attendus, les non-objectifs. Statut `Brouillon` tant qu'elle n'est pas validée.
2. **Validation de la spec** — statut passé à `Validée`. Aucun code avant cette étape.
3. **Plan** (`docs/plans/AAAA-MM-JJ-<slug>.md`) — découpage en tâches ordonnées, avec pour chacune les fichiers touchés, les interfaces produites, les étapes à cocher et une vérification. Les écarts décidés pendant la planification sont listés en tête (« Écarts par rapport à la spec »).
4. **Branche** `feature/<slug>` créée depuis `develop`.
5. **Implémentation** tâche par tâche, en cochant les étapes du plan au fur et à mesure.
6. **Pull request** vers `develop` : CI verte, plan entièrement coché, spec passée à `Implémentée`, documents génériques mis à jour si une convention a changé.

Le même `<slug>` relie la spec, le plan et la branche. Exemple : `docs/specs/2026-12-16-fondations-design.md`, `docs/plans/2026-12-16-fondations.md`, branche `feature/fondations`.

Modèles à copier : [`specs/_TEMPLATE.md`](specs/_TEMPLATE.md) et [`plans/_TEMPLATE.md`](plans/_TEMPLATE.md).

### Statuts d'une spec

| Statut | Sens |
| --- | --- |
| Brouillon | En discussion, peut encore changer |
| Validée | Décisions verrouillées, le plan peut être écrit |
| En cours | Branche ouverte, implémentation commencée |
| Implémentée | Fusionnée dans `develop` |
| Abandonnée | Gardée pour l'historique, avec la raison |

## Feuille de route

Les fonctionnalités de la version 1, dans l'ordre de réalisation. Chaque ligne aura sa spec et son plan.

| # | Fonctionnalité (slug) | Résultat utilisable | Spec | Plan |
| --- | --- | --- | --- | --- |
| 0 | `fondations` | Le projet compile, tourne en local, CI verte | [spec](specs/2026-12-16-fondations-design.md) | [plan](plans/2026-12-16-fondations.md) |
| 1 | `contenu` | Domaines, thèmes, éléments, mini-cours, administration, import JSON, journal des actions | [spec](specs/2026-12-17-contenu-design.md) | [plan](plans/2026-12-17-contenu.md) |
| 2 | `serveur-mcp` | Une IA compatible MCP gère le contenu ; file de validation | [spec](specs/2026-12-17-serveur-mcp-design.md) | [plan](plans/2026-12-17-serveur-mcp.md) |
| 3 | `consultation-audio` | Parcourir un thème, écouter (normal et ralenti), phonétique | [spec](specs/2026-12-17-consultation-audio-design.md) | [plan](plans/2026-12-17-consultation-audio.md) |
| 4 | `design-system` | Système de design SCSS (jetons, thèmes clair et sombre, composants), nouvelle interface selon la maquette | [spec](specs/2026-12-17-design-system-design.md) | [plan](plans/2026-12-17-design-system.md) |
| 5 | `comptes` | Inscription ouverte, connexion, rôles Apprenant / Admin, données propres à chaque apprenant | [spec](specs/2026-12-17-comptes-design.md) | [plan](plans/2026-12-17-comptes.md) |
| 6 | `revision-fsrs` | Session quotidienne, cartes « reconnaître » et « produire » | [spec](specs/2026-12-17-revision-fsrs-design.md) | [plan](plans/2026-12-17-revision-fsrs.md) |
| 7 | `quiz-tests` | Mini-quiz de session, tests de fin de thème | [spec](specs/2026-12-18-quiz-tests-design.md) | [plan](plans/2026-12-18-quiz-tests.md) |
| 8 | `tableau-de-bord` | Progression, série de jours, historique des tests | [spec](specs/2026-12-18-tableau-de-bord-design.md) | [plan](plans/2026-12-18-tableau-de-bord.md) |
| 9 | `mise-en-ligne` | Déploiement Docker sur le VPS, HTTPS, sauvegardes | [spec](specs/2026-12-18-mise-en-ligne-design.md) | [plan](plans/2026-12-18-mise-en-ligne.md) |
| 10 | `conteneur-frontend` | Frontend dans son propre conteneur, mises à jour indépendantes | [spec](specs/2026-12-18-conteneur-frontend-design.md) | [plan](plans/2026-12-18-conteneur-frontend.md) |
| 11 | `session-jwt` | Session par jeton JWT seul, sans cookie | [spec](specs/2026-12-18-session-jwt-design.md) | [plan](plans/2026-12-18-session-jwt.md) |
| 12 | `environnement-prod` | Adresse de l'API de production fixée à la compilation | [spec](specs/2026-12-18-environnement-prod-design.md) | [plan](plans/2026-12-18-environnement-prod.md) |
| 13 | `cors-production` | Origine du site de production autorisée par l'API | [spec](specs/2026-12-18-cors-production-design.md) | [plan](plans/2026-12-18-cors-production.md) |
| 14 | `revision-a-la-demande` | Réviser un thème, un niveau ou ses erreurs ; carte « écouter » | [spec](specs/2026-12-18-revision-a-la-demande-design.md) | [plan](plans/2026-12-18-revision-a-la-demande.md) |
| 15 | `tests-positionnement-niveau` | Test de positionnement au début, test de niveau pour valider et débloquer le suivant | [spec](specs/2026-12-18-tests-positionnement-niveau-design.md) | [plan](plans/2026-12-18-tests-positionnement-niveau.md) |
| 16 | `rappels` | Rappel quotidien par notification, bilan de la semaine signalé ; site installable (PWA) | [spec](specs/2026-12-18-rappels-design.md) | [plan](plans/2026-12-18-rappels.md) |
| 17 | `prononciation` | Carte « dire » : répéter au micro, vérification par reconnaissance vocale ; shadowing | [spec](specs/2026-12-19-prononciation-design.md) | [plan](plans/2026-12-19-prononciation.md) |
| 18 | `dictee-ecriture` | Dictée sur les exemples vus ; rédactions corrigées par l'IA, erreurs renvoyées en révision | [spec](specs/2026-12-19-dictee-ecriture-design.md) | [plan](plans/2026-12-19-dictee-ecriture.md) |
| 19 | `conversations-ia` | Conversations avec l'IA sur des situations réelles, à l'écrit ou au micro, avec corrections renvoyées en révision | [spec](specs/2026-12-19-conversations-ia-design.md) | [plan](plans/2026-12-19-conversations-ia.md) |
| 20 | `defis-hebdomadaires` | Trois défis par semaine (oral, écrit, régularité) calculés à partir de l'activité, en tête de la page Progression | [spec](specs/2026-12-19-defis-hebdomadaires-design.md) | [plan](plans/2026-12-19-defis-hebdomadaires.md) |
| 21 | `images` | Une image Wikimedia par élément (avec crédit), gérée dans l'administration, l'import et le MCP ; montrée en session et dans le thème | [spec](specs/2026-12-19-images-design.md) | [plan](plans/2026-12-19-images.md) |
| 22 | `faux-amis` | Les erreurs relevées par l'IA deviennent « Mes pièges » (page Progression) ; l'IA voit les erreurs fréquentes via le MCP et enrichit le domaine « Faux amis et pièges » | [spec](specs/2026-12-19-faux-amis-design.md) | [plan](plans/2026-12-19-faux-amis.md) |
| 23 | `mode-audio` | Écoute sans écran depuis « Réviser » : la question en français (ou en anglais), un temps pour répondre à voix haute, puis la réponse et un exemple | [spec](specs/2026-12-19-mode-audio-design.md) | [plan](plans/2026-12-19-mode-audio.md) |
| 24 | `immersion` | Vidéos, podcasts, articles et textes par niveau et par thème ; un clic sur un mot l'ajoute aux révisions avec sa phrase | [spec](specs/2026-12-19-immersion-design.md) | [plan](plans/2026-12-19-immersion.md) |
| 25 | `export` | Télécharger tout le contenu validé au format de l'import, et pour chaque apprenant ses propres données | [spec](specs/2026-12-19-export-design.md) | [plan](plans/2026-12-19-export.md) |
| 26 | `annulation-historique` | Annuler depuis le journal la dernière action sur un contenu : création, suppression ou modification | [spec](specs/2026-12-19-annulation-historique-design.md) | [plan](plans/2026-12-19-annulation-historique.md) |
| 27 | `acces-ia` | Couper ou rétablir l'accès de l'IA d'un clic dans l'administration, sans redémarrage | [spec](specs/2026-12-19-acces-ia-design.md) | [plan](plans/2026-12-19-acces-ia.md) |
| 28 | `reglages-plateforme` | Régler à l'écran les nouveaux mots et révisions par jour, l'accent par défaut et les limites quotidiennes de l'IA | [spec](specs/2026-12-19-reglages-plateforme-design.md) | [plan](plans/2026-12-19-reglages-plateforme.md) |
| 29 | `sources-immersion-admin` | Ajouter, corriger ou retirer soi-même une ressource d'immersion dans l'administration | [spec](specs/2026-12-19-sources-immersion-admin-design.md) | [plan](plans/2026-12-19-sources-immersion-admin.md) |
| 30 | `charte-editoriale` | Cadre de qualité pour que l'IA alimente la plateforme : charte, programme, état d'avancement, motifs de rejet | [spec](specs/2026-12-19-charte-editoriale-design.md) | [plan](plans/2026-12-19-charte-editoriale.md) |
| 31 | `validation-globale` | Bouton « Tout valider » : valider d'un coup tout le contenu à vérifier qui répond aux filtres | [spec](specs/2026-12-19-validation-globale-design.md) | [plan](plans/2026-12-19-validation-globale.md) |
| 32 | `mot-de-passe-oublie` | Recevoir par e-mail un lien pour choisir un nouveau mot de passe | [spec](specs/2026-12-31-mot-de-passe-oublie-design.md) | [plan](plans/2026-12-31-mot-de-passe-oublie.md) |
| 33 | `images-cours-exercices` | Images des mini-cours et des exercices ; envoi d'images sur le serveur depuis l'administration | [spec](specs/2026-12-31-images-cours-exercices-design.md) | [plan](plans/2026-12-31-images-cours-exercices.md) |
