# 📐 Project management

> ITIL general management practice *Project management*. Code:
> `backend/Modules/ProjectManagement`, `frontend/src/modules/project-management`. Rule
> prefix: **PRJ**. Common core and conventions (✅ / 🔜, batches):
> [business rules](../business-rules.md). The method switches the components on:
> [ADR-0015](../../decisions/adr-0015-project-management-active-method-components.md).

<sub>[← Business rules](../business-rules.md) · [All practices](readme.md)</sub>

## 1. Purpose and scope

*ITIL purpose (project management): ensure that all the organisation's projects are
successfully delivered, by planning, delegating, monitoring and maintaining control of all
their aspects, and keeping the motivation of the people involved.*

A **project** has a start, an end, a project manager, a budget and a method. The IT department
carries out in it what goes beyond a change: migration, redesign, roll-out of a new service,
compliance work. The **method** chosen at creation (Scrum, Kanban, V-model,
PRINCE2 or Hybrid) **switches on the components** the project needs — backlog, sprints,
phases, milestones, risks… — and only those: the record of a Kanban project shows neither
sprint nor burndown.

The project is linked to the ITIL practices it touches: **changes** it puts into
production, **problems** it fixes, **improvements** it delivers, **CIs** and
**services** it creates or modifies.

Out of scope: portfolio management (arbitration between projects), time recording,
management of resources and their workload, the interactive Gantt chart.

## 2. Roles and rights

| Role | Application role | Responsibilities |
|---|---|---|
| Project manager | AD owner of the project (`Owner`, user account) | Creates and scopes the project, chooses the method, plans, approves deliverables and stage ends |
| Project team | Everyone | Maintains the backlog and the board, moves the deliverables forward, declares risks and project issues |
| Manager | Manager | Validates the project at the end of scoping; same rights as the project manager, on all projects |

| Action | User | Project manager | Manager | Admin | Status |
|---|---|---|---|---|---|
| Create a project (with no manager appointed, the creator becomes it) | ✔ | — | ✔ | ✔ | ✅ PRJ-01 |
| Validate the project (Scoping → In progress) | ✘ | ✘ | ✔ | ✔ | ✅ PRJ-08 |
| Change the project, its method, its phases or stages, milestones and sprints | ✘ | ✔ | ✔ | ✔ | ✅ PRJ-02, PRJ-04 |
| Validate a deliverable, approve a PRINCE2 stage end | ✘ | ✔ | ✔ | ✔ | ✅ PRJ-11, PRJ-21 |
| Create and move work items; deliverables up to Delivered; risks, project issues | ✔ | ✔ | ✔ | ✔ | ✅ PRJ-11, PRJ-14, PRJ-15 |
| Delete an object of the project | ✘ | ✔ | ✔ | ✔ | ✅ PRJ-04 |
| Delete a project | ✘ | ✘ | ✘ | ✔ | ✅ PRJ-04 |

At creation, anyone can appoint another project manager; afterwards, only the project
manager or a manager change the project. The project manager **does not validate their own
project**: moving into execution is a manager's decision (PRJ-08).

## 3. Data

Common fields (reference `PRJ-YYYY-NNNN`, title, description, status, AD owner =
project manager, creator, dates): [common core](../business-rules.md#5-rules-shared-by-the-practices).
Link type: `project`.

### Project

| Field | Type | Mand. | Values / rule | Status |
|---|---|---|---|---|
| `Method` | text | ✔ | Scrum, Kanban, V-model, PRINCE2, Hybrid | ✅ PRJ-02 |
| `Components` | list | auto / Hybrid | Active components (§ Components) | ✅ PRJ-03 |
| `StartDate`, `TargetEndDate` | date | on validation | Required to move to In progress | ✅ PRJ-08 |
| `Budget`, `ActualCost` | decimal | | Budget and actual cost (cost tolerance) | ✅ PRJ-32 |
| `ValidatedBy`, `ValidatedAt` | text, date | auto | Validation by a manager | ✅ PRJ-08 |
| `AbandonReason` | text | on abandonment | Reason | ✅ PRJ-09 |

### Components

The method sets the components (PRJ-03); only a **Hybrid** project chooses them. A
switched-off component keeps its data, hidden; creating an object of an inactive component ⇒
400 "Component not switched on for this project".

| Component | Scrum | Kanban | V-model | PRINCE2 | Hybrid (default) |
|---|---|---|---|---|---|
| Backlog (work items) | ✔ | ✔ | | | ✔ |
| Sprints | ✔ | | | | ✔ |
| Board | ✔ | ✔ | | | ✔ |
| Burndown | ✔ | | | | ✔ |
| Phases | | | ✔ | | ✔ |
| Management stages | | | | ✔ | |
| Milestones | | | ✔ | | ✔ |
| Deliverables | | | ✔ | | ✔ |
| Risks | | | | ✔ | ✔ |
| Project issues | | | | ✔ | |
| Business case | | | | ✔ | |
| Tolerances | | | | ✔ | |

### Objects of the project

| Object | Fields | Statuses | Rule |
|---|---|---|---|
| **Phase** (V-model) | Name, order, dates | Upcoming → In progress → Done, freely (project manager, Manager) | PRJ-10 |
| **Stage** (PRINCE2) | Name, order, dates, `ApprovedBy`, `ApprovedAt` | Upcoming → In progress → Done; Done only through the stage end approval | PRJ-20, PRJ-21 |
| **Milestone** | Name, due date, reached on | Overdue if the due date has passed without it being reached | PRJ-30 |
| **Deliverable** | Name, `ValidatedBy`, `ValidatedAt` | To produce → In progress → Delivered → Validated | PRJ-11 |
| **Work item** | Type (User story, Task, Bug), title, points (0 to 100), acceptance criteria, backlog rank, sprint, `CompletedAt` | To do → In progress → In review → Done | PRJ-14 |
| **Sprint** | Goal, start, end | Scheduled → Active → Closed | PRJ-12 |
| **Risk** | Probability 1–5, impact 1–5, criticality = P × I, response (Avoid, Reduce, Transfer, Accept, Share), owner | Open, Closed | PRJ-15 |
| **Project issue** | Type (Request for change, Off-specification, Problem or concern), severity, resolution | Open, Closed | PRJ-15 |
| **Business case** | Justification, expected benefits, costs, timescales, main risks | — | PRJ-06 |
| **Tolerances** | Time (days), cost (%), scope and quality (text) | — | PRJ-31, PRJ-32 |

A **project issue** (PRINCE2: *issue*) is not an ITIL incident: it concerns the
project (request to change the scope, deviation from the specification), not a service
in production.

## 4. Life cycle

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Scoping
    Scoping --> InProgress : Manager (validation)
    InProgress --> Suspended
    Suspended --> InProgress
    InProgress --> Closed
    Scoping --> Abandoned : reason
    InProgress --> Abandoned : reason
    Suspended --> Abandoned : reason
    InProgress : In progress
```

| From → To | Who | Conditions (400 otherwise) | Effects | Status |
|---|---|---|---|---|
| — → Scoping | Everyone | Title, method | Reference; the method's components; phases (V-model) or stages (PRINCE2) proposed | ✅ PRJ-01, PRJ-10, PRJ-20 |
| Scoping → In progress | Manager, Admin (403 for the project manager) | Project manager appointed, start and target end; justified business case if the component is active | `ValidatedAt`, `ValidatedBy` | ✅ PRJ-06, PRJ-08 |
| In progress ↔ Suspended | Project manager, Manager | No new validation on return | | ✅ PRJ-05 |
| In progress → Closed | Project manager, Manager | | | ✅ PRJ-05 |
| Scoping, In progress, Suspended → Abandoned | Project manager, Manager | Reason | | ✅ PRJ-09 |
| Closed, Abandoned → … | — | Final statuses; the objects of the project are frozen | | ✅ PRJ-05, PRJ-07 |

## 5. Business rules

| ID | Rule | Status | Batch |
|---|---|---|---|
| PRJ-01 | Any role creates a project; with no project manager appointed, the creator becomes it (`Owner`) | ✅ | |
| PRJ-02 | The **method** (Scrum, Kanban, V-model, PRINCE2, Hybrid) is chosen at creation and changed by the project manager or a manager | ✅ | |
| PRJ-03 | The method **sets the components** (§ 3); only a Hybrid project chooses them, failing which it receives the default selection. Object of an inactive component ⇒ 400; data of a switched-off component kept, hidden | ✅ | |
| PRJ-04 | The project, its method, its phases or stages, milestones and sprints are changed by the **project manager** or a **manager** (403 otherwise); same rule to delete an object of the project; deleting a project: Admin | ✅ | |
| PRJ-05 | **Constrained transitions** per § 4 (SOC-05); Closed and Abandoned are final | ✅ | |
| PRJ-06 | No launch (In progress) without a **justified business case** when the component is active | ✅ | |
| PRJ-07 | Closed or Abandoned project: its objects **can no longer be changed** (400), stage end approval included (PRJ-21) | ✅ | |
| PRJ-08 | **Validation**: Scoping → In progress by a manager only (403 for the project manager, even on their own project); requires a project manager, start and target end; sets `ValidatedAt`, `ValidatedBy`. Suspended → In progress does not ask for validation again | ✅ | |
| PRJ-09 | Reasoned **abandonment** (`AbandonReason`) | ✅ | |
| PRJ-10 | **V-model** project: 8 phases proposed at creation, changeable (Specifications, High-level design, Detailed design, Development, Unit testing, Integration testing, Acceptance, Go-live) | ✅ | |
| PRJ-11 | **Deliverables**: To produce → In progress → Delivered → Validated; only the project manager or a manager validate (`ValidatedBy`, `ValidatedAt`) | ✅ | |
| PRJ-12 | **Sprints**: Scheduled → Active → Closed; only one Active at a time; an Active sprint has dates; closing it sends its unfinished items back to the backlog; a Closed sprint is not reopened and receives nothing more | ✅ | |
| PRJ-13 | Sprint **burndown**: points remaining at the end of each day and ideal line, calculated from the completion dates | ✅ | |
| PRJ-14 | **Work items** (User story, Task, Bug): created and moved by everyone; points 0 to 100; backlog rank (a new item goes to the end); `CompletedAt` set on entering Done, cleared on leaving it | ✅ | |
| PRJ-15 | **Risk register** (criticality = probability × impact, critical at 15 and above) and **project issue register** (closed with a resolution), open to everyone | ✅ | |
| PRJ-20 | **PRINCE2** project: stages Starting up, Initiation, Delivery 1, Closing proposed at creation | ✅ | |
| PRJ-21 | A **stage** moves to Done only through the **stage end approval** (project manager or manager), which sets `ApprovedBy`, `ApprovedAt` and opens the next stage | ✅ | |
| PRJ-22 | **Forecast** of the end date (velocity, progress of the phases) for the time tolerance | ✅ (`ProjectHealth.ForecastEnd`: velocity of the closed sprints, otherwise planned end of the last unfinished phase shifted by the delay of the current phase, otherwise progress since the start; compared with the target end and the time tolerance; "Forecast end" indicator of the summary) | |

## 6. Summary, calculations and alerts

Project summary: `GET /api/projects/{id}/summary`.

| ID | Rule | Status | Batch |
|---|---|---|---|
| PRJ-30 | **Progress** per component: items and points, phases, deliverables, milestones including those **overdue** (due date passed, not reached) | ✅ | |
| PRJ-31 | **Time tolerance**, as of today: *On target* until the target end, *To watch* until target end + tolerance in days, then *Out of tolerance*; *Not applicable* if a piece of data is missing or if the project is closed | ✅ | |
| PRJ-32 | **Cost tolerance**: *On target* if actual cost ≤ budget, *To watch* up to budget × (1 + tolerance %), then *Out of tolerance*; *Not applicable* as in PRJ-31 | ✅ | |
| PRJ-33 | Open risks, **critical** risks, open project issues | ✅ | |
| PRJ-34 | Console: projects out of tolerance and overdue milestones (Follow-ups, project manager and managers); projects to validate (Decisions); my projects (My work) | ✅ | |
| PRJ-35 | **Portfolio** (`/projects/portfolio`, Projects workspace): the In progress or Suspended projects of the user's perimeters (the filter keeps one, as soon as there are several) — their number and the suspended ones, the average progress ([REP-32](../reporting.md)), the projects out of time or cost tolerance (PRJ-31, PRJ-32), the open risks and the critical ones (score ≥ 15, PRJ-15); the progress table, out of tolerance first, then to watch, with the link to each record; the projects by method; the risk matrix ([REP-34](../reporting.md)). Same data as the reporting's "Changes & projects" tab | ✅ (2026-12-11) | |

## 7. Links with other practices

| Link | Direction | Rule | Status |
|---|---|---|---|
| Project → Change | The project's go-lives | Manual link (SOC-12) | ✅ |
| Project → Problem | Problem fixed by the project | Manual link | ✅ |
| Project → Improvement | Improvement delivered by the project | Manual link | ✅ |
| Project → CI, Service | CIs and services created or modified | Manual link | ✅ |

## 8. Console and indicators

Console ✅ (PRJ-34): projects in scoping to validate (Decisions, managers); projects out of
tolerance — time, cost or forecast end — or with overdue milestones (Follow-ups: managers; the
project manager in My work); my projects (My work). Project indicators: summary
PRJ-22, PRJ-30 to PRJ-33.

| Indicator | Calculation | Status |
|---|---|---|
| Volume by status and by method | By method, In progress or Suspended projects: portfolio (PRJ-35); by status: to come | 🔜 |
| Projects out of tolerance | PRJ-31, PRJ-32 | ✅ (portfolio: PRJ-35; reporting: [REP-05 to REP-07](../reporting.md)) |

## 9. API

| Route | Policy | Role |
|---|---|---|
| `GET /api/projects` (filters `status`, `q`, `owner`), `GET /api/projects/{id}` | User | Register, record |
| `POST /api/projects` | User | Creation (PRJ-01) |
| `PUT /api/projects/{id}` | Project manager, Manager; Scoping → In progress: Manager | Header, method, components, business case, tolerances, transitions |
| `DELETE /api/projects/{id}` | Admin | Deletion |
| `GET /api/projects/{id}/summary` | User | Summary (PRJ-30 to PRJ-33) and end forecast (`forecast`: date, method, basis, tolerance — PRJ-22) |
| `…/{id}/phases`, `…/milestones`, `…/sprints` (GET, POST, PUT, DELETE) | Read: User; write: project manager, Manager | Phases or stages, milestones, sprints |
| `POST …/{id}/phases/{phaseId}/approve` | Project manager, Manager | Stage end approval (PRJ-21); 400 on a Closed or Abandoned project (PRJ-07) |
| `GET …/{id}/sprints/{sprintId}/burndown` | User | Burndown: total, then per day the ideal line and the remaining points (PRJ-13) |
| `…/{id}/deliverables` | User; Validated: project manager, Manager | Deliverables (PRJ-11) |
| `…/{id}/workitems`, `…/risks`, `…/issues` | User | Work items, risks, project issues |

The objects of a project are deleted by the project manager or a Manager. A resource
whose component is not active answers 400: phases (`phases` or `stages`), milestones,
deliverables, sprints, work items (`backlog` or `board`), risks, project issues.

## 10. Acceptance scenarios

- **PRJ-01** — *When* a User creates a project with no manager appointed, *then* they are its project manager and the project is in Scoping.
- **PRJ-03** — *Given* a Kanban project, *when* a sprint is created, *then* 400 "Component not switched on for this project".
- **PRJ-06** — *Given* a PRINCE2 project without a justification, *when* a Manager moves it to In progress, *then* 400.
- **PRJ-08** — *When* the project manager (User) moves their project from Scoping to In progress, *then* 403; a Manager can, `ValidatedBy` is set.
- **PRJ-12** — *Given* an Active sprint, *when* a second one is activated, *then* 400; on closure, its unfinished items go back to the backlog.
- **PRJ-15** — *When* a risk has probability 3 and impact 5, *then* its criticality is 15 and it is critical.
- **PRJ-21** — *When* the project manager approves the end of the Initiation stage, *then* it is Done and Delivery 1 moves to In progress.
- **PRJ-35** — *Given* three ongoing projects, one out of time tolerance and one to watch, *when* the portfolio is opened, *then* "Projects out of tolerance" is 1 (time: 1, cost: 0) and the table ranks them in this order: out of tolerance, to watch, on target.
