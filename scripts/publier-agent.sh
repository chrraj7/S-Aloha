#!/usr/bin/env bash
# Construit les archives de l'agent d'inventaire (CFG-64) et leurs sommes SHA-256 :
#   bash scripts/publier-agent.sh <version> <dossier>
#   bash scripts/publier-agent.sh v1.2.0 publication
# Produit dans <dossier> :
#   saloha-agent-<version>-linux-x64.tar.gz  binaire, install.sh, unité systemd, règle tmpfiles
#   saloha-agent-<version>-win-x64.zip       saloha-agent.exe, install.ps1
#   SHA256SUMS                               sommes des deux archives (sha256sum -c SHA256SUMS)
# Chaque archive porte aussi LICENSE et le README de l'agent. Lancé par
# .github/workflows/agent.yml ; utilisable tel quel en local (SDK .NET 10, tar, python3).
set -euo pipefail

version=${1:?version attendue (v1.2.0 ou 1.2.0)}
sortie=${2:?dossier de sortie attendu}
version=${version#v}
[[ "$version" =~ ^[0-9]+\.[0-9]+\.[0-9]+([-+][0-9A-Za-z.-]+)?$ ]] || { echo "Version illisible : $version" >&2; exit 2; }

racine=$(cd "$(dirname "$0")/.." && pwd)
travail=$(mktemp -d)
trap 'rm -rf "$travail"' EXIT
mkdir -p "$sortie"
sortie=$(cd "$sortie" && pwd)

for rid in linux-x64 win-x64; do
  nom="saloha-agent-$version-$rid"
  dossier="$travail/$nom"
  dotnet publish "$racine/agent/SAloha.Agent" -c Release -r "$rid" -p:Version="$version" -o "$travail/binaire-$rid" -nologo -v q
  mkdir -p "$dossier"
  cp "$racine/LICENSE" "$racine/agent/README.md" "$dossier/"
  if [ "$rid" = linux-x64 ]; then
    cp "$travail/binaire-$rid/saloha-agent" "$dossier/"
    cp "$racine/agent/install/linux/install.sh" "$racine/agent/install/linux/saloha-agent.service" \
       "$racine/agent/install/linux/saloha-agent.tmpfiles" "$dossier/"
    chmod 0644 "$dossier"/*
    chmod 0755 "$dossier" "$dossier/saloha-agent" "$dossier/install.sh"
    tar -C "$travail" --owner=0 --group=0 --numeric-owner -czf "$sortie/$nom.tar.gz" "$nom"
  else
    cp "$travail/binaire-$rid/saloha-agent.exe" "$racine/agent/install/windows/install.ps1" "$dossier/"
    (cd "$travail" && python3 -m zipfile -c "$sortie/$nom.zip" "$nom")
  fi
done

(cd "$sortie" && sha256sum "saloha-agent-$version-linux-x64.tar.gz" "saloha-agent-$version-win-x64.zip" > SHA256SUMS && cat SHA256SUMS)
