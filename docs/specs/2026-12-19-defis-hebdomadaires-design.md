# Design — Défis hebdomadaires

Date : 2026-12-19
Statut : Implémentée — validée par délégation (le propriétaire a demandé, le 2026-12-19, de réaliser les fonctionnalités suivantes sans attendre son aval)

## Besoin

Cahier des charges : chaque semaine, un objectif concret qui fait pratiquer la langue en situation (parler de son week-end, écrire un e-mail…), en plus de la révision quotidienne.

## Décisions

| # | Sujet | Décision |
| --- | --- | --- |
| DH1 | Défis de la semaine | Trois défis par semaine (du lundi au dimanche, dans le fuseau du navigateur) : un défi **oral** (tenir une conversation dans une situation donnée), un défi **écrit** (une rédaction sur un sujet donné) et un défi de **régularité** (pratiquer un nombre de jours). |
| DH2 | Choix | Au niveau travaillé de l'apprenant, la situation et le sujet changent chaque semaine (tour des 4 situations et des 5 sujets du niveau, selon le numéro de la semaine). Le même apprenant voit donc les mêmes défis toute la semaine, sans rien stocker. |
| DH3 | Objectifs | Oral : 6 répliques en A1, puis 2 de plus par niveau (16 en C2), dans la situation du défi. Écrit : une rédaction sur le sujet du défi d'au moins la longueur conseillée du sujet. Régularité : 5 jours de pratique (session, révision, test, rédaction ou conversation). |
| DH4 | Progression | Calculée à partir de l'activité déjà enregistrée (cartes notées, tests, rédactions, conversations) : pas de nouvelle table. Un défi est réussi dès que l'objectif est atteint dans la semaine. |
| DH5 | Affichage | Section « Défis de la semaine » en tête de la page Progression : pour chaque défi, son titre, sa consigne, une barre de progression et un bouton qui ouvre la bonne page (la situation dans « Parler », le sujet dans « Écrire », la session). Les jours restants de la semaine sont indiqués. |
| DH6 | Semaine passée | La section rappelle le résultat de la semaine précédente (« La semaine dernière : 2 défis sur 3 »). |
| DH7 | Sans IA | Si les conversations et la correction ne sont pas activées sur le serveur, les défis oral et écrit sont affichés comme indisponibles ; le défi de régularité reste. |

## Hors périmètre

- Points, badges ou classement entre apprenants.
- Défis de prononciation notés : la reconnaissance vocale du navigateur ne donne pas de note fiable.
