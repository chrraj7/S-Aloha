# 2026-12-12 — Records: an action's lateness in the problem, visible labels

<sub>[← Archives](../readme.md)</sub>

- **What**:
  1. in a problem record, a late corrective action shows its due date in red and the "late"
     badge; the calculation is that of the list of actions (a single function, `overdue`,
     exported by `Actions.jsx`); the status list of an action has a name read by screen
     readers;
  2. "Reference of the parent incident" ("Same outage" box), "Requalify as" and "Requalification
     reason" ("Non-standard need" box) have a label written above the field; the examples start
     with "E.g.:" so as not to read as an entered value.
- **Why**: design audit of 2026-12-11 (A34, A36). An action's lateness could be read in
  `/actions` and not in the record of the problem that carries it; a field without a visible
  label had only its example, "INC-2026-0042", which looked like a reference already entered.
- **Verified** on the laboratory: two late actions flagged in the record of their problem;
  visible labels on an incident and a request; no page error.
- End of batch 4 of the audit.
