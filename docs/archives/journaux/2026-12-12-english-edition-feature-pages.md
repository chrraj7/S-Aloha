# 2026-12-12 — English edition: feature pages in English

- **What**: batch 6c of the English edition. Seven reference pages are translated: assisted ticket triage, assisted
  CMDB, assisted drafting, MCP server, mapping and resilience, search, reporting; the links to their headings
  follow across the documentation. The examples follow the English demo data (`SRV-PAY-01`, “Email”, Headquarters
  and Factory perimeters) and the interface's labels; the rule tables' last column becomes “Batch”, which the site
  hook removes like “Lot”.
- **Why**: maintainer's decision of 2026-12-12 (a separate English edition, 100% in English); these pages are the
  site's “Discover” section, after the home and product pages (batch 6b).
- **Noted**: the calibrations recorded in TRI-12, CMA-11 and RED-12 were measured on the French sets; the pages say
  so and call for a new measure on the English sets (on request, lab node). Search still uses PostgreSQL's
  “french” text configuration (RAG-05): the English edition should switch to “english”, a code change with a
  migration, left for a separate pull request.
- **Checks**: `scripts/check-docs.py` without errors.
- **Commit**: English edition, batch 6c.
