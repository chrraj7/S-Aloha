# ADR-0006 — S-Aloha is published under the AGPLv3 licence

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-10-06
- **Status**: accepted
- **Decision-maker**: Leipa

## Context

The repository is about to become public. Without an explicit licence, the code can only be viewed:
nobody can legally use, modify or redistribute it.

S-Aloha is a **server** application: it is used through the browser, without
ever receiving the program. With a classic copyleft licence (GPL), a third party could
modify S-Aloha, operate it as a service for its customers and keep its modifications
closed, since it does not "distribute" anything.

## Decision

S-Aloha is published under the **GNU Affero General Public License v3, or any later
version** (SPDX `AGPL-3.0-or-later`), following the wording recommended by the FSF.

- The full text is in `LICENSE`, at the root.
- The licence is declared in `frontend/package.json` and `backend/SAloha.Api.csproj`.
- The interface shows a **"Source code · AGPLv3"** link (sign-in page and footer of
  the sidebar), to satisfy section 13: any modified version made
  available over the network must offer its source code to its users. The URL is
  configurable at build time (`VITE_SOURCE_URL`), see
  [`operations.md`](../reference/operations.md#licence-and-source-code).

## Consequences

- Anyone can use, study, modify and redistribute S-Aloha, including in a
  commercial context.
- Whoever operates a **modified version** for users over the network must
  give them access to the source code of that version, under the same licence.
- An organisation that deploys S-Aloha **without modifying it** has no additional
  obligation: the link to the original repository is enough.
- The dependencies (ASP.NET Core, EF Core, Npgsql, Novell LDAP, Swashbuckle, React, React
  Router, Vite) are under permissive licences (MIT, Apache 2.0, PostgreSQL), compatible
  with the AGPLv3. The Geologica, IBM Plex Sans and IBM Plex Mono fonts are under the OFL,
  redistributed with the interface (`frontend/src/assets/fonts`, licences attached) since
  [ADR-0021](adr-0021-visual-language-v2-dark-and-new-emblem.md).
- Any new dependency must remain compatible with the AGPLv3.
- Outside contributions are accepted under the same licence. A later
  relicensing would require the agreement of all contributors.

## Alternatives considered

- **MIT / Apache 2.0** — set aside: allows a closed take-over offered as a service, with
  no return for the project.
- **GPLv3** — set aside: does not cover use over the network, which is precisely the
  way S-Aloha is used.
- **AGPLv3 "only"** (without "or any later version") — not adopted: prevents
  benefiting from a future corrected version of the licence. Remains possible: it is enough to
  replace `-or-later` with `-only` in the declarations and the licence notice.
- **"Source available" licence** (BSL, SSPL) — set aside: not a free licence in the sense
  of the OSI; it slows adoption in companies.
