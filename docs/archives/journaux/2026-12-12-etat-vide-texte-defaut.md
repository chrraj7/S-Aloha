# 2026-12-12 — Empty state of a register: a default title

<sub>[← Archives](../readme.md)</sub>

- **What**: `RecordList` gives "No record" as the title of the empty state when the
  configuration has no `empty`, or an `empty` object without a title; any explanation is kept.
- **Why**: reservation from the verification of #633 (neighbouring case examined): without
  `empty`, the rendering of the empty state read `title` on a missing value and the page failed.
  No delivered register was in that case; a module added later could have been.
