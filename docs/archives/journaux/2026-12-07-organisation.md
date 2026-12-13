# 2026-12-07 — Organisation: identity and time set by the Admin (F16, specification)

<sub>[← Archives](../readme.md)</sub>

- **What**: new workstream **F16**, decided and specified the same day.
  [ADR-0029](../../decisions/adr-0029-organisation-identity-and-time.md) (proposed) and
  [organisation](../../reference/organisation.md): 16 rules in batch 3, ORG-01 to ORG-07
  (identity: name, short name, light and dark logo, sign-in message, support contact,
  public reading) and ORG-10 to ORG-18 (time: organisation's time zone, calendar dates
  never converted, “today” on the server side, display and entry, services without a time zone,
  default working calendar, discovery, daily digest at a fixed time).
- **Findings at the origin** (`main` d4a2b4e): “S-Aloha” hard-coded in the title, the panel,
  the sign-in page and the subject of emails; no logo; “today” computed in UTC
  (some twenty calls, including the overdue “from the next day”); display in the
  browser's time zone, dates without a time included (the day before west of Greenwich); a service without a
  time zone counts its SLAs in UTC; discovery set by `Discovery:TimeZone`; daily digest
  over a sliding 24 hours. In Papeete, an action becomes “overdue” at 2 pm on the day of its
  deadline.
- **The maintainer's decisions**: co-branding, the “Source code · AGPLv3” link cannot be set;
  times in the organisation's time zone for everyone; services without a time zone in the organisation's
  time zone; without a setting, nothing changes on screen; regulatory identity later;
  “Time” step before the launch, “Identity” afterwards; no organisation name in the
  demo for the December screenshots; subject of emails “<short name>: …”; time
  of the daily digest set by the Admin alone.
- **Why**: that everyone recognises their organisation's tool, and that “today”,
  “overdue” or a displayed time mean the same thing for everyone, whatever the workstation.
- **Next**: step 1a “Time” (ORG-10 to ORG-18), then 1b “Identity” (ORG-01 to ORG-07);
  to check in 1a: tzdata in the API's image, SLA deadlines stored or recomputed.
- **Documentation**: `docs/decisions/` (ADR-0029, index), `docs/reference/organisation.md`,
  `docs/reference/practices/readme.md` (summary: 456 ✅, 16 🔜),
  `docs/reference/administration.md`, `docs/reference/operations.md`, `docs/readme.md`,
  `docs/action-plan.md`
- **Commit**: specification of the organisation (F16)
