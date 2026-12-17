-- Crée la base locale d'EnglishBridge sur l'instance PostgreSQL 16 déjà installée.
-- À exécuter une seule fois avec un compte administrateur, par exemple :
--   psql -U postgres -f scripts/create-local-database.sql
-- Remplacer <mot-de-passe> avant exécution ; ne jamais commiter la version remplie.
-- CREATEDB permet aux tests de créer puis supprimer leurs bases temporaires.

CREATE ROLE englishbridge LOGIN PASSWORD '<mot-de-passe>' CREATEDB;
CREATE DATABASE englishbridge OWNER englishbridge;
