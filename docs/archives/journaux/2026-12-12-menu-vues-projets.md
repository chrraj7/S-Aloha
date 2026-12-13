# 2026-12-12 — Projects: predefined views in the menu

<sub>[← Archives](../readme.md)</sub>

- **What**: the Projects module in `modules/registry.js` receives three sub-entries between the
  register and the portfolio: "My projects" (`/projects?mine=1`, the projects I lead),
  "Scoping" (`?status=Scoping`) and "In progress" (`?status=In progress`). They open the common
  register, already filterable through the address; the active sub-entry follows the address,
  another status stays on the register.
- **Why**: design audit of 2026-12-11, batch 9 (A57, maintainer's request), option A, chosen
  along with option B (the portfolio, #577). The Projects area had only two entries; the
  predefined views are those the incidents already offer.
- **Difference from the audit**: "To approve" referred there to the projects in scoping; the
  entry carries the name of the status, "Scoping", so that the page title and the filter say the
  same thing.
- **Not kept here**: "Out of tolerance", computed and not filterable; option C (an endpoint of
  its own for the portfolio, volume by status and by method) remains to be decided.
- **Not changed**: the API, the register, the portfolio.
