# 2026-12-12 — English edition: installation and administration pages in English

- **What**: batch 6d of the English edition. The site's “Install and administer” section is translated: operations
  (secrets, compose services, demo mode, versions and images, configuration keys, Active Directory and LDAPS,
  NIS 2 framework import, search, health, logs, HTTPS, discovery, optional features, attachments and emails,
  schema changes), security, optional features (OPT rules, contract with the `features` container, language
  model connector), inventory agent, administration, organisation, perimeters. The links to their headings follow.
  The pages name the values the code now uses (logo themes `light` and `dark`, audit type `setting`, origin
  “Manual”, activation states “Off” and “On”, test task `test`) and the interface's labels (“Mail and storage”,
  “time in Paris”, “IT service management”).
- **Noted**: the operations page says that the English edition has no published images yet (built from `pub/en`);
  the NIS 2 import still expects the French column headers of the ANSSI document (batch 5).
- **Found along the way**: the inventory agent still wrote in French; translated in a separate pull request.
- **Checks**: `scripts/check-docs.py` without errors.
- **Commit**: English edition, batch 6d.
