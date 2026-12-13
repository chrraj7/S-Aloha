# ⚖️ Architecture decisions (ADR)

<sub>[← Documentation](../readme.md)</sub>

One structuring decision per file, numbered without gaps, never rewritten afterwards:
if a decision is reversed, a new one is written that supersedes it and the status of the old one
is updated. This is what makes it possible to find out *why* the project is in
its current state, and not only *what* that state is.

| # | Decision | Date | Status |
|---|---|---|---|
| [0001](adr-0001-github-issues-source-of-truth.md) | GitHub Issues as the source of truth for bugs, security and the backlog | 2026-10-06 | accepted |
| [0002](adr-0002-documentation-in-the-repository.md) | The documentation lives in the repository; a fix and its documentation fit in a single commit | 2026-10-06 | accepted |
| [0003](adr-0003-modular-platform-by-itil-practice.md) | Modular platform by ITIL practice: core + modules + registry | 2026-10-06 | accepted |
| [0004](adr-0004-keep-the-dotnet-react-stack.md) | We keep the .NET / React / PostgreSQL stack; no Next.js / Tailwind rewrite | 2026-10-06 | accepted |
| [0005](adr-0005-token-based-visual-language-in-native-css.md) | New token-based light/dark visual language, built in native CSS | 2026-10-06 | partly superseded by [0021](adr-0021-visual-language-v2-dark-and-new-emblem.md) |
| [0006](adr-0006-agplv3-licence.md) | S-Aloha is published under the AGPLv3 licence | 2026-10-06 | accepted |
| [0007](adr-0007-itil-practices-and-common-core.md) | ITIL practices as the reference, a common core for the practices, inter-practice links in the core | 2026-10-06 | accepted |
| [0008](adr-0008-ef-migrations.md) | EF migrations instead of EnsureCreated, with the take-over of existing databases | 2026-10-06 | accepted |
| [0009](adr-0009-public-demo-mode.md) | A public demo mode, with its own Active Directory | 2026-10-06 | accepted |
| [0010](adr-0010-developer-certificate-of-origin.md) | Contributions are signed off under the DCO, without assignment of rights | 2026-10-06 | accepted |
| [0011](adr-0011-funding-sponsoring-and-services.md) | Funding through sponsoring and services, starting with GitHub Sponsors | 2026-10-06 | accepted |
| [0012](adr-0012-nis2-framework-versioned-structure-imported-text.md) | NIS 2 framework: structure versioned in the repository, text imported by the administrator | 2026-10-08 | accepted, points 3 and 4 completed by [0028](adr-0028-configurable-nis2-framework.md) |
| [0013](adr-0013-hybrid-search-separate-embeddings-service.md) | Hybrid search: embeddings in a separate service, PostgreSQL full text, vectors without pgvector | 2026-10-08 | accepted, point 3 replaced by [0022](adr-0022-pgvector-similarity-in-postgresql.md); hosted model allowed for the language model by [0023](adr-0023-optional-features-and-language-model.md) |
| [0014](adr-0014-perimeters-rights-scopes.md) | Perimeters: scoped rights, assignments of users and AD groups | 2026-10-10 | accepted |
| [0015](adr-0015-project-management-active-method-components.md) | Project management: the method switches the components on | 2026-10-12 | accepted |
| [0016](adr-0016-api-responses-as-dtos.md) | API responses: DTOs, no more EF entities | 2026-10-19 | accepted |
| [0017](adr-0017-observability-json-log-and-opentelemetry.md) | Observability: JSON log, optional OpenTelemetry | 2026-10-19 | accepted |
| [0018](adr-0018-token-in-httponly-cookie-and-csp.md) | Session token in an HttpOnly cookie, CSP policy | 2026-10-19 | accepted |
| [0019](adr-0019-administration-console.md) | Administration: users from the directory, merging duplicates, categories | 2026-10-19 | accepted |
| [0020](adr-0020-configurable-s3-attachments-and-smtp.md) | Attachments on S3-compatible storage (Garage), emails through a configurable SMTP, set in the console | 2026-10-23 | accepted |
| [0021](adr-0021-visual-language-v2-dark-and-new-emblem.md) | Visual language v2: dark by default, new emblem, fonts served by the application | 2026-10-23 | accepted |
| [0022](adr-0022-pgvector-similarity-in-postgresql.md) | pgvector: vector similarity is calculated in PostgreSQL | 2026-11-09 | accepted |
| [0023](adr-0023-optional-features-and-language-model.md) | Optional features: a shared container, separate from the core functions, switched on by the Admin; language model through a single connector, on-premises or hosted | 2026-11-23 | accepted, revisits ADR-0013 for the language model |
| [0024](adr-0024-mcp-server-separate-read-only-container.md) | MCP server: separate container, read-only, personal tokens | 2026-11-23 | accepted |
| [0025](adr-0025-imported-compliance-frameworks.md) | Compliance frameworks imported by the organisation: nothing in the repository, columns, scale and levels set at import | 2026-11-24 | rejected on 2026-12-05 (see [0028](adr-0028-configurable-nis2-framework.md)) |
| [0026](adr-0026-nomadic-inventory-agent.md) | Nomadic inventory agent: self-contained .NET executable, outbound HTTPS report to the staging area, enrolment by perimeter token | 2026-11-24 | accepted on 2026-12-05, organisation's network only |
| [0027](adr-0027-navigation-in-workspaces.md) | Navigation in workspaces: a workspace rail and a contextual panel, a "Go to" palette | 2026-11-30 | accepted |
| [0028](adr-0028-configurable-nis2-framework.md) | Configurable NIS 2 framework: structure importable as CSV or XLSX, levels per requirement, maturity by levels | 2026-12-05 | accepted |
| [0029](adr-0029-organisation-identity-and-time.md) | Identity and time of the organisation, set by the Admin: co-branding, one reference time zone for calculations and display | 2026-12-07 | proposed |
| [0030](adr-0030-assisted-drafting.md) | Assisted drafting: text drafts returned as suggestions, with checked facts, on request | 2026-12-07 | proposed |
| [0031](adr-0031-mapping-and-resilience.md) | CMDB mapping and resilience: a layered map, rebuild data, React Flow | 2026-12-09 | proposed |

The founding choices that predate this record (AD LDAP authentication → JWT, RCA
analyses stored as JSON) are described in [`reference/architecture.md`](../reference/architecture.md)
and not in ADRs: they were not weighed between alternatives at the time they were
made. Should they be called into question, the decision that replaces them will be the subject
of an ADR.

## When to write an ADR

When the decision is **structuring and lasting**: it changes the architecture, a
convention, a supplier, or the way of delivering — and someone will wonder in six
months why things are this way.

Do not write one for a fix, a local implementation choice, or a decision
that an agent took alone without validation. An ADR records a decision that has been **made**, not a
proposal.

## Form

File name: `adr-000X-title-with-hyphens.md`.

```markdown
# ADR-000X — Title in the affirmative

- **Date**: YYYY-MM-DD
- **Status**: accepted | replaced by ADR-000Y | abandoned
- **Decision-maker**: …

## Context       what was wrong, with the measured facts
## Decision      what we do, in the affirmative
## Consequences  what it implies, including the drawbacks accepted
## Alternatives considered   and why they were set aside
```

The point that has the most value six months later is **"Alternatives considered"**:
without it, what has already been set aside is periodically proposed again.
