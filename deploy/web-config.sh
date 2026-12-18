#!/bin/sh
# Écrit la configuration lue par l'application avant son démarrage (core/runtime-config.ts).
set -eu
: "${API_URL:?API_URL est obligatoire (adresse de l'API, par exemple https://api.example.com)}"
printf '{"api_url":"%s"}\n' "$API_URL" > /usr/share/nginx/html/config.json
