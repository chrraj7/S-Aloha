# ADR-0007 — ITIL practices as the reference, a common core for the practices and links in the core

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-10-06
- **Status**: accepted
- **Decision-maker**: Leipa
- **Revision**: 2026-11-27, ITIL edition numbers removed at the decision-maker's request:
  S-Aloha follows the published practices, without tying itself to an edition

## Context

Seven of the registry's eight practices were "Coming soon": incidents, requests,
changes, configuration, service levels, knowledge, continual improvement.
The goal is to deliver them as an **MVP** (record, follow a life cycle, carry the
managers' decisions, link the practices), the enrichment coming afterwards.

Three questions arose:

1. **Which reference?** The Problems module was built on an older edition
   of ITIL, organised in processes of the service life cycle. The official site
   (PeopleCert, owner of Axelos) publishes the **ITIL practices**, with a guide per
   practice, and is gradually introducing a new edition, whose public content is
   still partial.
2. **How to deliver seven modules without duplicating the same code seven times** (yearly
   reference, status control, AD owner, search, rights)?
3. **How to link the practices** (incident → problem, change → CI) when a
   module must not call another module ([ADR-0003](adr-0003-modular-platform-by-itil-practice.md))?

## Decision

1. **Reference: the ITIL practices.** Each module takes up the official purpose of the
   corresponding practice (incident management, service request management,
   change enablement, service configuration management, service level
   management, knowledge management, continual improvement) and its
   vocabulary (pre-authorised standard change, change schedule, CI,
   continual improvement register and seven-step model). The new edition keeps
   these practices: the alignment remains valid, and the documentation cites no edition
   number.
2. **Common core of the practices** in `backend/Core/Records`: a base entity `Record`
   (not mapped, one table per practice) and a generic controller
   `RecordController<T, TDto>`. Each module declares only its reference prefix, its
   statuses, its fields and its rules (statuses reserved for managers, preconditions,
   timestamps). The generation of references becomes `Core/Data/References`, also used
   by the problems; the priority matrix becomes `Core/Itil/Priority`. On the interface side,
   the `RecordList` / `RecordDetail` / `RecordForm` components are driven by one
   `config.jsx` per module.
3. **Links in the core**: an `ItemLinks` table (type and identifier of each
   end) and a registry `ItemLinks.Kinds` in `Core/Links`. The core knows the
   linkable types, as `Core/Pilotage` knows the modules' data; the modules
   still do not know each other.

The Problems module keeps its own code (RCA analyses, RACI actions): it is not
migrated onto `Record`.

## Consequences

- A new practice costs an entity, a DTO, a controller of a few dozen
  lines and a configuration file on the interface side.
- The new modules validate their closed values from the start (400 with the accepted
  values) and clear the transition dates on reopening: defects R1 and M4 of the
  Problems module do not recur there.
- `Core/Links` becomes the third exception to the rule "the core does not know the
  modules", documented in [`architecture.md`](../reference/architecture.md#3-code-organisation-core-and-modules).
- The links have no foreign key: their integrity is kept by the API (deletion
  with the record, orphan link ignored on reading).
- Eleven new tables: `EnsureCreated` does not create them on an existing database. The
  procedure is in [`operations.md`](../reference/operations.md#schema-changes);
  the EF migrations (S4) become a priority.
- Practice-specific behaviour that does not fit the extension points of the
  generic controller will have to be added to the module (like the change schedule
  or the relationships between CIs), or make the core evolve.

## Alternatives considered

- **Stay on the older edition of ITIL** — set aside: it is no longer the published reference;
  the practices bring in particular change enablement (pre-authorised standard
  changes) and the continual improvement model.
- **Aim straight away for the new edition** — set aside for the MVP: publication still
  gradual; the targeted practices are common to both editions.
- **A controller and a page written by hand per module** — set aside: seven times the same
  rules (reference, statuses, rights, search), with the risk of reproducing the defects
  found in the Problems module.
- **Direct foreign keys between modules** (`Incident.ProblemId`…) — set aside: couples the
  modules to each other and covers only a link planned in advance; the links table covers
  any pair of practices.
