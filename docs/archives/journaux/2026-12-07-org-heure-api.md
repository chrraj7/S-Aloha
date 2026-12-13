# 2026-12-07 — Organisation (F16, 1a-1): the organisation's time, API side

<sub>[← Archives](../readme.md)</sub>

- **What**: first code step of workstream [F16](../../action-plan.md#organisation-f16)
  ([ADR-0029](../../decisions/adr-0029-organisation-identity-and-time.md)); five rules done,
  ORG-10, ORG-12, ORG-15, ORG-17 and ORG-18.
  - **Setting**: table `OrganisationSettings` (one row, migration `OrganisationSettings`), created at
    startup with `Discovery:TimeZone`, otherwise `Europe/Paris`; `GET/PUT /api/admin/settings/organisation`
    (Admin: IANA time zone, default working calendar, time of the digest; recorded in the audit log),
    `GET /api/organisation` (without signing in, the time zone only at this step), `GET /api/organisation/calendar`
    (default calendar, for step 1a-2); “Organisation time” component of the Health page.
  - **Organisation clock** (`OrganisationClock`) instead of `DateTime.UtcNow.Date`: console,
    reporting (periods, tolerances, grouping by month), delays of actions, milestones and
    requests, reviews, audit log, year of references, default review date. A calendar
    date, stored at midnight UTC, is compared with the organisation's date of the day; an instant
    (the deadline of a request) with the organisation's midnight.
  - **SLA**: a service without a time zone counts in the organisation's. **Discovery**: time zone read again at
    each pass, the old silent fallback on UTC removed. **Daily digest**: at the set time.
- **Why**: in Papeete, an action became overdue at 2 pm on the very day of its deadline; a
  service without a time zone read its working hours in UTC; the daily digest drifted from one day to the next.
- **Checked**: the API's image (`aspnet:10.0`, Ubuntu 24.04) carries tzdata 2026f; the SLA deadlines are
  computed at creation and kept, so ORG-15 applies to the incidents created after the upgrade.
- **Tests**: `OrganisationClockTests` (Papeete, Nouméa, Paris summer and winter, daylight saving time that skips
  midnight, time of the digest, service without a time zone) and `OrganisationTests` (public reading, setting and
  refusals, log, Health; an action due on 7 December in Papeete, with a fixed clock: not
  overdue at 2 pm on the 7th, overdue at midnight on the 8th); API suite green; OpenAPI snapshot: two views
  added, no contract changed.
- **Next**: step 1a-2, the interface (display and entry in the organisation's time zone, page
  Administration › Organisation, default calendar of a service, exports).
- **Documentation**: `docs/reference/organisation.md`, `practices/readme.md` (summary: 461 ✅, 11 🔜),
  `administration.md`, `operations.md` (`Discovery:TimeZone`), `database.md`,
  `docs/action-plan.md`, note `changelog.d/org-10-18.md`
- **Commit**: organisation's time, API side (ORG-10, ORG-12, ORG-15, ORG-17, ORG-18)
