# ADR-0014 — Perimeters: scoped rights, assignments of users and AD groups

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-10-10
- **Status**: accepted on 2026-10-10 — decisions D1 to D4 as recommended
- **Decision-maker**: Leipa

## Context

A user's role (Admin, Manager, User) comes from their Active Directory groups and applies
to the whole platform ([business rules § 1](../reference/business-rules.md#1-roles-and-rights)).
An IT department that serves several departments, sites or entities needs to limit manager
decisions — and often visibility — to each one's perimeter. The specification is in
[perimeters](../reference/perimeters.md) (rules PER-01 to PER-12).

## Decision

1. **Global Admin**; **Manager** and **User** scoped by **assignments** (principal, role,
   perimeter), several per account. The role AD group remains the **gateway** (access,
   Admin status); the scope comes from the assignments.
2. Each practice record carries a mandatory **perimeter**; the manager rights
   are exercised on the record's perimeter.
3. Managed by the **Admin** in **Administration › Perimeters**: it is a setting of the
   platform (access and roles), not of how a practice works.

## Decisions D1 to D4

| # | Question | Options | Decision (recommendation accepted) |
|---|---|---|---|
| D1 | Who can be assigned? | AD users only / AD groups only / both | **Both**: the group for scale (a whole team), the user for the exception. Assumes the groups in the token (step 5, SOC-10) |
| D2 | Visibility outside the perimeter | Nothing / read-only of everything / read of the shared registers only | **Shared registers**: service catalogue and published articles visible to all; the rest limited to the perimeters |
| D3 | Existing installations | Default perimeter and unchanged rights as long as there is no assignment / assignments mandatory from the upgrade | **Default "Organisation" perimeter**, rights unchanged as long as the Admin has assigned nothing: the upgrade breaks nothing |
| D4 | AD role and role per perimeter | The AD role caps / the role per perimeter prevails | **The role per perimeter prevails** (an AD User can be the Manager of a perimeter); the AD group only decides access and Admin status |

## Consequences

- Migration: table of perimeters and assignments, `PerimeterId` column on each
  record (carried over to "Organisation").
- The rights check moves from a global role (policies) to an **effective role per
  record**, calculated in the core (`RecordController`, Problems module); the lists,
  the console, the reporting and the search filter by perimeter.
- The API tests must cover each manager decision outside the perimeter (403).

## Alternatives considered

- **Stay with the global role** — set aside as soon as an IT department serves several entities: a manager
  would decide outside their remit.
- **One instance per entity** — set aside: the practices are cross-cutting (an incident at a site
  falls under a change at head office), and the directory is shared.
- **Perimeters in the directory only** (one AD group per perimeter and per role) — set aside
  as the only way: rigid and dependent on the AD team; it remains possible through
  group assignments (D1).
