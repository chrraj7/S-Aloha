# 2026-12-11 — Registers: the creation form no longer stays open

<sub>[← Archives](../readme.md)</sub>

- **What**: in the common register, the creation form follows the address. Opened by
  `?nouveau=1`, it closes when the address no longer asks for it; "Close" removes the request
  from the address. A filter set while typing keeps the form open.
- **Why**: reported by the maintainer ("the 'Report an incident' form is always displayed in
  front of all the records"). The form, 750 px high (more than 1,000 on a phone), opens above the
  list; once opened by "+ New" or from the menu, it stayed open on returning to the register
  through the menu, and "Close" left `?nouveau=1` in the address: it came back on reload and on
  returning from a record. Every register was affected.
- **Verified** on the laboratory: menu › Register, "Close" then reload, "Close" then record and
  back: the form stays closed.
- **Not changed**: the position of the form, above the list.
