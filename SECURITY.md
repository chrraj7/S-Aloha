# Security policy

## Reporting a vulnerability

**Do not open a public issue.** Use GitHub's private reporting:
**Security** tab → **Report a vulnerability**
([direct link](https://github.com/chrraj7/S-Aloha/security/advisories/new)).

Give the affected version or commit, the steps to reproduce and the estimated impact.
You will receive an acknowledgement within 7 days; the fix and the security advisory are
published together, with your consent for mentioning your name.

## Supported versions

Only the `main` branch receives security fixes. The English edition (`pub/en`) receives
them when they are carried over from `main`.

## Before going to production

The supplied configuration is meant for evaluation (sample secrets, neither LDAPS nor
HTTPS). Follow the [hardening checklist](docs/reference/securite.md#points-de-durcissement-avant-production).
