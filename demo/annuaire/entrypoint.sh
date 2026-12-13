#!/usr/bin/env bash
# Provisions the domain on first start (empty /data volume), then creates
# the S-Aloha groups, the service account and the demo accounts if they are
# missing. Idempotent: a restart touches nothing that exists.
#
# Variables: AD_REALM, AD_DOMAIN, AD_ADMIN_PASSWORD, SVC_PASSWORD,
#            DEMO_ADMIN_PASSWORD, DEMO_MANAGER_PASSWORD, DEMO_USER_PASSWORD
set -euo pipefail

CONF=/data/etc/smb.conf

if [ ! -f /data/private/sam.ldb ]; then
  echo ">> Provisioning the domain $AD_REALM"
  samba-tool domain provision \
    --targetdir=/data \
    --realm="$AD_REALM" --domain="$AD_DOMAIN" \
    --server-role=dc --dns-backend=SAMBA_INTERNAL \
    --adminpass="$AD_ADMIN_PASSWORD"
fi

# Simple bind without TLS allowed: S-Aloha's evaluation configuration
# queries the directory over LDAP 389 (see docs/reference/security.md). The
# provisioning does not write this option: it is set in [global].
# Dynamic DNS updates are switched off: the DC's internal DNS already holds
# its records, and nobody else queries it.
grep -q 'ldap server require strong auth' "$CONF" || sed -i '/^\[global\]/a\
\tldap server require strong auth = no\
\tdns update command = /bin/true' "$CONF"

st() { samba-tool "$@" -s "$CONF" -H /data/private/sam.ldb; }

ensure_group() {
  st group show "$1" >/dev/null 2>&1 || st group add "$1"
}

# ensure_user <account> <first name> <last name> <password> [group]
ensure_user() {
  if ! st user show "$1" >/dev/null 2>&1; then
    # CN = account name, for a predictable DN (CN=svc-saloha,CN=Users,…).
    st user create "$1" "$4" --given-name="$2" --surname="$3" --use-username-as-cn
    st user setexpiry "$1" --noexpiry
  fi
  if [ -n "${5:-}" ]; then
    st group addmembers "$5" "$1" >/dev/null 2>&1 || true
  fi
}

ensure_group GRP-SALOHA-ADMINS
ensure_group GRP-SALOHA-MANAGERS
ensure_group GRP-SALOHA-USERS

ensure_user svc-saloha  Service S-Aloha "$SVC_PASSWORD"
ensure_user demo.admin   Alice  Admin    "$DEMO_ADMIN_PASSWORD"   GRP-SALOHA-ADMINS
ensure_user demo.manager Marc   Manager  "$DEMO_MANAGER_PASSWORD" GRP-SALOHA-MANAGERS
ensure_user demo.user    Ursula User        "$DEMO_USER_PASSWORD" GRP-SALOHA-USERS

echo ">> Directory ready"
exec samba -i -s "$CONF" --debug-stdout
