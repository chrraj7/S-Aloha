# 2026-12-11 — On a phone, one card per row

<sub>[← Archives](../readme.md)</sub>

- **What**: below 640 px, a table that carries the `cards` class shows each row as a card.
  First application: the common register (incidents, requests, problems, changes, CIs,
  services, agreements, articles, improvements, projects, assessments), the corrective actions and
  the queue of Assisted CMDB proposals. In a register: reference and status at the top,
  title, then the practice's columns in pairs, each below its name. Nothing changes
  above 640 px.
- **Why**: design audit of the day. At 390 px, a table was 412 to 872 px wide
  for 356: three columns visible, the status, the deadline or the “Apply” and
  “Reject” buttons off the screen, without anything announcing it.
- **The maintainer's decision**: the card per row, rather than keeping the scrolling with a
  frozen column.
- **Choices**: attributes on the cells (`data-label`, `data-cell`) and a CSS rule,
  rather than a second render: the table stays the same above 640 px, and the pattern extends
  table by table.
- **Checked** on the laboratory at 390 px, on thirteen pages: no table or page wider
  than the screen, no link or button off screen; at 1,440 px, tables unchanged.
- **Remaining**: the other tables (inventory, schedule, audit log, record tabs,
  settings) still scroll sideways on a phone; at 1,024 px, the priority of the register
  columns remains to be done.
