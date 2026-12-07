#!/bin/sh
# Installation de l'agent d'inventaire S-Aloha sous Linux x64 (CFG-63), en root, depuis le
# dossier de l'archive :
#   sudo ./install.sh --server https://saloha.exemple.org --token sae_… [--ca /chemin/ca.pem]
# L'agent tourne sous le compte système « saloha-agent » ; son jeton d'enrôlement est effacé de
# /etc/saloha-agent/agent.json dès l'enrôlement réussi. Désinstaller :
#   systemctl disable --now saloha-agent && rm -rf /opt/saloha-agent /etc/saloha-agent \
#     /var/lib/saloha-agent /etc/systemd/system/saloha-agent.service /etc/tmpfiles.d/saloha-agent.conf
set -eu

SERVER=""
TOKEN=""
CA=""
while [ $# -gt 0 ]; do
  case "$1" in
    --server) SERVER=${2:-}; shift 2 ;;
    --token) TOKEN=${2:-}; shift 2 ;;
    --ca) CA=${2:-}; shift 2 ;;
    *) echo "Option inconnue : $1" >&2; exit 2 ;;
  esac
done

[ "$(id -u)" -eq 0 ] || { echo "À lancer en root." >&2; exit 1; }
case "$SERVER" in
  https://*) ;;
  *) echo "Adresse HTTPS de S-Aloha requise (--server https://…) : l'agent refuse http://." >&2; exit 2 ;;
esac
[ -n "$TOKEN" ] || { echo "Jeton d'enrôlement requis (--token sae_…)." >&2; exit 2; }
case "$SERVER$TOKEN" in
  *'"'* | *'\'* | *' '*) echo "Adresse ou jeton invalide." >&2; exit 2 ;;
esac
[ -z "$CA" ] || [ -r "$CA" ] || { echo "Autorité introuvable : $CA" >&2; exit 2; }

here=$(cd "$(dirname "$0")" && pwd)

# Compte système dédié, sans shell ni répertoire personnel.
getent passwd saloha-agent >/dev/null 2>&1 ||
  useradd --system --no-create-home --home-dir /nonexistent --shell /usr/sbin/nologin saloha-agent

install -d -m 0755 /opt/saloha-agent
install -m 0755 "$here/saloha-agent" /opt/saloha-agent/saloha-agent
install -d -m 0700 -o saloha-agent -g saloha-agent /etc/saloha-agent /var/lib/saloha-agent

caline=""
if [ -n "$CA" ]; then
  install -m 0644 "$CA" /etc/saloha-agent/ca.pem
  caline=',
  "caFile": "/etc/saloha-agent/ca.pem"'
fi

# Configuration lisible du seul compte de l'agent, qui en effacera le jeton.
umask 077
printf '{\n  "server": "%s",\n  "enrollmentToken": "%s"%s\n}\n' "$SERVER" "$TOKEN" "$caline" > /etc/saloha-agent/agent.json
chown saloha-agent:saloha-agent /etc/saloha-agent/agent.json
chmod 0600 /etc/saloha-agent/agent.json

install -m 0644 "$here/saloha-agent.tmpfiles" /etc/tmpfiles.d/saloha-agent.conf
systemd-tmpfiles --create /etc/tmpfiles.d/saloha-agent.conf || true
install -m 0644 "$here/saloha-agent.service" /etc/systemd/system/saloha-agent.service
systemctl daemon-reload
systemctl enable --now saloha-agent

echo "Agent d'inventaire installé et démarré. Journal : journalctl -u saloha-agent"
