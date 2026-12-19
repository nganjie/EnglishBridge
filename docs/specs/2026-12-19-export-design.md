# Design — Export

Date : 2026-12-19
Statut : Implémentée — validée par délégation (le propriétaire a demandé le 2026-12-19 de réaliser les fonctionnalités 25 à 29 sans son aval)

## Besoin

Pouvoir récupérer tout le contenu de la plateforme, et pour chaque apprenant ses propres données, dans un fichier lisible (cahier des charges : export). C'est une sauvegarde lisible, en plus de la sauvegarde hebdomadaire de la base.

## Décisions

| # | Décision |
| --- | --- |
| EX1 | L'administrateur télécharge tout le contenu **validé** au format de l'import (`GET /api/admin/export`) : domaines, thèmes, éléments, mini-cours, exercices et ressources d'immersion. Le fichier se réimporte tel quel ; un second import ne crée rien (tout est « déjà présent »). |
| EX2 | Le format de l'import gagne `resources` par thème (nature, niveau, titre, lien, source, résumé, texte, durée). Une ressource est ignorée si une autre a le même titre au même niveau dans le thème. Le rapport compte les ressources créées. |
| EX3 | Les exercices sont exportés avec leurs liens par texte anglais de l'élément et par titre du mini-cours, comme à l'import. Le contenu « à vérifier » ou rejeté n'est pas exporté. |
| EX4 | Chaque apprenant télécharge ses propres données (`GET /api/account/export`) : profil, cartes de révision, tests, écrits, conversations, erreurs et mots gardés. Les éléments et thèmes sont donnés par leur texte, pas par leur identifiant. |
| EX5 | Le navigateur enregistre un fichier JSON daté : `englishbridge-contenu-AAAA-MM-JJ.json` (page Import de l'administration) et `englishbridge-mes-donnees-AAAA-MM-JJ.json` (Profil > Session et compte). |
