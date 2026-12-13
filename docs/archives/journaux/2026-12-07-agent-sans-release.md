# 2026-12-07 — No new version: the inventory agent on `main`

<sub>[← Archives](../readme.md)</sub>

- **What**: the “Inventory agent” page says where to find the agent as long as no release
  carries it: the agent and its API (CFG-58 to CFG-64) arrived after v1.1.0; the API is in the
  `edge` images, the agent is built from the sources; an installation on v1.1.0 does not have the
  `/api/agent/…` routes. The version examples move from “1.2.0” to `X.Y.Z` (agent page,
  `scripts/publier-agent.sh`, agent project). The action plan notes the decision.
- **Why**: the maintainer's decision of 2026-12-07: no new version, S-Aloha stays at
  v1.1.0 with the new features on `main`.
- **Files**: `scripts/publier-agent.sh`, `agent/SAloha.Agent/SAloha.Agent.csproj` (comments)
- **Documentation**: `docs/reference/inventory-agent.md` (§ 6), `docs/action-plan.md` (Versions)
- **Commit**: agent without a release
