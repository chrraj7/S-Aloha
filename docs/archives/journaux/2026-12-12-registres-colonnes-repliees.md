# 2026-12-12 — Registers: secondary columns folded under the title

<sub>[← Archives](../readme.md)</sub>

- **What**: `DataTable` accepts `fold` columns. When the table's frame is 860 px or less, they
  leave the columns and are read under the row's title, as a grey line; the space freed goes to
  the title. The twelve registers declare their secondary columns.
- **Why**: design audit of 2026-12-11 (A2). At 1,024 px with the panel open, 664 px remain for
  the table; eight registers out of twelve needed more (682 to 845 px) and, on five, the Status
  column went off the screen.
- **Maintainer's decision** (issue 591): fold, rather than hide, switch to cards from 1,024 px
  or let it scroll; what says urgency stays in columns, what says who and what is folded.
- **Measured on the laboratory** at 1,024 px, on the twelve registers: before, 8 tables wider
  than their frame, 5 statuses off screen; after, no overflow, status visible everywhere.
  At 1,440 px, columns unchanged; at 390 px, card unchanged.
