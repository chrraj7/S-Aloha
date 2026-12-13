# 2026-12-11 — Tab bars wrap, record header on a phone

<sub>[← Archives](../readme.md)</sub>

- **What**:
  1. every tab bar (`.tabs`) wraps instead of scrolling horizontally; the faded edge and the
     re-centring added the same day for reporting no longer serve a purpose and are removed from
     `Tabs.jsx`;
  2. the accessible name of a record tab separates the label from its count ("Links 6", no longer
     "Links6");
  3. the items in a record header (`.meta-item`) are non-breaking only above 640 px.
- **Why**: the day's design audit. At 1,024 px, eight tab bars overflowed their space (project
  record 922 px for 664 visible, service 896, problem 872 to 893, network discovery 865…) and
  "History" or "Attachments" went off the screen; on a phone, every record. A tab's focus ring
  was clipped by the scrolling frame. On a phone, a change record was 541 px wide for 390: a
  non-breaking authorisation item pushed the whole page.
- **Choice**: wrapping, as for reporting, rather than grouping the common tabs under a button
  (one more click, an accessibility pattern to extend).
- **Outside this change**: the console columns, the table frames and the "More" menu on a narrow
  screen are handled separately, the same day.
