# 2026-12-12 — Registers: the creation form takes the place of the list

<sub>[← Archives](../readme.md)</sub>

- **What**: in the common register, the creation form no longer opens above the list: while
  typing, it replaces it, along with its filters; "← Back to the register" brings back the list
  and removes `?nouveau=1` from the address. The "Close" button of the filter bar disappears.
  Addresses and creation links unchanged.
- **Why**: maintainer's decision of 2026-12-12, after their report the day before ("the 'Report
  an incident' form is always displayed in front of all the records"). The form is 750 px high,
  more than 1,000 on a phone: the list disappeared underneath.
- **Options set aside**: leaving it above the list; a side panel (too narrow for twelve fields,
  impossible on a phone); a separate page (one route per register and every creation link to
  change, for the same result on screen).
- **Consequence**: setting a filter while typing is no longer possible; the rule that kept the
  form open in that case is removed along with the case.
