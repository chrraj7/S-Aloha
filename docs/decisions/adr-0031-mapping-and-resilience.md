# ADR-0031 — CMDB mapping and resilience: a layered map, rebuild data, React Flow

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-12-09
- **Status**: proposed
- **Decision-maker**: Leipa

## Context

S-Aloha's CMDB already carries what is needed to reason about an outage: a three-layer
model, directed relationships, a transitive impact view, the services supported by each
CI, the RTO and the RPO of the applications
([configuration management](../reference/practices/service-configuration-management.md), CFG-04 to
CFG-06, CFG-21, CFG-43). But it reads like an **inventory**: registers and records,
an indented list for the impact of a CI. Nobody sees at a glance what a service
depends on, and a service is said to be degraded only if a **directly** linked CI goes down (CFG-18).

Yet resilience calls for precisely this overall view. NIS 2 expects a mapping of the
information systems, business continuity and recovery, and exercises (themes
of the framework, [NIS 2 compliance](../reference/practices/nis2-compliance.md)). After a
cyberattack, the question is in what order to rebuild, and how long it will take.

The maintainer proposed the workstream on 2026-12-09: a mapping associated with the CMDB, useful for
the organisation's resilience and which prepares the rebuild from now on.

## Decision

1. **A three-tier map of the CMDB**, at three scopes: a service, a CI, the filtered CMDB
   ([CAR-05 to CAR-07](../reference/mapping-and-resilience.md#31-model-and-map)). The tiers
   are those of the proposal, kept as they are (maintainer's decision of 2026-12-09):
   Tier 2 — Business, Tier 1 — Applications and data, Tier 0 — Infrastructure and technical
   components. The tier is deduced from the CI's type; it is not entered. The CMDB's three-layer
   model (CFG § 3.1) does not change.
2. **The business layer is the existing service catalogue.** It gains a target RTO and RPO
   (CAR-04). There is no new "business process" object: a single business object avoids
   duplicating the catalogue and its SLAs.
3. **The data become CIs**: a "Data" type (the dataset, distinct from the "Database"
   engine) and three relationships, *Owns*, *Reads* and *Writes*. The loss of the data
   affects the application that uses them (CAR-02, CAR-03).
4. **The rebuild is prepared from the model.** Each CI can carry a rebuild
   sheet: duration, recovery site, procedure (a knowledge article),
   automation, confidence, restoration tests. From these sheets and the relationships are calculated
   the rebuild order in waves and the estimated duration of a service, through the critical path
   (CAR-15 to CAR-18).
5. **Everything is calculated, nothing is guessed.** The workstream uses no language model:
   layers, paths, waves, durations and inconsistencies are calculated from the CMDB. They are
   therefore tested in CI, and the NIS 2 evidence is calculated like that of the discovery (CAR-19,
   [NIS-25](../reference/practices/nis2-compliance.md#5-business-rules)).
6. **The drawing goes through React Flow** (`@xyflow/react`, MIT licence; its dependencies
   `@xyflow/system`, `zustand`, `classcat` and `d3-*` are under the MIT, ISC or BSD-3-Clause licence, for
   `d3-ease`, compatible with the [AGPLv3](adr-0006-agplv3-licence.md)). It is the maintainer's choice, for the zoom,
   panning, minimap and interaction ready to use. Three conditions are
   attached:
   - the mapping pages load separately, and the rest of the interface does not load the
     library;
   - the colours come from the theme's tokens, light and dark
     ([ADR-0005](adr-0005-token-based-visual-language-in-native-css.md));
   - each map has a table view, for the keyboard and screen readers (CAR-10,
     CAR-11).

## Consequences

- The interface goes from three to four direct runtime dependencies; the CI's "Added
  dependencies" check flags it on the interface's PR, which points to this
  decision. The library and its stylesheet form a separate chunk (about 86 KB
  compressed at step 2), loaded the first time a map is displayed.
- The CI type and the relationship types are extended (migration); CFG-02, CFG-05 and CFG-18
  are amended, and the service catalogue gains two fields.
- A map is calculated on request, capped at 500 nodes; an unfiltered global map of the IT estate
  is not drawn.
- The map follows the perimeters like the rest: a CI of another perimeter appears without being
  described, but counts in the calculations (CAR-08).
- **Redundancy is not modelled**: every dependency is necessary, so a duplicated component
  counts as indispensable. The estimate stays cautious. A "*k* members out of
  *n*" rule is a possible next step, to be decided with a real need.
- A dependency cycle prevents the rebuild order: it is flagged, never repaired
  automatically.
- Business impact analysis (impacts over time, per service) and recovery exercises are
  not part of this workstream. They may form a separate practice, service continuity
  management, which will rely on this map.

## Alternatives considered

- **A drawing in native SVG, without a dependency**: fixed layers, zoom by `viewBox`, table
  alternative. Set aside by the maintainer: the zoom, panning, minimap and selection that
  React Flow brings would have to be rewritten, for a weight gain that disappears with
  separate loading.
- **Four bands** (services, applications and data, technical infrastructure, hardware),
  specified first: set aside by the maintainer the same day, who keeps the three tiers of the
  proposal.
- **The stack proposed with React Flow** (TypeScript, Tailwind, Shadcn/UI): set aside by
  ADR-0004 and ADR-0005. The interface stays in JavaScript, with its token-based CSS.
- **A "business process" object above the services**: set aside, as it would duplicate the
  service catalogue, its criticality, its owners and its SLAs.
- **The data as attributes of an application**: set aside, as the same database often serves
  several applications, and its loss must propagate to each of them.
- **A business impact analysis from this workstream**: postponed, as a separate practice. This
  workstream lays down its map and continuity data.
