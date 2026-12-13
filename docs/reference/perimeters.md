# 🧭 Perimeters

<sub>[← Documentation](../readme.md) · [Business rules](business-rules.md) · [Frontend](frontend.md) · [ADR-0014](../decisions/adr-0014-perimeters-rights-scopes.md)</sub>

> Rights **scoped by perimeter**: a perimeter is a part of the organisation (department,
> site, entity); a manager or a technician only acts on the records of their
> perimeters, the administrator on all of them. Rules prefixed **PER**. <!-- site:hors -->Status: **implemented**
> (step 6 of the [batch 1 plan](practices/readme.md#recommended-implementation-plan--batch-1));
> the structuring choices are settled in [ADR-0014](../decisions/adr-0014-perimeters-rights-scopes.md) (accepted).
> **Progress**: model, data migration and administration API (PER-01, PER-02,
> PER-10 to PER-12); effective role, creation, visibility, decisions and move by
> perimeter (PER-03 to PER-07); links, console, reporting and search limited to the perimeter
> (PER-08, PER-09); catalogues without a perimeter kept by the managers (PER-13); the
> Administration › Perimeters screen. Step 6 finished on 2026-10-13.<!-- /site:hors -->

## 1. Why

Without perimeters, a user's role comes from their Active Directory groups and applies to
the **whole** platform: a Manager of the finance department could authorise a change
of the production site, a technician would see the incidents of every entity. As soon as an
IT department serves several departments or sites, the manager's decisions — and, depending on
the choice made, visibility — must be limited to each person's perimeter.

## 2. Model

```mermaid
erDiagram
    Perimeter ||--o{ PerimeterAssignment : "assigns"
    Perimeter ||--o{ Record : "carries"
    PerimeterAssignment }o--|| Principal : "AD user or group"
```

| Object | Fields | Rule |
|---|---|---|
| **Perimeter** (`Perimeter`) | name (unique), description, soft deletion (`DeletedAt`, `DeletedBy`) | PER-01 |
| **Assignment** (`PerimeterAssignment`) | AD principal (`User` or `Group`, identifier, display name), role (`Manager` or `User`), perimeter; unique (principal, role, perimeter) | PER-02 |
| Practice **record** | `PerimeterId` (mandatory) | PER-04 |

- **Admin**: **global** scope, never assigned to a perimeter (assigning an Admin to a
  perimeter is refused).
- **Manager** and **User**: one or more assignments; the same account can be Manager
  on one perimeter and User on another.
- The **AD role group** (`Ldap:Groups`) still gives **access** to the platform and
  the Admin status; the **assignments** give the **scope** and the role per perimeter.

## 3. Rules

| ID | Rule | Status | Batch |
|---|---|---|---|
| PER-01 | **Perimeter**: unique name (case-insensitive) and description; created, renamed and deleted by the **Admin** alone. **Soft** deletion (restorable); permanent deletion only if no record or assignment is attached to it (409 otherwise, with the counters). “Organisation” cannot be deleted | ✅ | |
| PER-02 | **Assignment** of a user or an **AD group** to a perimeter with the Manager or User role, by the Admin; several assignments per account; never a scoped Admin | ✅ | |
| PER-03 | **Effective role** on a record: the highest of the roles the user holds on the record's perimeter, directly or through one of their groups (step 5, SOC-10); Admin everywhere; the role per perimeter prevails over the AD role (D4) | ✅ | |
| PER-04 | Every practice record **carries a perimeter**, mandatory at creation; offered by default when the user has only one perimeter (selector hidden); one only creates in a perimeter one is assigned to (403), never in a deleted perimeter (400) | ✅ | |
| PER-05 | **Visibility**: a user sees the records of their perimeters; the **shared catalogues** (service catalogue, published articles) stay visible to everyone (ADR-0014, D2), read-only outside their perimeters; outside their perimeters, a record answers 404 (record and its own routes: history, impact of a CI, NIS 2 questionnaire, items and summary of a project, analyses and actions of a problem) | ✅ | |
| PER-06 | **Manager decisions** (authorise, approve, publish, validate, qualify a problem, reserved transitions) require the **Manager role on the record's perimeter**; project manager or perimeter manager for a project (PRJ-04) | ✅ | |
| PER-07 | **Changing a record's perimeter**: Manager of both perimeters, or Admin; traced in the audit log (SOC-20, field `perimeterId`). A child incident attached to a parent (INC-16) does not change perimeter, nor does a parent as long as it has open attached children: detach them first (400 otherwise); its resolved or closed children, which can no longer be detached, follow it, except those of a third perimeter (inherited link), which hold it back (maintainer's decisions of 2026-11-04, of 2026-11-09, of 2026-11-10 and of 2026-11-18) | ✅ | |
| PER-08 | **Links** between records of different perimeters: allowed if the user sees both; a link does not give access to the record of another perimeter: it is listed masked (“Record of another perimeter”, without a reference or a link), cannot be removed; linking to an invisible record answers like an unknown reference (400); impact of a CI, change conflicts, action linked to a gap of a NIS 2 assessment (summary, export, NIS-15 refusal), evidence of a NIS 2 answer (questionnaire, export, NIS-08) and CI at fault in a degraded service (CFG-18) mask in the same way | ✅ | |
| PER-09 | **Console, reporting, search, similar cases**: limited to the user's perimeters; the console's steering blocks, to the perimeters they **manage** (an AD User who is Manager of a perimeter has access, D4); the Admin sees everything; “Perimeter” filter (`?perimeter=`) in the console and reporting as soon as one has several perimeters | ✅ | |
| PER-10 | **Data migration**: at upgrade, an “Organisation” perimeter is created and receives every record; an account that **no assignment** designates (neither directly nor through its groups) is deemed assigned to this perimeter with its AD role (unchanged behaviour) (ADR-0014, D3). *Amended on 2026-10-12: the rule applied “as long as no assignment exists”; the first assignment created by the Admin would then have cut off every other account's access* | ✅ (attached by the `Perimeters` migration) | |
| PER-11 | Creations, modifications and deletions of perimeters and assignments are **traced** in the audit log (SOC-20) | ✅ | |
| PER-12 | Record of a perimeter: counters of the attached records per practice and list of the assignments | ✅ | |
| PER-13 | **Catalogues without a perimeter** (freeze periods CHG-25, standard change templates and their review CHG-26, CHG-27, request catalogue REQ-20, ends of support CFG-47, categories ADM-50): kept by the **Admin** or by a **manager of at least one perimeter**, directly or through a group, whatever their AD role (D4); an account of the AD Manager group assigned User everywhere cannot write to them (403). An account without an assignment keeps its AD role on “Organisation” (PER-10). *Maintainer's decision of 2026-10-26* | ✅ | |

## 4. Administration

**Administration › Perimeters** entry (Admin), see [frontend § Administration](frontend.md#administration):

- **List** of the perimeters (deleted ones included, greyed out, restorable), creation, renaming;
- **Record**: description, counters per practice (PER-12), assignments (added by
  searching the directory, user or group, Manager or User role; removal);
- Soft **deletion**, restoration, permanent deletion if nothing is attached (PER-01).

The **Users and roles** entry (SOC-26) shows, for each account seen, its AD role
and its assignments.

## 5. API

| Route | Policy | Role |
|---|---|---|
| GET `/api/perimeters` | User | My perimeters in service, with my role on each (selectors); all for the Admin |
| GET/POST/PUT `/api/admin/perimeters[/{id}]`, DELETE `…/{id}` (soft), POST `…/{id}/restore`, DELETE `…/{id}/purge` | Admin | Perimeter management |
| GET/POST `/api/admin/perimeters/{id}/assignments`, DELETE `/api/admin/assignments/{id}` | Admin | Assignments |
| `perimeterId` on each record and in the DTOs (creation, move); `?perimeter=` on the lists | according to PER-04 to PER-07 | Scope |

## 6. Acceptance scenarios

- **PER-06** — *Given* Lova, Manager of the “Headquarters” perimeter and User of the
  “Factory” perimeter, *when* she authorises a change of the Factory, *then* 403; a change of
  Headquarters, *then* it is authorised.
- **PER-04** — *Given* a user assigned to the “Headquarters” perimeter only, *when* they
  report an incident, *then* the incident carries Headquarters; in a perimeter they are not
  assigned to, 403.
- **PER-01** — *Given* a perimeter that carries incidents, *when* the Admin purges it,
  *then* 409 with the counters; soft-deleted, it disappears from the selectors and can be
  restored.
- **PER-10** — *Given* an existing installation without assignments, *after* the
  upgrade, *then* everything is attached to “Organisation” and everyone keeps their current rights.
