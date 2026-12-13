# 2026-12-13 — English edition: practice pages in English

- **What**: batch 6g of the English edition. The thirteen pages of `docs/reference/practices/` are translated (index,
  problem, incident, service request, change, configuration, service level, knowledge, continual improvement,
  NIS 2, imported frameworks, regulatory notifications, project management, about 272 KB): purpose and scope,
  roles and rights, data, life cycles (Mermaid diagrams on the English statuses), business rules, deadlines,
  links, console, API and acceptance scenarios. The values are those of the English data (batch 3: “Under
  analysis”, “Emergency” changes, “Scheduled” CIs, “Active” SLAs…), the messages those of the API, the labels those
  of the interface (“Follow-ups”, “Decisions”, “Overdue reviews”). The “Lot” column becomes “Batch”. The links to
  the headings of these pages follow across the documentation.
- **Aligned on the way**: the SLA status “In effect” of batches 6c to 6f becomes “Active”, the API's value; the
  collectors' paragraph of the configuration page gives the agent's executable as done (CFG-63 ✅ since
  2026-12-07).
- **Noted**: the ReCyF objective titles and themes stay in French (data of the French framework, batch 5 awaits a
  decision), with an English gloss where a page cites them; the NIS 2 structure import still reads French column
  names. French words left in the code (“Rapport final”, “CAB : ”, “Reprise : ”, the “Lecture” tab…) are fixed
  separately (#677); the pages already use the English texts.
- **Checks**: `scripts/check-docs.py` without errors.
- **Commit**: English edition, batch 6g.
