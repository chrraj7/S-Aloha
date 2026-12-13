#!/bin/sh
# Installation of the S-Aloha inventory agent on Linux x64 (CFG-63), as root, from the
# folder of the archive:
#   sudo ./install.sh --server https://saloha.example.org --token sae_… [--ca /path/ca.pem]
# The agent runs under the "saloha-agent" system account; its enrolment token is cleared from
# /etc/saloha-agent/agent.json as soon as enrolment succeeds. To uninstall:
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
    *) echo "Unknown option: $1" >&2; exit 2 ;;
  esac
done

[ "$(id -u)" -eq 0 ] || { echo "Run as root." >&2; exit 1; }
case "$SERVER" in
  https://*) ;;
  *) echo "S-Aloha HTTPS address required (--server https://…): the agent refuses http://." >&2; exit 2 ;;
esac
[ -n "$TOKEN" ] || { echo "Enrolment token required (--token sae_…)." >&2; exit 2; }
case "$SERVER$TOKEN" in
  *'"'* | *'\'* | *' '*) echo "Invalid address or token." >&2; exit 2 ;;
esac
[ -z "$CA" ] || [ -r "$CA" ] || { echo "Authority not found: $CA" >&2; exit 2; }

here=$(cd "$(dirname "$0")" && pwd)

# Dedicated system account, without a shell or a home directory.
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

# Configuration readable by the agent's account only, which will clear the token from it.
umask 077
printf '{\n  "server": "%s",\n  "enrollmentToken": "%s"%s\n}\n' "$SERVER" "$TOKEN" "$caline" > /etc/saloha-agent/agent.json
chown saloha-agent:saloha-agent /etc/saloha-agent/agent.json
chmod 0600 /etc/saloha-agent/agent.json

install -m 0644 "$here/saloha-agent.tmpfiles" /etc/tmpfiles.d/saloha-agent.conf
systemd-tmpfiles --create /etc/tmpfiles.d/saloha-agent.conf || true
install -m 0644 "$here/saloha-agent.service" /etc/systemd/system/saloha-agent.service
systemctl daemon-reload
systemctl enable --now saloha-agent

echo "Inventory agent installed and started. Log: journalctl -u saloha-agent"
