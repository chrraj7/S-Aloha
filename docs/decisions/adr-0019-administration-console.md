# ADR-0019 — Administration: users from the directory, merging duplicates, categories

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-10-19
- **Status**: accepted on 2026-10-19
- **Decision-maker**: Leipa

## Context

Workstream A1 ("no administration console") was decided in principle on
2026-10-07: an **Administration** section (SOC-26) and a **Configuration** section (SOC-27).
Two entries remained too vague to be built: "observed users" (the
platform stores no account, the identity comes from AD) and "cleaning up duplicates".
Specification: [administration](../reference/administration.md).

## Decision

1. **Users**: the list is that of the members of the role AD groups, read live
   from the directory, with the effective role and the perimeter assignments. The API keeps only the
   **date of last sign-in** of each account, erased after 13 months without
   a sign-in.
2. **Duplicates**: detection of probable duplicates (same practice, same perimeter, identical
   normalised title, created at most 7 days apart) and **merge** by the Admin (links and
   comments carried over to the record kept, duplicate deleted, operation recorded),
   or "not a duplicate".
3. **Categories** (SOC-27): built with A1, in Configuration, maintained by the
   managers; the existing categories are carried over.

## Consequences

- A table of last sign-ins (account, date) and a daily purge; to be mentioned in the
  organisation's record of processing activities.
- A table of dismissed pairs ("not a duplicate") and a table of categories.
- The merge does not carry over the items specific to a practice (analyses, actions, CAB
  decisions): such a duplicate is handled by hand.

## Alternatives considered

- **Directory only**, storing nothing — set aside: without a last sign-in, inactive
  accounts cannot be spotted.
- **Accounts observed at sign-in only** — set aside: a member who has never
  signed in would not appear.
- **Simple deletion of duplicates** — set aside: the duplicate's links and comments would be
  lost.
