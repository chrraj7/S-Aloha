# ADR-0002 — The documentation lives in the repository; a fix and its documentation fit in a single commit

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-10-06
- **Status**: accepted
- **Decision-maker**: Leipa

## Context

The first version of the documentation (`README.md`, `docs/rules.md`,
`docs/architecture.md`) was written commit by commit. During the restructuring into a
modular platform ([ADR-0003](adr-0003-modular-platform-by-itil-practice.md)),
it still described the flat `Controllers/`, `Services/`, `pages/` tree while
the code had already moved to `Core/` and `Modules/`: the drift begins as soon as code and
documentation are updated separately.

Documentation kept elsewhere than in the code repository (wiki, separate repository) makes
this worse: two commits in two repositories, with no link between them, only one of which is
often made.

## Decision

- All the documentation lives under **`docs/`**, in this repository, arranged by kind of
  document (see [`docs/readme.md`](../readme.md)): `reference/` (living foundation),
  `decisions/` (ADRs), `archives/` (dated, frozen findings), `action-plan.md` (workstreams).
- **A fix and its documentation update fit in a single commit**, reviewed
  together. A change of business rule, API route, configuration or
  structure that does not update the reference document concerned is incomplete.
- The health of the documentation (links, anchors, cited repository paths) is checked by
  `python3 scripts/check-docs.py`.

## Consequences

- Code comments may cite the documentation (`docs/reference/frontend.md
  § Design`, ADR number); renaming a document or a heading requires updating these
  references.
- The screenshots (`docs/screenshots/`) are part of the documentation: a
  visible change of the interface makes them obsolete and must regenerate them.
- Accepted constraint: a code commit takes a little longer to produce.

## Alternatives considered

- **GitHub wiki or separate documentation repository** — set aside: two repositories, two commits,
  hence exactly the drift this decision aims to prevent.
- **Documentation generated from the code only** (Swagger, XML comments) —
  insufficient: Swagger describes the routes, not the business rules nor the *why*. Swagger
  remains exposed as a complement.
