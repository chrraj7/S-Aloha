# 2026-12-07 — Organisation (F16, 1a-2): the organisation's time, interface side

<sub>[← Archives](../readme.md)</sub>

- **What**: second code step of workstream [F16](../../action-plan.md#organisation-f16)
  ([ADR-0029](../../decisions/adr-0029-organisation-identity-and-time.md)), after the API
  ([journal](2026-12-07-org-heure-api.md)); four rules done, ORG-11, ORG-13, ORG-14 and ORG-16:
  the organisation's time is done, the seven rules of identity remain (step 1b).
  - **Organisation's time zone in the interface**: read without signing in (`GET /api/organisation`) before the
    first display (`core/organisation.js`), the workstation's time failing a response; all the
    date functions of `core/fields.js` carry it. An **instant** is shown in this time zone, followed by the
    offset when the workstation's differs (“09:12 UTC+1”); a **calendar date** has its own
    functions (`calendarFr`…) and is never converted; the deadline of a request, day entered or
    instant computed, has its own (`dueDateFr`).
  - **Entry**: the “date and time” fields (forms, freeze periods, awareness of an
    incident, submission of a notification) are read in the organisation's time and say so below the field
    (“Paris time”).
  - **Organisation's days**: “today” (delays, reviews due, end-of-support dates), the
    periods of reporting and of the audit log, the change schedule (weeks of
    the organisation) and the scale of upcoming changes.
  - **Administration › Organisation**, “Time” card: time zone in a list with search, time of
    the organisation, default working calendar, time of the daily digest; applied as soon as
    saved. The form of a new service is prefilled with this calendar.
  - **CSV exports** of reporting and of the audit log: times in the organisation's time zone, named
    in the column header.
- **Why**: in Papeete, a deadline of 7 December was shown on the 6th; in a team spread
  between Paris and Mahajanga, the same displayed time did not designate the same instant.
- **Found on the way, fixed in the same PR**: on the API side, four day computations were
  still in UTC (dated follow-ups, current week and SLAs to review of the dashboard, NIS 2 evidence
  of discovery); the deadline of a request entered as a day, stored at midnight UTC, became overdue
  from that very day west of Greenwich: it is now compared with the date of the day, and a
  computed deadline with the organisation's midnight.
- **Tests**: interface, `core/organisation.test.jsx` (Paris and a workstation in Antananarivo, Papeete,
  Nouméa, Kolkata, daylight saving time; form, record, export, Administration › Organisation page,
  prefill of a service) and the change schedule in Nouméa; `coherence.f15.test.js`
  now refuses the day in UTC and the workstation's time outside `core/fields.js`; complete suite
  green, and also with a workstation set to Pacific/Tahiti, except a test that sets no organisation
  time zone and therefore expects the workstation's date. API, `OrganisationTests` (request due on a day
  entered in Papeete, export of the log in Nouméa) and `OrganisationClockTests` (deadline entered or
  computed, to the west and to the east).
- **Documentation**: `docs/reference/organisation.md`, `practices/readme.md` (summary: 465 ✅,
  7 🔜), `frontend.md`, `administration.md` (ADM-31), `reporting.md` (REP-08),
  `practices/service-request-management.md` (REQ-30), `practices/service-level-management.md`
  (default time zone of a service), `docs/action-plan.md`, note `changelog.d/org-11-16.md`
- **Commit**: organisation's time, interface side (ORG-11, ORG-13, ORG-14, ORG-16), PR #524
