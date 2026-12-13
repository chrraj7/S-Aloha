# ADR-0009 — A public demo mode, with its own Active Directory

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-10-06
- **Status**: accepted
- **Decision-maker**: Leipa

## Context

S-Aloha delegates all identity to the organisation's Active Directory: no local
account. It is an asset in production, but a wall for anyone who wants to **try** the project: a
`docker compose up` without AD leads to an unusable sign-in screen. A developer
discovering the repository, a sponsor evaluating it or a reviewer of a pull request
cannot see anything. It is the first obstacle noted by the
community strategy (decision D1).

## Decision

The repository provides a **demo mode**:

- `demo/annuaire/`: image of a **Samba AD** domain controller (domain `SALOHA.LAN`)
  that creates, at first start-up, the S-Aloha groups, the service account and three
  demo accounts, one per role (`demo.admin`, `demo.manager`, `demo.user`);
- `docker-compose.demo.yml`: file layered on top of the main compose, which adds
  the directory and connects the API to it:

  ```bash
  docker compose -f docker-compose.yml -f docker-compose.demo.yml up -d --build
  ```

The demo passwords are **public**, written in the file and the README.

## Consequences

- S-Aloha can be tried in five minutes, with Docker alone, on a real AD directory (schema,
  `sAMAccountName`, `memberOf`): the authentication code tested is that of
  production, without a bypass path.
- The directory container is **privileged** (Samba AD needs the extended attributes
  of the file system): acceptable for an evaluation workstation, never in production.
- The demo mode is **never** a production configuration: public
  passwords, LDAP without TLS. The warning appears in the compose file, the README and
  [operations § Demo mode](../reference/operations.md#demo-mode).
- The sample data (problems, incidents…) remains to be added: the application starts
  empty.

## Addendum — 2026-10-06

The demo mode now loads a fictitious sample dataset, through the API
(`donnees` service, `demo/donnees/charger.py`): the console and the reporting have something to
show from the first sign-in. The rest of the decision is unchanged.

## Alternatives considered

- **Fallback local authentication** (accounts in the database, "dev" mode) — set aside: a
  second authentication path to maintain and secure, and a trial that does not show
  what gives the product its value (the AD integration).
- **Generic LDAP server** (OpenLDAP, lldap) — set aside: neither `sAMAccountName` nor
  `memberOf` as AD exposes them; we would be testing a different behaviour from that of
  production.
- **Online demo only** — insufficient: it does not serve a contributor who must
  run the code they modify. It remains planned as a complement (C8).

## Addendum — 2026-10-06

The community strategy has become an internal document: the link that led to it in the
context above is removed. The decision is unchanged.
