# ADR-0003 — Modular platform by ITIL practice: core, modules and registry

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-10-06
- **Status**: accepted — amended on 2026-10-06 (see the addendum)
- **Decision-maker**: Leipa

## Context

The application was born as a **problem management** tool following an older ITIL edition
(`ProblemManagement.Api`), with a flat tree: `Controllers/`, `Services/`,
`Models/`, `Data/` on the backend side, `pages/` and `components/` on the frontend side. The ambition is
now broader: **S-Aloha**, a platform covering all the ITIL practices
(incidents, requests, changes, configuration, service levels, knowledge,
continual improvement — see [`product.md`](../reference/product.md)).

In the flat tree, nothing distinguished what is cross-cutting (AD
authentication, directory, console, reporting) from what is specific to problems (RCA, RACI actions).
Adding a second practice would have mixed the two.

## Decision

Organise the code into **a core and one module per ITIL practice**:

- **Backend** (project `SAloha.Api`): `Core/` (Auth, Directory, Data, Pilotage) and
  `Modules/<Practice>/` (Controllers, Models). Namespaces `SAloha.Api.Core.*` and
  `SAloha.Api.Modules.<Practice>`.
- **Frontend**: `src/core/` (Layout, Login, Console, Reporting, shared components) and
  `src/modules/<practice>/` (its own pages and components).
- **Registry** `frontend/src/modules/registry.js`: **single source** of the navigation and
  of the sign-in page. Each practice is declared there with its S-A-L-O-H-A pillar; it
  moves from `soon` ("Coming soon") to `active` on the day its interface exists, with no other
  change to the navigation.
- The existing API routes are kept identical.
- Renaming of the default configuration: AD groups `GRP-SALOHA-*`, account
  `svc-saloha`, PostgreSQL database and user `saloha`, JWT issuer `S-Aloha`, compose project
  `s-aloha`.

## Consequences

- First module: `ProblemManagement` / `problem-management`. The seven other practices
  are visible in the navigation, marked "Coming soon".
- `Core/Data/AppDbContext` remains **single** and declares the entities of all the modules;
  `Core/Pilotage` aggregates the modules' data for the console and the reporting. These are
  the only two dependencies of the core on the modules.
- The change of database name (`problemdb` → `saloha`) **breaks an existing
  installation**: an earlier deployment must either keep the old connection
  string through environment variables, or migrate its data (see
  [`operations.md`](../reference/operations.md)). Likewise, the AD groups
  `GRP-PROBLEM-*` must be renamed or remapped.
- Procedure for adding a module: [`architecture.md`](../reference/architecture.md) and
  [`frontend.md`](../reference/frontend.md).

## Alternatives considered

- **One application per practice** (separate repositories or deployments) — set aside: the
  ITIL practices share the users, the directory, the console and are linked to each other
  (an incident opens a problem, a problem triggers a change). Separate applications
  would duplicate the core and make these links costly.
- **Microservices per practice** — set aside: disproportionate operating complexity
  for an on-premises deployment with Docker Compose.
- **Keep the flat tree and prefix the files** — set aside: does not make the
  core / practice boundary visible, which is precisely what we want to protect.

## Addendum — 2026-10-06

The notion of **S-A-L-O-H-A pillars** is removed from the platform: the registry no longer declares
a pillar per practice (`PILLARS`, field `pillar` and `pillarOf` removed), the sidebar
no longer shows the pillar's letter, and the sign-in page no longer presents them.
The registry `frontend/src/modules/registry.js` remains the **single source of the navigation**;
the rest of the decision is unchanged.
