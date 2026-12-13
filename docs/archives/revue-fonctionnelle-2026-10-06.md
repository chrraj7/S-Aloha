# Functional review — problem management and administration console, 2026-10-06

<sub>[← Documentation](../readme.md)</sub>

> **Archive document, frozen.** Dated finding, established on commit `1be5879`. It is
> not updated: the fixes will go into the code, what remains true into
> [`reference/`](../reference/), what remains to be done into
> [`action-plan.md`](../action-plan.md).

## Scope and method

- **Problem management module**: declaration, qualification, life cycle, root cause
  analyses (5 Whys, Ishikawa, FTA), corrective actions and RACI, cross-cutting
  follow-up, reporting.
- **Console**: “My console” per role, and what the application offers an
  Administrator.

Two stages:

1. **Reading** of the backend code (`backend/Modules/ProblemManagement/`, `backend/Core/`)
   and the frontend code (`frontend/src/modules/problem-management/`, `frontend/src/core/`),
   compared with [`business-rules.md`](../reference/business-rules.md).
2. **Execution**: real API on a disposable PostgreSQL database, signed tokens for the
   three roles (AD is not reachable from the review workstation), 15 scripted scenarios
   on the API and walkthroughs in a browser (headless Chromium).

Each finding carries its evidence: **[executed]** = reproduced, **[reading]** = established by
reading the code only.

## Summary

| Severity | Count | In one sentence |
|---|---|---|
| 🔴 Blocker | 3 | No analysis can be created from the interface, and declaring problems is blocked for good after a deletion |
| 🟠 Major | 8 | FTA unusable, “My actions” incomplete or empty depending on case or groups, wrong MTTR, no editing or deletion in the interface |
| 🟡 Rule not met | 6 | The API accepts made-up statuses, an empty RACI on modification, a closure with open actions |
| ⚪ Missing | 1 | **There is no administration console** |

What works and was checked: the rights per role on the API (User, Manager,
Admin: 403 in the right places), the priority computation impact × urgency, the composition
of the console on the server side and the order “To handle” / “To follow up”, viewing and
editing an existing 5 Whys analysis, reporting.

## 🔴 Blockers

### B1 — Impossible to create an analysis from the interface [executed]

A click on “+ 5 Whys”, “+ Ishikawa” or “+ Fault tree” crashes
the tab: empty screen, `SyntaxError: "undefined" is not valid JSON`.

Cause: `ProblemDetail.jsx`, component `Rca`,
`useState(current ? JSON.parse(current.dataJson) : {})`. The argument is evaluated again at
**each render**; an analysis being started (`{ method, id: null }`) has no
`dataJson`. This affects the first analysis of a problem as well as the following ones.
The “Investigation and diagnosis” step of the process is therefore inaccessible; the
analyses visible on the screenshots had been created through the API.

### B2 — After a problem is deleted, no more declarations possible [executed]

Reference = `PRB-YYYY-` + (number of problems of the year + 1). If PRB-2026-0002 is deleted
out of three, the computation gives 0003 again, which already exists: the unique index
answers 500. **All** the following creations fail, without a time limit
(observed: 500, 500, 500). Only an Admin can delete, and they have no interface
to do so (M8): today, the blocking only happens through the API.

### B3 — Simultaneous declarations fail [executed]

On a clean database, 5 simultaneous declarations: **1 succeeds, 4 answer 500**
(same reference computation, same unique index). Likely as soon as several people
declare at the same time.

## 🟠 Major issues

### M1 — Fault tree (FTA): typing loses focus at each character [executed]

Typing “Disk full” into a cause, the field keeps only “D”. The `Node`
component is defined **inside** the render of `FtaTree`; at each keystroke, React recreates it and
unmounts the field. The method is unusable.

### M2 — “My actions” depends on the case of the entered identifier [executed]

The token carries the identifier **as typed** at sign-in (`AuthController`), not the
directory's `sAMAccountName`, whereas AD ignores case. Signed in as
`Tiana.Ravelo` instead of `tiana.ravelo`: “My actions” goes from 1 to **0**. Same
effect on “My declared problems”, the “My assignments” filter and the
`CreatedBy` of new problems.

### M3 — Actions entrusted to an AD group appear for nobody [executed]

“My actions” only compares `AssigneeId == identifier`. An action whose R is
a group (`GRP-RESEAU`) appears in no member's console: the token does not carry
the groups, the console has no way of knowing it. Yet the RACI picker explicitly offers
groups.

### M4 — Reopening a closed problem distorts the MTTR [executed]

Moving from “Closed” to “Under analysis” keeps `ClosedAt`. Reporting then computes an
MTTR (0 d) **while no problem is closed**, and a reopened problem keeps
counting as resolved.

### M5 — Case-sensitive search [executed]

`q=alpha` → 0 results, `q=Alpha` → 1 (`Contains` translated into `LIKE` under PostgreSQL).

### M6 — An action due today is “overdue” from the morning [executed]

The entered deadline (date only) is stored at midnight UTC, then compared with “now”.
An action due today is flagged as overdue from 3 am, Madagascar time, and
rises to the top of the console.

### M7 — No editing of an existing action [reading]

Only the status can be changed in the interface: neither the title, nor the deadline, nor the RACI.
To reschedule an overdue action (which the console asks for), it has to be created again.

### M8 — No deletion in the interface [executed]

The API allows deleting analyses and actions (Manager) and problems (Admin),
but no button exists, including for an Admin. Duplicates and entry errors
cannot be cleaned up.

## 🟡 Business rules the API does not enforce

| # | Finding | Evidence |
|---|---|---|
| R1 | Status, impact, urgency, analysis method and RACI role are free strings: `status: "Made-up status"`, `impact: "Huge"` → **200**, priority silently at P4 | [executed] |
| R2 | RACI rules (at least one R, exactly one A) checked **at creation only**: modification with an empty RACI → **200** | [executed] |
| R3 | The completion date of a finished action is rewritten at each save (a simple rename → new date) | [executed] |
| R4 | Unconstrained life cycle: closing a problem that has 3 open actions → **200**; any step back is allowed (Closed → New) | [executed] |
| R5 | Any User can cancel or reassign someone else's action (→ 200), in line with the current rules, but **without any history**: neither who, nor when, nor the old value | [executed] |
| R6 | AD unreachable: the directory search answers 500 (empty RACI picker without a message); at sign-in, the connection error is swallowed and the user reads “invalid credentials” | 500 [executed]; sign-in [reading] |

## ⚪ Administration console

**It does not exist.** An Admin's console is **identical** to that of a
Manager: same server-side query (`role is "Manager" or "Admin"`), same
blocks, and the navigation has no administration entry. Being Admin only gives the
right to delete a problem through the API (B2, M8).

What an administration console should cover, in view of the findings above:

- **Access**: who has which role, and control of the AD groups → roles mapping, today
  editable only in `appsettings.json` or the environment variables.
- **Health**: database, AD reachable or not (R6), deployed version.
- **Reference data**: categories and services assigned, today as free text. The
  reporting per category fragments as soon as the first typo is made (“Réseau” /
  “reseau”).
- **Audit log**: who changed what and when (R5), deletions included.
- **Clean-up**: deletion and merging of duplicates (M8).

## Hygiene noted in passing

- `puppeteer-core` is in the frontend's `dependencies`, added in commit
  `b4121bc` for the screenshots, and is imported nowhere: it weighs down
  `npm install` in the Docker image.
- No automated test, neither backend nor frontend: the fifteen scenarios of this review
  exist only in a disposable script.

## Proposed order of correction

1. **B1, B2, B3** — the process is blocked. Short fixes: lazy evaluation
   (or initialisation in `start`) on the `Rca` side; reference drawn from a PostgreSQL
   sequence (or from the existing maximum + 1, under a lock). To be closed with a test each.
2. **M1, M2, M4, M5, M6** — local fixes, with no decision to take.
3. **R1 to R4** — validation on the API side; R4 requires deciding the allowed transitions
   (business rule to write before the code).
4. **M3, M7, M8, R5 and the administration console** — workstreams that require a
   decision: groups in the token or resolution on the fly, history of
   changes, scope of the administration console.
