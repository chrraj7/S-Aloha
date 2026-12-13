# 2026-12-12 — Service mapping: filters collapsed on a phone

<sub>[← Archives](../readme.md)</sub>

- **What**: at 640 px and below, the service mapping filter bar (perimeter, environment, tier,
  type, criticality, service) is closed by default, under a "Filters" button that gives the
  number of filters set ("Filters (2)") and becomes "Hide the filters" once open
  (`aria-expanded`, `aria-controls`). Above 640 px, the button is not displayed and the bar
  stays open, as before.
- **Why**: design audit of 2026-12-11, batch 10 (A41), last point of the batch after #625: at
  390 px, the six lists, one per line, pushed the map and the table below the fold.
- **Difference from the audit**: the mock-up wrote "Filters (5)", the number of lists; the button
  gives the number of filters set, the only useful information once the bar is collapsed.
- **Not changed**: the filters themselves, their order, their inclusion in the address; the map
  of a CI (`?ci=`), which only has the depth.
