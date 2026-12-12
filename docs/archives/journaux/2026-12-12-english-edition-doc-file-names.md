# 2026-12-12 — English edition: documentation file names in English

- **What**: batch 6a of the English edition. 63 documentation files are renamed in English: the reference pages
  (`operations.md`, `security.md`, `assisted-ticket-triage.md`…), the practices folder `reference/processus/`
  becoming `reference/practices/` with the names of the interface modules (`incident-management.md`,
  `change-enablement.md`…), the 31 ADRs (English slugs; ADR-0007's slug no longer carries an ITIL edition number),
  `action-plan.md`, `documentation-protocol.md`, `sponsoring.md`. Every link and cited path of the repository
  follows (documentation and archives, README, CONTRIBUTING, SECURITY, CHANGELOG, API and container comments, the
  two startup messages that send to the security page, now checked by a test on each side, the site's home page); the three absolute links that pointed to `main` now point to `pub/en`, where
  these names exist. `mkdocs.yml` is in English: navigation labels, `language: en`, search in English, theme
  labels, comments.
- **Why**: maintainer's decision of 2026-12-12 (a separate English edition, 100% in English). Renaming first, in
  one mechanical step, settles the link structure before the pages are translated one batch at a time.
- **Not in this batch**: the content of the pages (next batches); the screenshots keep their names until English
  captures are taken; the interface's comments, the verification scripts' comments and `.github/FUNDING.yml`
  still cite the old paths (batch 7, which translates the comments; the last two need the `outillage` label).
- **Checks**: `scripts/check-docs.py` without errors; the two new message tests fail on the base and pass here.
- **Commit**: English edition, batch 6a.
