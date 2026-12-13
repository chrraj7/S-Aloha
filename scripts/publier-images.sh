#!/usr/bin/env bash
# Builds and pushes the images to ghcr.io (registry already signed in).
#   VERSION=… COMMIT=… bash scripts/publier-images.sh <tag> [<tag>…]
# VERSION: shown by Administration › Health (ADM-21) and carried as an OCI label.
# Called by .github/workflows/publication.yml (version: vX.Y.Z and latest) and by
# ci.yml at each push to main (development: edge) and to pub/en (English edition: edge-en).
set -euo pipefail
: "${VERSION:?VERSION missing}" "${COMMIT:?COMMIT missing}"
[ $# -gt 0 ] || { echo "Usage: $0 <tag> [<tag>…]" >&2; exit 2; }
prefixe=ghcr.io/chrraj7/s-aloha
source=https://github.com/chrraj7/S-Aloha
for image in api:backend web:frontend annuaire-demo:demo/annuaire features:features/SAloha.Features mcp:features/SAloha.Mcp; do
  nom=${image%%:*}; dossier=${image#*:}
  etiquettes=()
  for tag in "$@"; do etiquettes+=(-t "$prefixe-$nom:$tag"); done
  docker build "$dossier" \
    --build-arg VERSION="${VERSION#v}" --build-arg COMMIT="$COMMIT" \
    --label org.opencontainers.image.source="$source" \
    --label org.opencontainers.image.version="$VERSION" \
    --label org.opencontainers.image.revision="$COMMIT" \
    --label org.opencontainers.image.licenses=AGPL-3.0-or-later \
    "${etiquettes[@]}"
  for tag in "$@"; do docker push "$prefixe-$nom:$tag"; done
done
