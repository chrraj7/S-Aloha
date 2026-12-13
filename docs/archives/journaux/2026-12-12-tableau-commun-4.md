# 2026-12-12 — Common table: common register and console

<sub>[← Archives](../readme.md)</sub>

- **What**: the common register (the eleven registers) and the console's follow-ups table
  go through `DataTable`, extended for them: `busy` (`aria-busy` attribute and placeholder rows
  while loading), `rowHeader` (the cell that names the row, `<th scope="row">`), `wrap`
  which accepts the class of a frame. In a phone card, the title opens the card; it only
  moves below the first line if the row carries a reference or a status; a sequence of
  references wraps instead of being cut.
- **Console, large screen**: the reason for a follow-up, a row header, inherited the style of
  the column headers (grey small capitals on a tinted background). It now reads as a
  cell. A defect predating the migration, fixed along the way.
- **Why**: priority given by the maintainer ("start with the common register and the
  console"), the two most viewed tables. On a phone, the follow-ups table overflowed
  its frame.
- **Verified** on the laboratory at 1,440 and 390 px: four registers and the console, no
  page error, no table wider than its frame; registers unchanged on screen.
