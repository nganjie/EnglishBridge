# Dossier technique – Plateforme personnelle d’apprentissage de l’anglais

Dec 16, 2026 · @nganjie nzatsi

Ce dossier décrit les outils et la stack technique qui mettent en œuvre le cahier des charges simplifié.

> **Mises à jour depuis la rédaction** (le détail fait foi dans [`docs/ARCHITECTURE.md`](../ARCHITECTURE.md)) :
> - **Pas de Nginx** : l'API sert elle-même le frontend compilé ; les conteneurs `web` et `proxy` disparaissent.
> - **PostgreSQL hors de Docker Compose** : instance installée sur le poste en développement, conteneur indépendant déjà en place sur le VPS ; le conteneur `db` disparaît.
> - Organisation du backend : projets `Models`, `Entities`, `Api`, `Mcp` ; dans l'API, uniquement `Controllers/` et `Services/`.

## Architecture d’ensemble

*Diagram: Toute la logique passe par l'API, l'IA comprise (architecture · 7 composants)*

L’interface et l’IA passent toutes deux par la même API, qui applique les règles (validation, doublons) et seule accède à la base de données et aux fichiers.

## Stack technique

La stack reprend des technologies que je maîtrise déjà, pour consacrer mon temps à l’apprentissage plutôt qu’à la découverte d’outils.

| Couche | Outil | Rôle |
| --- | --- | --- |
| Interface | Angular, en application web installable (PWA) | Sessions, révisions, tests, tableau de bord ; utilisable sur téléphone et ordinateur |
| API | ASP.NET Core (C#), API REST | Logique métier : parcours, révision, tests, progression |
| Accès aux données | Entity Framework Core | Modèle de données et migrations |
| Base de données | PostgreSQL | Contenu, progression, historique, erreurs |
| Fichiers | Stockage disque ou compatible S3 (MinIO) | Images |
| Connexion IA | Serveur MCP en C# (SDK MCP officiel) | Permet à l’IA de consulter et d’enrichir le contenu |
| Audio | Web Speech API du navigateur et enregistrements humains de Wikimedia Commons ; Kokoro dans le navigateur en option | Audio de chaque mot, expression et phrase, produit sur l’appareil |
| Reconnaissance vocale | API Web Speech du navigateur, puis Whisper si besoin | Prononciation, réponses orales, conversations |
| Images | Banques de photos libres (Unsplash, Pexels) et jeux d’icônes (Iconify) | Illustration des éléments concrets |
| Notifications | Notifications push de la PWA | Rappels quotidiens et défis |
| Déploiement | Docker, Docker Compose, Nginx | Exécution et mise en ligne de l’ensemble |

## Modèle de données

Le contenu (ce qu’on apprend) est séparé de la progression (ce que j’ai appris). L’IA enrichit le premier, mes sessions alimentent le second.

| Table | Contenu | Liens principaux |
| --- | --- | --- |
| `domains` | Les domaines (Fondamentaux, Vie quotidienne, Anglais professionnel…) | — |
| `themes` | Les thèmes, avec leur ordre dans le parcours | domaine |
| `items` | Mots, expressions, blocs de phrases : anglais, français, phonétique, lien vers un enregistrement humain, drapeau « prononciation à vérifier », niveau CECRL, type, statut (`validé`, `à vérifier`), source (`cours`, `ia`, `immersion`) | thème |
| `examples` | Phrases d’exemple avec traduction | élément |
| `media` | Images, avec source et licence | élément, exemple |
| `lessons` | Mini-cours bilingues : notion, explication EN et FR, exemples, pièges | thème, niveau |
| `exercises` | Exercices et questions de test : type, énoncé, réponse attendue | thème, niveau, éléments |
| `tests` | Tests de positionnement, de fin de thème et de niveau | thème ou niveau |
| `review_cards` | Une carte par élément et par compétence (reconnaître, produire, écouter, prononcer), avec son état de révision et sa prochaine échéance | élément |
| `review_logs` | Chaque réponse donnée en révision : date, note, temps de réponse | carte |
| `sessions` | Sessions quotidiennes : date, durée, contenu vu | — |
| `test_results` | Notes et réponses aux tests | test |
| `error_log` | Erreurs relevées à l’écrit, à l’oral et en conversation, avec la correction | élément si connu |
| `immersion_sources` | Vidéos, podcasts et articles : lien, niveau, thème | thème |
| `journal_entries` | Textes du journal quotidien et leur correction | — |
| `settings` | Heure du rappel, objectifs, préférences d’affichage (EN, FR ou les deux) | — |

Les doublons sont évités par une contrainte d’unicité sur le texte anglais normalisé (minuscules, sans ponctuation) et le type de l’élément.

## Serveur MCP

Le serveur MCP est un petit service C# distinct de l’API. Il expose à l’IA des outils qui appellent l’API REST ; il n’accède jamais directement à la base de données, ce qui garde toutes les règles métier au même endroit.

| Outil MCP | Action |
| --- | --- |
| `list_domains`, `list_themes` | Lister les domaines et les thèmes |
| `get_theme_content(theme, level)` | Lire les éléments, mini-cours et exercices d’un thème à un niveau |
| `search_items(query)` | Vérifier si un mot ou une expression existe déjà |
| `create_theme` | Créer un thème dans un domaine |
| `add_items(theme, level, items[])` | Ajouter des éléments par lot, avec phonétique, exemples et mot-clé d’image |
| `add_lesson` | Ajouter un mini-cours bilingue |
| `add_exercises`, `create_test` | Ajouter des exercices ou un test |
| `get_progress`, `get_weak_items` | Lire ma progression et mes points faibles |
| `get_conversation_context` | Lire mon niveau et mon vocabulaire en cours, pour adapter une conversation |
| `log_errors` | Enregistrer les erreurs relevées pendant une conversation |
| `add_immersion_source` | Ajouter une vidéo, un podcast ou un article |

**Règles appliquées par l’API, pas par l’IA :**

- tout ajout de l’IA est enregistré avec le statut `à vérifier` et la source `ia` ;
- un doublon est refusé et l’outil renvoie l’élément existant ;
- à chaque ajout, l’API cherche un enregistrement humain du mot et une image ;
- les outils MCP ne peuvent pas supprimer de contenu validé ni modifier l’historique de progression.

**Connexion et sécurité :** le serveur est exposé en HTTPS et branché à Claude comme connecteur personnalisé. L’accès est protégé par authentification (jeton ou OAuth, selon ce qu’exige le client IA retenu, à vérifier au moment de la mise en place). Pour le développement, il peut aussi tourner en local avec Claude Desktop.

## Audio, images et reconnaissance vocale

**Audio, produit côté client.** Le serveur ne génère ni ne stocke aucun fichier audio. La lecture est produite sur mon appareil, selon le type de contenu :

| Contenu | Source de l’audio |
| --- | --- |
| Mots isolés | Enregistrement humain d’un locuteur natif (Wikimedia Commons, licence libre) quand il existe ; sinon, synthèse vocale du navigateur |
| Expressions, phrases d’exemple, mini-cours | Synthèse vocale du navigateur (Web Speech API) |
| Conversations, corrections, journal | Synthèse vocale du navigateur, en direct |

Pour chaque élément, le serveur garde seulement deux informations : le lien vers un éventuel enregistrement humain, et un drapeau « prononciation à vérifier » pour les mots piégeux (*read*, *live*, *lead*, sigles).

**Synthèse vocale du navigateur.** La Web Speech API (`speechSynthesis`) lit un texte en anglais britannique ou américain, à la vitesse voulue : la lecture ralentie se règle directement, sans fichier supplémentaire. Elle est gratuite et couvre tout le contenu, y compris le contenu dynamique. Ses limites sont connues : qualité et voix variables selon l’appareil, certaines voix de Chrome sur ordinateur dépendantes d’Internet, et pas de moyen fiable d’imposer la prononciation d’un mot piégeux. Les mots marqués « prononciation à vérifier » privilégient donc l’enregistrement humain.

**Évolution possible.** Si la qualité déçoit, un modèle de synthèse neuronale exécuté dans le navigateur (Kokoro via `kokoro-js`, ou Piper) remplace la Web Speech API sans toucher au reste : voix naturelle et identique sur tous les appareils, hors ligne une fois chargé. Contrepartie : un téléchargement unique de quelques dizaines à une centaine de Mo, et une génération plus lente sur un téléphone d’entrée de gamme. Si l’application est un jour empaquetée avec Capacitor, la synthèse native du téléphone est une autre option.

**Hors connexion.** La PWA met en cache les enregistrements humains des éléments de la session du jour.

**Images.** L’IA fournit un mot-clé d’image avec chaque élément concret. L’API cherche alors une photo dans une banque d’images libres de droits, ou une icône dans un jeu d’icônes ouvert, puis la stocke avec sa source et sa licence. L’image proposée passe par la même validation que le contenu.

**Reconnaissance vocale.** La première version utilise l’API Web Speech du navigateur, gratuite (bien prise en charge par Chrome, moins par les autres navigateurs). Le texte reconnu est comparé au texte attendu pour juger si la prononciation est comprise. Si la précision ne suffit pas, Whisper (hébergé ou via API) prend le relais.

**Conversations simulées.** Elles passent par Claude connecté au serveur MCP : pas d’appel à une API d’IA payante depuis la plateforme elle-même.

## Moteur de répétition espacée

Le moteur de révision utilise l’algorithme **FSRS**, plus précis que l’ancien SM-2 d’Anki et disponible en implémentation libre (une version .NET existe, sinon il se réécrit en quelques centaines de lignes).

- Chaque élément génère une carte par compétence : reconnaître, produire, écouter, prononcer.
- Après chaque réponse, je donne une note (à revoir, difficile, bien, facile) ou la plateforme la déduit de l’exercice ; FSRS calcule alors la prochaine échéance.
- La session du jour prend les cartes arrivées à échéance, avec un plafond quotidien pour ne pas déborder en cas d’absence.
- Les états « nouveau, en apprentissage, acquis, maîtrisé » du cahier des charges sont déduits de la stabilité calculée par FSRS (par exemple : acquis au-delà de 7 jours, maîtrisé au-delà de 30 jours, seuils réglables).
- Une erreur enregistrée dans `error_log` remet la carte concernée en révision rapprochée.

## Espace d’administration

L’administration est un module de la même application Angular, sous une route `/admin` protégée par un rôle `Admin`. Elle s’appuie sur des points d’accès dédiés de l’API (`/api/admin/...`), refusés à tout autre rôle et au serveur MCP.

| Écran | Fonctions |
| --- | --- |
| File de validation | Liste du contenu « à vérifier » ajouté par l’IA, filtrable par thème et niveau ; écoute de l’audio et aperçu de l’image ; valider, modifier ou rejeter, élément par élément ou par lot |
| Domaines et thèmes | Créer, renommer, déplacer, réordonner, désactiver |
| Éléments | Recherche, création et édition des mots, expressions et exemples ; drapeau « prononciation à vérifier » ; lien d’enregistrement humain |
| Mini-cours, exercices et tests | Création, édition, aperçu tel que l’apprenant le verra |
| Médias | Choisir, remplacer ou supprimer l’image d’un élément ; voir sa source et sa licence |
| Sources d’immersion | Ajouter, classer, désactiver les vidéos, podcasts et articles |
| Import et export | Import du contenu initial depuis un fichier CSV ou JSON ; export complet du contenu et de la progression |
| Accès IA | Créer, voir et révoquer les jetons du serveur MCP |
| Journal des actions | Historique de tous les ajouts et modifications : date, auteur (moi ou l’IA), avant et après, avec possibilité d’annuler |
| Paramètres | Taille des sessions, plafond de révisions par jour, seuils « acquis » et « maîtrisé », accent par défaut |

Le journal des actions s’appuie sur une table `audit_log`, alimentée automatiquement par l’API à chaque écriture, quelle qu’en soit l’origine. Pour l’instant, le compte apprenant et le compte administrateur sont le même (le mien), mais les rôles sont séparés dès le départ pour pouvoir ouvrir un jour la plateforme à d’autres apprenants.

## Hébergement, déploiement et sécurité

Un seul serveur VPS suffit pour un usage personnel. Tout tourne en conteneurs Docker décrits dans un fichier Docker Compose :

| Conteneur | Rôle |
| --- | --- |
| `web` | Interface Angular servie en fichiers statiques |
| `api` | API ASP.NET Core |
| `mcp` | Serveur MCP |
| `db` | PostgreSQL |
| `storage` | Images (dossier monté ou MinIO) |
| `proxy` | Nginx : HTTPS (certificat Let’s Encrypt) et routage vers web, api et mcp |

**Sécurité :**

- HTTPS obligatoire, nécessaire aussi pour la PWA, le micro et les notifications ;
- connexion à la plateforme par compte personnel (ASP.NET Core Identity, jeton JWT) ;
- un jeton ou OAuth distinct, révocable, pour le serveur MCP ;
- clés des services externes (banques d’images) dans des variables d’environnement, jamais dans le code ;
- sauvegarde quotidienne automatique de la base et des fichiers, avec une copie hors du serveur.

## Outils de développement

| Besoin | Outil |
| --- | --- |
| Code source et versions | Git, dépôt GitHub privé |
| Déploiement automatique | GitHub Actions : construction des images Docker et mise en ligne sur le VPS |
| Éditeurs | Visual Studio ou Rider pour .NET, VS Code pour Angular |
| Documentation et test de l’API | Swagger (OpenAPI) |
| Test du serveur MCP | MCP Inspector, puis Claude Desktop en local |
| Base de données | Migrations Entity Framework Core, client PostgreSQL (DBeaver ou pgAdmin) |
| Tests automatisés | xUnit côté .NET, tests unitaires Angular pour l’interface |
| Import du contenu initial | Script d’import depuis un fichier CSV ou JSON préparé à partir de mon support de cours |

## Plan de réalisation technique

Le développement avance en trois versions, chacune utilisable dès sa sortie.

1. **Version 1 – apprendre au quotidien**
   - Modèle de données, API et interface de base
   - Import du contenu de mon support de cours (A1 et A2)
   - Audio côté navigateur (Web Speech API et enregistrements humains), lecture ralentie
   - Session quotidienne, révision FSRS (reconnaître, produire), mini-quiz, tests de fin de thème
   - Tableau de bord simple et espace d’administration (gestion du contenu, file de validation, journal des actions)
   - Serveur MCP avec les outils de lecture et d’ajout, et l’écran de validation du contenu « à vérifier »
2. **Version 2 – l’oral et l’image**
   - Recherche et stockage automatiques des images
   - Reconnaissance vocale : prononciation, dictée, shadowing
   - Cartes « écouter » et « prononcer »
   - Conversations simulées et enregistrement des erreurs via MCP
   - Tests de positionnement et de niveau
3. **Version 3 – l’immersion et la régularité**
   - Module d’immersion et ajout de mots depuis un contenu
   - Journal quotidien corrigé
   - Mode audio seul
   - Rappels par notification, défis hebdomadaires, bilan de la semaine
