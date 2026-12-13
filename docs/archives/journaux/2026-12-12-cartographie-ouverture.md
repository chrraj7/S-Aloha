# 2026-12-12 — Service mapping: readable on opening

<sub>[← Archives](../readme.md)</sub>

- **What**:
  1. the map no longer fits the window at any cost: its opening scale has a floor (0.6), and it
     is explored by dragging it; two buttons in its corner, "Show all" (the previous fit) and
     "Readable view";
  2. at 640 px and below, the table view opens by default, the map stays one click away;
  3. the sign of a continuity gap on a node is drawn (a "!" dot), no longer a character whose
     drawing depends on the system;
  4. each block carries the icon of its type, in the grammar of the icon set (service,
     application, server, database, data, network, storage, workstation, software, "Other" by
     default), tinted according to the element (CI, service, out of service); the type stays
     written (maintainer's request after seeing it on a test stack).
- **Why**: design audit of 2026-12-11, batch 10 (A41, end of A19), on the maintainer's decision
  of 2026-12-12 (#591). At 1,440 px, a 210 px node was rendered at about 80 px, its text at less
  than 5 px; at 390 px, the map was a line.
- **Not changed**: the three tiers, the drawing of the edges, the outage simulation, the minimum
  scale the user can reach with the wheel (0.1).
