# 2026-12-05 — Pending decisions: F12 abandoned for a configurable NIS 2, inventory agent on the organisation's network

<sub>[← Archives](../readme.md)</sub>

- **What**: the two workstreams specified on 2026-11-24 and waiting for a decision are settled
  by the maintainer.
  - **F12 abandoned**: ADR-0025 rejected, REF-01 to REF-15 withdrawn (the document stays for
    the history). Instead, the **configurable NIS 2 framework**
    ([ADR-0028](../../decisions/adr-0028-configurable-nis2-framework.md), accepted): the
    embedded structure stays the default; the Admin imports a complete structure as CSV or
    XLSX, which replaces it as the current version (NIS-26); each requirement can carry a
    level, set in the application or by the import (NIS-27); maturity is then computed
    by levels, 3 required at each tier (NIS-28); NIS-22 completed (the alignment at
    startup no longer touches an imported structure). ADR-0012: points 3 and 4 completed.
  - **F13 phase 4**: [ADR-0026](../../decisions/adr-0026-nomadic-inventory-agent.md)
    accepted, on the organisation's network only (on site or through its VPN): no
    exposure outside the network, no code signing; .NET, no user data,
    24 hours by default, no automatic update, provenance and SHA-256, Windows x64
    and Linux x64 confirmed. CFG-63 and the agent's route say so; “roaming agent” becomes
    “inventory agent” in the reference, the README and the Support page.
- **Why**: compliance stays centred on NIS 2, which the organisation must be able to follow
  or adapt without waiting for a version of S-Aloha, with a maturity that proves each tier
  instead of an average. The agent justifies neither exposing the API on the Internet nor
  signing in the project's name.
- **Next**: NIS-26 to NIS-28 and CFG-58 to CFG-64, NIS-25 are ready to implement (batch 3).
  [#478](https://github.com/chrraj7/S-Aloha/issues/478) no longer depends on F12: the page keeps
  the title “NIS 2 framework”.
- **Documentation**: `docs/decisions/` (ADR-0012, ADR-0025, ADR-0026, ADR-0028, index),
  `docs/reference/practices/nis2-compliance.md`, `imported-framework-assessments.md`,
  `service-configuration-management.md`, `practices/readme.md` (summary: 445 ✅, 11 🔜),
  `docs/reference/business-rules.md`, `docs/reference/frontend.md`, `docs/action-plan.md`,
  `README.md`, `docs/sponsoring.md`
- **Commit**: decisions F12 and F13 phase 4
