# 2026-12-12 — English edition: demo data and calibration sets in English

- **What**: batch 4b of the English edition. The demo loader (`demo/donnees/charger.py`) creates English records:
  services “Email”, “Remote access (VPN)”, “Finance ERP”, “Printing”, “IP telephony”, their SLAs, CIs, incidents,
  problems (the Ishikawa families use the interface's 6M names), changes, requests, knowledge articles,
  improvements, resilience data, the NIS 2 assessment and declaration, projects; three French CI names become
  `FW-HQ-01`, `DB-ERP-01` and `PRN-TOAMASINA-01`. The demo directory's user is “Ursula User”. The three
  calibration sets are translated, keys included (`expected`, `traps`, `target`; `title`, `facts`, `timeline`…):
  the triage set keeps its themes and its outage, the CMDB set gets English naming conventions (`SRV-PAY-01`,
  `DB-PAY`, `SW-HQS-01`) chosen so that every expected duplicate and every trap is still a preselected pair and
  every expected relation is still cited, the drafting set gets English article facts found in the sources. The
  triage calibration script reads the English keys and writes its report in English.
- **Why**: maintainer's decision of 2026-12-12 (a separate English edition, 100% in English); measuring an English
  prompt on French data would measure nothing useful, and the demo shows the product.
- **Files**: `demo/donnees/` (loader, calibration script, three sets), `demo/annuaire/entrypoint.sh` (user name,
  messages), `tests/SAloha.Features.Tests/` (calibration tests: keys and names),
  `docs/reference/practices/service-configuration-management.md` (CI name in CFG-05).
- **Not in this batch**: comments and docstrings of the scripts (batch 7); a measure on a real model, on request only.
- **Tests**: features 99/99 (both offline calibration checks included).
- **Commit**: English edition, batch 4b.
