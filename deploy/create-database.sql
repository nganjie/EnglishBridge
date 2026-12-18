-- Base et utilisateur dédiés à EnglishBridge dans le conteneur PostgreSQL existant (PostgreSQL 16).
-- À lancer une seule fois, en superutilisateur, en remplaçant le mot de passe :
--   docker exec -i <conteneur-postgres> psql -U <superutilisateur> -d <base-existante> \
--     -v ON_ERROR_STOP=1 -v password="'$EB_DB_PASSWORD'" < deploy/create-database.sql
-- (procédure complète : docs/DEPLOIEMENT.md, étape 3)
-- L'utilisateur ne peut ni créer de base ni de rôle, et n'a aucun droit sur les autres bases.
-- Les tables sont créées par l'API à son démarrage (migrations).

CREATE ROLE englishbridge LOGIN PASSWORD :password NOSUPERUSER NOCREATEDB NOCREATEROLE;
CREATE DATABASE englishbridge OWNER englishbridge ENCODING 'UTF8' TEMPLATE template0;
REVOKE ALL ON DATABASE englishbridge FROM PUBLIC;

\connect englishbridge
REVOKE ALL ON SCHEMA public FROM PUBLIC;
ALTER SCHEMA public OWNER TO englishbridge;
