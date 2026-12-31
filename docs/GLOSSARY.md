# Glossaire : vocabulaire métier ↔ code

Le cahier des charges parle français, le code parle anglais. Ce tableau fixe la correspondance pour que chaque notion ait **un seul nom** dans le code, l'API et la base.

## Contenu

| Terme (français) | Code (C# / TS) | Table | Remarques |
| --- | --- | --- | --- |
| Domaine | `Domain` | `domains` | Fondamentaux, Vie quotidienne… |
| Thème | `Theme` | `themes` | Appartient à un domaine, a un ordre dans le parcours |
| Niveau CECRL | `CefrLevel` | — | Énumération `A1`, `A2`, `B1`, `B2`, `C1`, `C2` |
| Compte | `User` | `users` | Apprenant inscrit ; e-mail unique, prénom, niveau de départ |
| Rôle | `Role` | `roles` | `Learner` pour tout compte, `Admin` en plus pour l'administration |
| Jeton d'accès | `AccessToken` | — | JWT de 2 jours, en mémoire côté frontend |
| Élément | `Item` | `items` | Unité apprise ; a un type, un niveau, un thème |
| Type d'élément | `ItemType` | — | `Word`, `Expression`, `Chunk` (bloc de phrase), `GrammarRule`, `Dialogue` |
| Exemple | `Example` | `examples` | Phrase d'exemple avec traduction |
| Média | `Media` | `media` | Image avec source et licence |
| Mini-cours | `Lesson` | `lessons` | Explication bilingue d'une notion |
| Exercice | `Exercise` | `exercises` | Question écrite : `ExerciseType` `MultipleChoice` (QCM), `FillBlank` (phrase à compléter, « ___ »), `Translation` (sens `TranslationDirection` `FrToEn` / `EnToFr`), `Reorder` (mots à remettre dans l'ordre) ; liée à des éléments (`item_ids`) et à un mini-cours |
| Source d'immersion | `ImmersionSource` | `immersion_sources` | Vidéo, podcast, article |
| Statut de contenu | `ContentStatus` | — | `PendingReview` (« à vérifier »), `Validated`, `Rejected` |
| Origine du contenu | `ContentSource` | — | `Manual`, `Ai`, `Immersion` |
| Prononciation à vérifier | `PronunciationCheckNeeded` | — | Drapeau sur un élément piégeux (*read*, *live*) |
| Enregistrement humain | `HumanAudioUrl` | — | Lien vers un fichier audio de `upload.wikimedia.org`, joué à la place de la synthèse à vitesse normale |
| Image d'un élément | `ImageUrl`, `ImageCredit` | `items` | Photo de `upload.wikimedia.org` (jpg, png, webp, gif, svg) avec son crédit obligatoire (auteur et licence), ou image envoyée ; montrée à la présentation, sur la carte « produire » et en vignette dans le thème |
| Image d'un mini-cours, d'un exercice | `ImageUrl`, `ImageCredit` | `lessons`, `exercises` | Même règle que pour un élément ; montrée en tête du mini-cours et sous l'énoncé de la question |
| Image envoyée | `MediaService`, `MediaController` | volume `englishbridge-media` | Image JPEG, PNG, WebP ou GIF (5 Mo au plus) envoyée depuis l'administration, servie par l'API à `/api/media/<nom>` ; crédit facultatif |
| Piège de l'apprenant | `LearnerMistake` | `learner_mistakes` | Erreur relevée par l'IA dans une rédaction ou une conversation (texte fautif → correction), comptée à chaque répétition ; affichée dans « Mes pièges » et regroupée, sans identifier personne, pour que l'IA enrichisse le domaine « Faux amis et pièges » |
| Mode audio | `AudioPage` | — | Écoute sans écran d'éléments déjà vus : question, silence pour répondre à voix haute, réponse (deux fois), exemple ; ne note aucune carte |
| Ressource d'immersion | `ImmersionResource` | `immersion_resources` | Vidéo, podcast, article ou texte en anglais rattaché à un thème et à un niveau, ajouté par l'IA et validé dans la file « À vérifier » |
| Mot gardé | `SavedWord` | `saved_words` | Mot cliqué par l'apprenant dans une ressource, avec sa phrase ; rattaché à un élément (ses cartes entrent en révision) ou en attente qu'il existe |
| Accent | `Accent` (TS) | — | `en-GB` (britannique, par défaut) ou `en-US` ; mémorisé dans le navigateur pour l'instant |
| Catalogue | `CatalogDomainDto`, `CatalogThemeDto` | — | Domaines et thèmes actifs avec le nombre d'éléments et de mini-cours validés par niveau |

## Progression

| Terme (français) | Code (C# / TS) | Table | Remarques |
| --- | --- | --- | --- |
| Carte de révision | `ReviewCard` | `review_cards` | Une par élément et par compétence |
| Compétence | `Skill` | — | `Recognize` (reconnaître), `Produce` (produire), `Listen` (écouter), `Speak` (prononcer) |
| Note de révision | `ReviewRating` | — | `Again` (à revoir), `Hard` (difficile), `Good` (bien), `Easy` (facile) |
| Réponse en révision | `ReviewLog` | `review_logs` | Date, note, temps de réponse, état avant et après ; jamais modifiée |
| État FSRS d'une carte | `CardState` | — | `Learning` (étapes 1 et 10 min), `Review` (intervalles en jours), `Relearning` (oubliée) |
| État d'acquisition | `MasteryState` | — | `New` (nouveau), `Learning` (en apprentissage), `Acquired` (acquis), `Mastered` (maîtrisé) ; déduit de la plus faible stabilité FSRS des cartes « reconnaître » et « produire » de l'élément (la carte « écouter » n'y compte pas) (seuils `Learning:AcquiredDays`, `Learning:MasteredDays`) |
| Session quotidienne | `StudySession…` (`StudySessionService`, `StudySessionDto`) | — | Pas de table : la file du jour est recalculée à chaque appel. `Session` est évité en C# (collision de nom) |
| Carte « écouter » | `Skill.Listen` | `review_cards` | L'audio se lance seul, sans texte ; on tape ce qu'on entend. Affichée comme « produire » si aucun audio n'est possible |
| Révision à la demande | `Practice…` (`PracticeService`, `PracticeScope`) | `review_logs` (`Origin` = `Practice`) | Page « Réviser » : un thème, un niveau ou les erreurs récentes (dernière réponse « à revoir » depuis 14 jours) ; cartes déjà vues, 20 au plus, hors plafond du jour |
| Carte « dire » | `Skill.Speak`, `SpeakCard` | `review_cards` (`skill` = `Speak`) | L'anglais affiché et écouté, répété au micro ; compris si une transcription de la reconnaissance vocale correspond. Sans reconnaissance : auto-évaluation. Ne compte pas pour « acquis » |
| Rappel | `ReminderSettings`, `ReminderService` | `reminder_settings` | Notification quotidienne à l'heure locale choisie, jours au choix ; sautée si une carte a déjà été répondue dans la journée ou s'il n'y a rien à faire |
| Dictée | `DictationDiff`, `WritingService.DictationAsync` | — | Page « Écrire » : 10 phrases des exemples des éléments vus, écoutées puis tapées ; corrigées mot à mot. Phrase fausse : carte « écouter » notée « À revoir » (`Origin` = `Writing`) |
| Défi de la semaine | `WeeklyChallenges`, `ChallengeService`, `ChallengeDto` | — | Trois défis du lundi au dimanche (oral : répliques dans une situation ; écrit : rédaction sur un sujet ; régularité : 5 jours de pratique), choisis selon le numéro de la semaine et le niveau travaillé, calculés à partir de l'activité |
| Conversation | `Conversation`, `ConversationService`, `IConversationPartner`, `ConversationScenarios` | `conversations` | Page « Parler » : échange avec l'IA dans une situation (4 par niveau). Chaque réplique de l'apprenant est corrigée ; une correction qui est un élément publié renvoie sa carte « produire » en révision (`Origin` = `Chat`). 20 répliques au plus |
| Rédaction | `Writing`, `WritingService`, `IWritingCorrector` | `writings` | Texte de 10 à 300 mots sur un sujet du niveau ou libre, corrigé par Claude : erreurs expliquées, version corrigée, version plus naturelle, niveau estimé. Une correction qui est un élément publié renvoie sa carte « produire » en révision |
| Bilan de la semaine (notification) | `ReminderComposer.Report` | — | Envoyé le lundi à l'heure du rappel ; rien si la semaine est vide |
| Appareil abonné | `PushSubscription` | `push_subscriptions` | Abonnement Web Push d'un navigateur ; supprimé quand le service push répond 404 ou 410 |
| Test de positionnement | `TestKind.Placement`, `PlacementService` | `test_results` | Par paliers de 10 questions à partir de l'A1 (un passage par palier) ; s'arrête au premier palier raté, qui devient le niveau de départ. Ne crée aucune carte |
| Test de niveau | `TestKind.Level`, `LevelService` | `test_results` | Ouvert quand tous les thèmes du niveau sont validés ; 30 questions, 80 % pour **valider le niveau** |
| Porte des niveaux | `LevelGate` | — | La session ne présente rien de nouveau sous le niveau de départ, ni au-delà du premier niveau non validé (le thème choisi passe outre) |
| Tableau de bord | `Dashboard…` (`DashboardService`, `DashboardDto`) | — | Page « Progression » ; pas de table, calculé à la demande depuis les réponses, cartes et passages |
| Série de jours | `CurrentStreak`, `RecordStreak` | — | Jours consécutifs avec au moins une réponse ou un test terminé ; reste intacte tant qu'aujourd'hui n'est pas fait |
| Niveau actuel | `LevelStanding.CurrentLevel` | — | Plus haut niveau atteint avec au moins `Tests:AcquiredShare` % d'éléments acquis, jamais sous le niveau de départ |
| Point faible | `WeakItemDto` | — | Élément le plus souvent noté « À revoir » sur 30 jours |
| Thème en cours | `LearningFocus` | `learning_focus` | Thème et niveau choisis par « Apprendre ce niveau » ; oublié une fois épuisé |
| Type de test | `TestKind` | — | `SessionQuiz` (mini-quiz du jour), `ThemeEnd` (fin de thème), `Placement` et `Level` (plus tard) |
| Résultat de test | `TestResult` | `test_results` | Un passage : instantané des questions (`TestQuestion`) et des réponses, note, réussite ; « test » désigne le passage, pas une table de modèles |
| Question | `TestQuestion`, `QuestionDto` | — | Composée par `QuestionBuilder` : `QuestionSource` `ItemMeaning` (« que veut dire… »), `ItemProduce` (« comment dit-on… »), `Exercise` ; `QuestionFormat` `Choice`, `Typed`, `Reorder` |
| Origine d'une réponse | `ReviewOrigin` | — | Colonne `origin` de `review_logs` : `Session` ou `Test` (élément raté dans un test, hors quotas du jour) |
| Mini-cours vu | `LessonView` | `lesson_views` | Le mini-cours n'est plus présenté dans la session |
| Erreur relevée | `ErrorLogEntry` | `error_log` | Écrit, oral ou conversation, avec correction |
| Thème validé | `ThemeValidation` | — | ≥ 80 % d'éléments acquis + test de fin de thème réussi |

## Administration

| Terme (français) | Code (C# / TS) | Table | Remarques |
| --- | --- | --- | --- |
| Journal des actions | `AuditLog` | `audit_log` | Qui a écrit quoi, avant / après |
| Réglages de la plateforme | `PlatformSettings` | `platform_settings` | Une seule ligne, modifiable dans Administration > Réglages : accès de l'IA, nouveaux mots et révisions par jour, accent par défaut, limites quotidiennes de l'IA ; une valeur absente laisse la configuration du serveur s'appliquer |
| Acteur | `ActorType` | — | `User`, `Ai`, `System` |
| File de validation | `ReviewService`, `AdminReviewController` | — | Vue sur les éléments, mini-cours et exercices `PendingReview` ou `Rejected` (pas une table) ; écran « À valider » |
| Type d'entrée de la file | `ReviewKind` | — | `Item`, `Lesson`, `Exercise` |
| Jeton d'accès IA | `AiAccessToken` | `ai_access_tokens` | Révocable |
| Paramètres | `Settings` | `settings` | Durée de session, plafond de révisions, seuils, accent |
| Apprenant / Administrateur | rôles `Learner` / `Admin` | — | |
| Charte éditoriale | `EditorialGuide`, outil `get_editorial_guide` | — | Programme, méthode, liste de contrôle et exemples de référence servis à l'IA par le serveur MCP |
| État d'avancement | `CoverageThemeDto`, `CoverageTargets` | — | Contenu de chaque thème à un niveau comparé au volume visé (15 éléments, 1 mini-cours, 8 exercices, 1 ressource) |
| Motif de rejet | `RejectionReason` | colonne `rejection_reason` | Raison donnée par l'administrateur en rejetant un contenu, lue par l'IA (`list_rejections`) |
| Lien de réinitialisation | `PasswordResetToken`, `PasswordResetService` | `password_reset_tokens` | Lien « mot de passe oublié » envoyé par e-mail : valable une heure, à usage unique ; seul le hachage du jeton est gardé |
