# ADR-0020 — Attachments on S3-compatible storage, emails through a configurable SMTP

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-10-23
- **Status**: accepted on 2026-10-23
- **Decision-maker**: Leipa

## Context

Workstream F7 brings together attachments ([SOC-25](../reference/business-rules.md#8-notifications))
and email notifications ([SOC-22](../reference/business-rules.md#8-notifications)).
Two questions remained open: where to store the files (database, mounted volume, object
storage) and how to reach the organisation's mail server.

## Decision

1. **Attachments** in **S3-compatible object storage**, Garage as the reference
   (self-hostable, light, replicable); any service that speaks S3 will do (MinIO, Ceph,
   a hosting provider's offer). The database keeps only the description of the file.
2. **Emails** through a **configurable SMTP server**: the organisation's or a relay,
   unencrypted, with STARTTLS or TLS, with or without authentication.
3. Both are set in the **administration console** (Administration › Mail and
   storage), not in the configuration files: address, account, sender, bucket,
   maximum size, with a **test** of each. The secrets (SMTP password, S3 secret
   key) are encrypted by the existing vault (`Discovery:VaultKey`), never returned
   by the API; each change is recorded in the audit log.
4. Switched off by default: without settings, the platform works as before (notifications
   in the application, no attachment).

## Consequences

- Two dependencies: MailKit (SMTP) and the AWS SDK for S3, set up for compatible
  storage (path-style addressing, checksums only when the operation requires them).
- Two settings tables of one row each; the vault key now also protects these
  secrets: losing it means entering them again.
- The operator supplies the storage (a Garage service next to the API, its bucket and its
  key) and an SMTP access; the Health page says whether each is switched on.
- The backup now includes the bucket, in addition to the database.

## Alternatives considered

- **Files in the database** (binary column) — set aside: bloated backups and database, slower
  reads, no independent replication.
- **Mounted volume** — set aside: ties the API to a disk, hinders several instances and
  the orchestrator; S3 works as well in compose as in Kubernetes.
- **Settings in `appsettings.json` or the environment** — set aside: each change
  would require a redeployment; the Admin must be able to set and test them themselves.
