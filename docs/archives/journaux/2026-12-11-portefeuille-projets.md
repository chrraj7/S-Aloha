# 2026-12-11 — Projects: "Portfolio" page

<sub>[← Archives](../readme.md)</sub>

- **What**: a `/projects/portfolio` page, second sub-entry of the Projects area after the
  register (PRJ-35). Four figures (projects in progress or on hold, average progress, projects
  out of tolerance with the schedule and cost detail, open risks including critical ones), the
  progress table sorted by urgency (out of tolerance, to watch, the rest), projects by method and
  the risk matrix. The table and the matrix are those of the reporting's "Changes & projects"
  tab, extracted into shared components; in the portfolio, the tolerances follow the project
  name to stay readable on a narrow screen.
- **Why**: maintainer's request. The Projects area contained only the list of projects, and the
  state of the portfolio could only be read in a reporting tab, mixed with changes.
- **Choice**: the page reads the existing reporting API (`changes-projects`), with no new
  calculation: the same figures in both places. The query also computes the period's changes,
  useless here; a dedicated endpoint will come with the volume by status, still to be done.
- **Verified**: on the laboratory at 1,440, 1,024 and 390 px (no page overflow); tests of the
  page and the menu.
