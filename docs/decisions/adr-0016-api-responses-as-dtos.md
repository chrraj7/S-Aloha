# ADR-0016 — API responses: DTOs, no more EF entities

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-10-19
- **Status**: accepted on 2026-10-19
- **Decision-maker**: Leipa

## Context

`RecordController` and the practices' controllers return the EF Core entities as
they are; `ReferenceHandler.IgnoreCycles` avoids navigation cycles, and a few internal
fields are hidden case by case (`[JsonIgnore]`). The API's contract is therefore coupled to
the database schema: a field added to an entity is exposed without anyone thinking about it, and a
navigation loaded for a calculation ends up in the response ([audit of 2026-10-16](../archives/audit-code-2026-10-16.md)
§ 5, workstream A2 of the [action plan](../action-plan.md)).

## Decision

1. **All the responses** of the API go through explicit **response DTOs**, for the ten
   practices and the core (registers, records, sub-objects, console, reporting already projected).
   The workstream is carried out **now**, in one go, rather than over the course of changes.
2. The DTOs **keep the current names and shapes** of the useful fields (camelCase): the
   frontend does not change, except for the internal fields that disappear.
3. An EF entity is **never** serialised: the controllers return `ActionResult<TDto>`
   (types known to the OpenAPI description); the navigations only come out as a
   summary DTO (reference, title, status).
4. **Contract frozen by a test**: a snapshot of the response schemas of the OpenAPI
   description is versioned in the tests; any difference makes `OpenApiTests` fail and must
   be accepted knowingly in the PR.

## Implementation (2026-10-19)

- `RecordController<T, TDto, TView>` and `ProjectPartController<T, TDto, TView>`: each
  practice declares `View(e)`; the response DTOs are in each module's `Models/Views.cs`
  (and `Core/Perimeters/Views.cs`, `AuditEntryView`, `CommentView`).
- **Safeguard**: `Core/Data/EntityGuard.cs`, an MVC JSON converter, refuses any type of the
  EF model; the whole test suite passes with it.
- **Snapshot**: `OpenApiTests` checks that no schema is an entity and freezes the fields
  of the typed views (`openapi-reponses.json`); the composite responses (console,
  dashboard, inventory…) remain explicit projections.

## Consequences

- Cross-cutting workstream: one DTO file per practice, one projection per entity, typed
  controllers. `IgnoreCycles` becomes useless but remains without effect.
- Purely internal fields (frozen JSON, raw discovery data, inverse
  navigations) disappear from the responses; the frontend is checked for each of them.
- A new exposed field is exposed by decision: it appears in the OpenAPI snapshot.

## Alternatives considered

- **Progressive DTOs**, practice by practice as changes come — set aside by the
  decision-maker: the contract would stay mixed for a long time.
- **Status quo** with `[JsonIgnore]` case by case — set aside: the protection depends on the
  vigilance of each author.
