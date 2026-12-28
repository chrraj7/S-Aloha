#!/usr/bin/env bash
# Construit les images et les pousse sur ghcr.io (registre déjà connecté).
#   VERSION=… COMMIT=… bash scripts/publier-images.sh <tag> [<tag>…]
#   bash scripts/publier-images.sh --sans-envoi        # construit seulement, sans version ni tag
# VERSION : affichée par Administration › Santé (ADM-21) et portée en étiquette OCI.
# Appelé par .github/workflows/publication.yml (version : vX.Y.Z et latest) et par
# ci.yml : à chaque push sur main (développement : edge), et sans envoi sur chaque pull request.
#
# Les constructions sont menées de front ; l'envoi ne commence qu'une fois TOUTES réussies :
# une image qui ne se construit pas ne laisse pas sur le registre un jeu de versions mêlées.
set -euo pipefail
if [ "${1:-}" = --sans-envoi ]; then
  envoi=non; VERSION=0.0.0-essai; COMMIT=${COMMIT:-inconnu}; set -- essai
else
  envoi=oui
fi
: "${VERSION:?VERSION manquante}" "${COMMIT:?COMMIT manquant}"
[ $# -gt 0 ] || { echo "Usage : $0 <tag> [<tag>…] | --sans-envoi" >&2; exit 2; }
prefixe=ghcr.io/tafarina-project/tafarina
source=https://github.com/tafarina-project/tafarina
images=(api:backend web:frontend annuaire-demo:demo/annuaire features:features/Tafarina.Features mcp:features/Tafarina.Mcp)
journaux=$(mktemp -d)
trap 'rm -rf "$journaux"' EXIT

construire() {  # <nom> <dossier> <tag>…
  local nom=$1 dossier=$2 etiquettes=() tag
  shift 2
  for tag in "$@"; do etiquettes+=(-t "$prefixe-$nom:$tag"); done
  docker build "$dossier" \
    --build-arg VERSION="${VERSION#v}" --build-arg COMMIT="$COMMIT" \
    --label org.opencontainers.image.source="$source" \
    --label org.opencontainers.image.version="$VERSION" \
    --label org.opencontainers.image.revision="$COMMIT" \
    --label org.opencontainers.image.licenses=AGPL-3.0-or-later \
    "${etiquettes[@]}"
}

declare -A pid
for image in "${images[@]}"; do
  construire "${image%%:*}" "${image#*:}" "$@" > "$journaux/${image%%:*}" 2>&1 &
  pid[${image%%:*}]=$!
done
echec=0
for image in "${images[@]}"; do
  nom=${image%%:*}
  if wait "${pid[$nom]}"; then
    echo "✔ $nom construite"
  else
    echec=1
    echo "::error::L'image $nom ne se construit pas :"
    cat "$journaux/$nom"
  fi
done
[ "$echec" = 0 ] || { echo "Rien n'est envoyé." >&2; exit 1; }
[ "$envoi" = oui ] || exit 0

for image in "${images[@]}"; do
  for tag in "$@"; do docker push "$prefixe-${image%%:*}:$tag"; done
done
