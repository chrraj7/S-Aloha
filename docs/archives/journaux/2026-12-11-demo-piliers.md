# 2026-12-11 — Demonstration: the two pillars loaded

<sub>[← Archives](../readme.md)</sub>

- **What**: the demonstration loader (`demo/donnees/charger.py`) also loads, through the API,
  what the README highlights:
  - **resilience** (CAR): RTO and RPO targets for Email, the Finance ERP and Remote access; two
    CIs of type Data (Mailboxes, General accounting) and their relationships (Owns, Depends on);
    nine rebuild records (duration, recovery site, automation, confidence, procedure for three);
    four restore tests, one failed and one older than 12 months;
  - **NIS 2**: an "Essential entity" self-assessment in progress, three-fifths filled in
    (91 requirements out of 152);
  - a **security incident** (INC-40: compromised email account, phishing) and its
    **regulatory notification** to ANSSI, "To declare", whose early warning is due within 24 h;
  - two **projects**: Scrum (a sprint and its user stories), Kanban.
- **Why**: end-to-end product review the same day; on a fresh stack, the demonstration had no
  NIS 2 assessment, no project, no notification, and the Resilience page showed only gaps there,
  whereas the README presents mapping and resilience as the NIS 2 pillar. The screenshots came
  from a data script outside the repository.
- **Verified**: fresh demonstration stack (`edge` images) with the modified loader, loading
  without error; acceptance run (`scripts/recette.py --fonctionnalites --mcp`) with no
  discrepancy; Resilience, assessment, notification and projects pages reread in the interface.
- **Documentation**: `docs/reference/operations.md` (demonstration mode), `README.md`
- **Commit**: Demonstration, the two pillars loaded
