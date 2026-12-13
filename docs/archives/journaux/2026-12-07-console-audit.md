# 2026-12-07 — Console: four defects fixed, the current design kept

<sub>[← Archives](../readme.md)</sub>

- **What**: a review of the console, made on 2026-12-07 to study a move to tabs,
  found defects that have nothing to do with the design. The maintainer kept the current design and had
  these fixed:
  - **C3**: a tile did not write its anchor into the address (`preventDefault` then scrolling);
    returning from a record brought back to the top of the console. The tile now writes
    `/#decisions` (without a new history entry) and the console reopens on the group of
    the address once its lists have arrived.
  - **C9**: `.sr-only` is absolutely positioned without a positioned ancestor; the caption of the
    Follow-ups table, below the fold, lengthened the whole document (2,345 px for 768 at 1366 × 768, measured on
    a replica) and the sidebar scrolled with the page. `.main` becomes the frame of the
    positioned elements; the other absolutely positioned elements already had a positioned parent.
  - **C10**: the counter of the lists (`.c-count`) fell to 4.1:1 in light theme; background tint
    brought back from 16 % to 8 % in light (4.6:1 at least), unchanged in dark.
  - **C12**: the Decisions tile added up views of the staging area (one or two) and proposals;
    it now counts the assets to handle (to reconcile or in conflict), like the counter of the
    menu (NAV-04), and the header of the staging area list too.
- **Why**: the Back button must bring back to where one was; the number of a tile says
  only one thing; WCAG 1.4.3.
- **Outside this batch**: the console's two clocks (header date in the
  browser's time zone, delays in UTC) belong to the organisation's time zone
  ([ORG-12](../../reference/organisation.md), step 1a of F16).
- **Tests**: `frontend/src/core/pages/Console.constats.test.jsx` (four tests, failing on the
  code from before); interface suite green (412 tests).
- **Documentation**: `docs/reference/frontend.md` (§ Console), `docs/reference/business-rules.md`
  (§ 2), note `changelog.d/console-audit.md`
- **Commit**: fixes to the console (anchor, staging area counter, frame of `.main`, contrast)
