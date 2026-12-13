# 2026-12-11 — Interface on a narrow screen: the page no longer scrolls sideways

<sub>[← Archives](../readme.md)</sub>

- **What**: second pass of the product review, on a `main` demonstration stack: 51 pages,
  records and creation forms opened 390 px (phone) and 820 px (tablet) wide.
  No JavaScript error, the nine creation forms open. Four defects at 390 px,
  fixed in the stylesheet:
  - the **console** scrolled sideways by 212 px: the `.sr-only` of the "Details" header of the
    Follow-ups table, positioned, attached itself to `.main` (a frame since finding C9) at the end
    of the table; a frame that scrolls horizontally is now `position: relative`;
  - a record's **"More" menu**, opened from its button with a width of 220 px, went off the
    screen on the right (32 to 106 px depending on the record): it opens across the width of the
    action bar;
  - the **CSV import header** for CIs, a non-breaking inline code, pushed the page by 70 px: it
    now wraps;
  - the console's **"To follow up"** grid forced 380 px on its column: `min(380px, 100%)`.
- **False positives set aside**: tables and tab bars wider than the screen scroll within their
  frame, as intended.
- **Verified**: interface rebuilt and replayed on the same stack, 102 measurements, no page
  scrolling sideways any more; menu and import reread on screenshots; three stylesheet tests
  added; interface suite green.
- **Documentation**: `docs/reference/frontend.md` (§ Responsive)
- **Commit**: Interface on a narrow screen
