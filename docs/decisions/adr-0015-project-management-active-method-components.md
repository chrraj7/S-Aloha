# ADR-0015 — Project management: the method switches the components on

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-10-12
- **Status**: accepted
- **Decision-maker**: Leipa

## Context

The IT department runs projects — migrations, redesigns, service roll-outs — whose
changes, problems and improvements already live in S-Aloha, with no object to
carry them. ITIL counts **project management** among its general management practices.

Teams do not all apply the same method: Scrum or Kanban for
development, V-model for integration and acceptance, PRINCE2 for controlled
projects, and often a mix. A module that imposes one method excludes the others; a
module that shows everything (sprints, phases, business case, tolerances) on every project
drowns the user in empty tabs.

Specification: [project management](../reference/practices/project-management.md)
(PRJ rules).

## Decision

1. A **Projects** module, in a **Projects** menu section between Practices and
   Compliance & regulation ([frontend § Target navigation](../reference/frontend.md#target-navigation)).
2. Any user **creates** a project and becomes its **project manager**; a
   **manager validates** the project to move it from scoping to execution.
3. The project carries a **method** — Scrum, Kanban, V-model, PRINCE2 or Hybrid —
   chosen at creation and changeable by the project manager or a manager.
4. The method **switches on components** (backlog, sprints, board, burndown, phases,
   management stages, milestones, deliverables, risks, project issues, business case,
   tolerances) according to a fixed table; in **Hybrid**, the project manager ticks them. The record
   shows only the tabs of the active components.
5. The components are **objects shared** between methods (a milestone is the same in
   V-model and in Hybrid): no module per method.
6. Changing the method **hides** the switched-off components without deleting their data.
7. The project is a record of the core (`Record`, reference `PRJ-YYYY-NNNN`, links,
   history): it links to changes, problems, improvements, CIs and services.

## Consequences

- A single method → components mapping table, on the API side, which the interface reads:
  adding a method comes down to adding a row.
- The rules of a component (only one active sprint, validation of a deliverable…) apply whatever
  the method that switches it on.
- A **project issue** (PRINCE2: *issue*) is distinct from an ITIL incident; the name is
  taken from the method, the interface always qualifies it ("project issue").
- PRINCE2 is a trademark of PeopleCert; S-Aloha takes up its vocabulary (stages,
  tolerances, business case), without content from the manual.
- Not covered: project portfolio, time spent, resource workload, Gantt.

## Alternatives considered

- **A single method (Scrum or V-model)**: simple, but excludes part of the IT department's
  teams and pushes the others towards a third-party tool.
- **One module per method**: duplicates milestones, risks and deliverables, and forbids
  mixing (Hybrid), which is the most common practice.
- **All components on all projects**: no rule to write, but empty tabs
  on every record and notions (sprint, tolerance) irrelevant to the method.
- **Components chosen freely for each project**: that is Hybrid; making it the only
  option removes the good defaults that a named method gives.
