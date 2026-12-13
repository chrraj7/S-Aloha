# 2026-12-12 — English edition: public documentation pages in English

- **What**: batch 6b of the English edition. The pages a visitor reads first are translated: the documentation
  home page (`docs/readme.md`), the product page, the sponsoring page and the glossary (with its Malagasy
  vocabulary); the links to their headings follow. The site's build hook (`scripts/mkdocs-accueil.py`) now
  recognises the tracking notes in both languages: “step 2”, “maintainer's decision of 2026-12-09”, “work stream
  F17”, “batch 3”, “findings 3 and 4”, “Decision:”, ADR statuses, and the “Batch” column next to the “Lot” one;
  checked on French and English samples.
- **Why**: maintainer's decision of 2026-12-12 (a separate English edition, 100% in English); these pages are the
  entry points of the repository and of the site.
- **Next**: the other reference pages, the practices, the ADRs and the action plan, batch by batch; links to
  their headings keep the French anchors until each page is translated.
- **Checks**: `scripts/check-docs.py` without errors.
- **Commit**: English edition, batch 6b.
