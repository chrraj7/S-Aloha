# 2026-12-11 — Reporting: tabs without scrolling, tighter header

<sub>[← Archives](../readme.md)</sub>

- **What**: on the reporting page,
  1. the tab bar no longer scrolls: "Summary", "Compliance", "Configuration" and "Assisted" on
     screen (full name kept for the panel, printing and screen readers), wrapping below the width
     of the eight tabs;
  2. period, service, perimeter and exports join the title line (the filters card disappears);
     on a phone, the filters are in two columns;
  3. a horizontal bar at zero is no longer drawn, its number is set back (distributions, problem
     funnel);
  4. below 1,024 px, the grid cards no longer overflow the screen (`minmax(0, 1fr)`).
  In `Tabs.jsx`, for all the other bars: the edge where tabs remain fades out and the chosen tab
  is brought back into the bar.
- **Why**: at 1,440 px, the eighth tab was off the screen (1,272 px of tabs for 1,080 px of
  space), three at 1,024 px, six on a phone, with no other hint than a scroll bar; the maintainer
  named this bar as the page's first defect. The filters took up an entire card above the tabs; a
  4 px bar read as a value; at 390 px, the chart cards overflowed by 10 px.
- **Verified**: measurement of overflows on the eight tabs at 1,440, 1,024 and 390 px on the
  laboratory (no tab off screen, no overflowing card); interface tests.
- **Remaining**: wide tables still scroll within their card on a phone.
