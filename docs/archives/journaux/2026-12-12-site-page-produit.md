# 2026-12-12 — Site: product page, usage documentation only

<sub>[← Archives](../readme.md)</sub>

Maintainer's request: a polished site, transparent without exposing everything; the decisions and
the rest of the internal workings have no place on it.

- **Perimeter of the site**: it publishes the usage documentation (reference, ITIL practices,
  installation, security, architecture) and the support page. The decisions (ADRs) and the
  action plan join the archives and the protocol among the unpublished pages
  (`exclude_docs`). They stay in the repository: nothing is removed or moved.
- **Links**: on the site, a link to an unpublished page becomes text ("ADR-0031"
  without a link) instead of leading to the repository; a link to a file outside `docs/` (README,
  licence) still leads to the repository. The "edit this page" button is removed.
- **Home page**: the site's home page is a product page, without the index of
  `docs/readme.md` (which remains the repository's): a dark first screen with the console, the
  three aids (assisted triage, assisted CMDB, MCP server) each with its screenshot, service
  mapping and resilience, the practices, "on your premises and free", the trial in two
  commands, the next steps (install, security, contribute, support).
- **Internal notes** (maintainer's request after reviewing the preview): the reference
  also serves as tracking for contributors (workstream codes, steps, decision dates,
  PR numbers, references to decisions, "Lot" column). The site no longer shows them; the
  repository files keep them, and no rule statement is modified. The hook
  removes them at build time, by safe patterns (a parenthesis made only of these notes,
  a note inside a parenthesis, a "Décision : …" sentence); the prose passages
  reserved for the repository (progress, how-to for implementing, details of continuous
  integration) are enclosed in `<!-- site:hors -->` in the sources. The abandoned practice
  (assessments on imported frameworks) is no longer published. Three outdated mentions
  ("coming soon" for service mapping) are corrected in the sources. Measurement on the built
  pages: no more workstream codes, PR numbers, references to a decision or dated
  decisions; what remains is the word "maintainer" in six public sentences and the "lot"
  header of the practices table.
- **Documentation**: `docs/readme.md` and the README point to the site as the entry point
  for discovering the product; the "coming soon" mention of service mapping (done) is removed
  from the index.
- **Verified on the test node**: build without errors, 35 pages, internal links and
  anchors checked, none dead; no address of a decision, the plan or an archive in the
  pages or in the site map; home page reread in light, in dark and at phone width.
- **Limit stated to the maintainer**: these pages remain readable in the public repository;
  removing them from it would be another decision (ADR-0002).
