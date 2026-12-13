# 2026-12-12 — Records: header across the full width, tab in the address

<sub>[← Archives](../readme.md)</sub>

- **What**:
  1. a record's header is no longer capped at 70 characters wide; its items are separated by a
     regular space, no longer by a "·"; "Practice rules" no longer touches the action buttons;
     the mention "only a manager can modify it" is no longer stuck to the tabs;
  2. an item in the header can carry a tone (`{ text, tone }`): an exceeded response or
     resolution deadline of an incident and a late request become red badges;
  3. the open tab lives in the address (`?tab=…`), like those of the inventory and of
     resilience.
- **Why**: design audit of 2026-12-11 (A14, A24). At 1,440 px, the header wrapped at around
  560 px while 1,160 px were free; "Resolution expected before 25/11/2026", sixteen days
  overdue, was in grey at the same level as "Created by"; a link to a record's history did not
  exist, and returning from a linked record fell back on Information.
- **Verified** on the laboratory: header of a late incident and of a late request on one
  1,080 px line, deadlines in red, 12 px between the buttons and "Practice rules";
  `?tab=historique` opens the history, a click on Links writes `?tab=liens`, Information
  clears the parameter; no overflow at 390 px.
