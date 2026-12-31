#!/usr/bin/env bash
# Sauvegarde de la base EnglishBridge (format personnalisé de pg_dump) et des images envoyées (volume
# englishbridge-media, archive .tar.gz), à lancer chaque semaine par cron.
# Garde les 8 dernières sauvegardes (environ deux mois).
#
#   PG_CONTAINER=<conteneur-postgres> deploy/backup.sh
#
# Variables (valeurs par défaut entre parenthèses) :
#   PG_CONTAINER  nom du conteneur PostgreSQL (obligatoire)
#   PG_USER       utilisateur pour pg_dump dans le conteneur (englishbridge, propriétaire de la base)
#   DB_NAME       base à sauvegarder (englishbridge)
#   BACKUP_DIR    dossier des sauvegardes sur l'hôte (/var/backups/englishbridge)
#   KEEP          nombre de sauvegardes conservées (8)
#   MEDIA_VOLUME  volume Docker des images (englishbridge-media) ; ignoré s'il n'existe pas
# Restauration : voir docs/DEPLOIEMENT.md.
set -euo pipefail

: "${PG_CONTAINER:?Définir PG_CONTAINER (nom du conteneur PostgreSQL)}"
PG_USER="${PG_USER:-englishbridge}"
DB_NAME="${DB_NAME:-englishbridge}"
BACKUP_DIR="${BACKUP_DIR:-/var/backups/englishbridge}"
KEEP="${KEEP:-8}"
MEDIA_VOLUME="${MEDIA_VOLUME:-englishbridge-media}"

umask 077
mkdir -p "$BACKUP_DIR"

stamp="$(date -u +%Y%m%d-%H%M%S)"
target="$BACKUP_DIR/$DB_NAME-$stamp.dump"
partial="$target.partial"
media_target="$BACKUP_DIR/media-$stamp.tar.gz"
trap 'rm -f "$partial" "$media_target.partial"' EXIT

docker exec "$PG_CONTAINER" pg_dump -U "$PG_USER" -d "$DB_NAME" --format=custom --no-owner > "$partial"
mv "$partial" "$target"
echo "Sauvegarde : $target ($(du -h "$target" | cut -f1))"

# Images : archivées avec tar depuis l'image de l'API (déjà présente sur l'hôte, aucun téléchargement).
if docker volume inspect "$MEDIA_VOLUME" > /dev/null 2>&1; then
  docker run --rm --entrypoint tar -v "$MEDIA_VOLUME":/media:ro englishbridge-api:latest -czf - -C /media . > "$media_target.partial"
  mv "$media_target.partial" "$media_target"
  echo "Images : $media_target ($(du -h "$media_target" | cut -f1))"
fi

# Rotation : on ne garde que les KEEP plus récentes (les noms se trient par date).
mapfile -t old < <(ls -1 "$BACKUP_DIR"/"$DB_NAME"-*.dump 2>/dev/null | sort -r | tail -n +"$((KEEP + 1))")
mapfile -t -O "${#old[@]}" old < <(ls -1 "$BACKUP_DIR"/media-*.tar.gz 2>/dev/null | sort -r | tail -n +"$((KEEP + 1))")
for file in "${old[@]}"; do
  rm -f -- "$file"
  echo "Supprimée : $file"
done
