# 2026-12-11 — The organisation's day: respect of lead times of requests and dated follow-ups (#528, #529)

<sub>[← Archives](../readme.md)</sub>

- **What**: two remainders of the move to the organisation's time (F16).
  - **#528, REQ-41**: the rate of respect of lead times compared the instant of fulfilment with the deadline;
    an entered deadline, stored at midnight UTC, made a request fulfilled that
    day count as “overdue”. An entered deadline now holds until the end of its day for the organisation;
    a computed deadline stays an instant.
  - **#529, SOC-21**: four dated follow-ups wrote the UTC date of an instant (implementation of a
    change, last activity of a problem, last verification of a CI, computed deadline
    of a request); they give the organisation's date (ORG-13). Calendar dates do not
    change.
- **To know**: the label of a follow-up also serves to notify it only once; an event whose
  displayed date changes with this fix may be notified a second time after the upgrade.
- **Checked**: two API tests added (a request due on the day of its fulfilment and one due the
  day before; a change planned at 20:00 UTC with the organisation in Nouméa), which fail on the code
  from before; neighbouring classes green (32 tests).
- **Documentation**: `docs/reference/practices/service-request-management.md` (REQ-41),
  `docs/reference/reporting.md` (REP-60), `docs/reference/business-rules.md` (SOC-21)
- **Commit**: #528, #529
