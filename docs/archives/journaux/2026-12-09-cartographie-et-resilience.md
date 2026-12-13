# 2026-12-09 — Specifies CMDB mapping and resilience (F19): CAR-01 to CAR-21, ADR-0031 proposed

<sub>[← Archives](../readme.md)</sub>

- **What**: specification of workstream **F19**, CMDB mapping and resilience
  ([reference document](../../reference/mapping-and-resilience.md), 21 CAR rules in batch 3,
  [ADR-0031](../../decisions/adr-0031-mapping-and-resilience.md) proposed, workstream
  [F19](../../action-plan.md#cmdb-mapping-and-resilience-f19)). The CMDB is drawn in
  four layers (catalogue services, applications and data, technical infrastructure,
  hardware), at the scale of a service, a CI or the filtered CMDB, through React Flow. Data
  become a CI type, with the relations *Owns*, *Reads* and *Writes*. Services gain
  a target RTO and RPO. Each CI can carry a rebuild sheet, from which are computed
  the rebuild order in waves and the duration estimated by the critical path. Computed
  evidence serves the NIS 2 requirements on mapping, continuity and exercises.
- **Why**: proposal of the maintainer of the same day, dropped on `main` (#544): represent
  the CMDB other than as an inventory, for the organisation's resilience (NIS 2), and prepare
  rebuilding right away. The review of the proposal showed that half of it already existed
  (relations, transitive impact, services affected, RTO and RPO of applications); what remained was
  the entry by the service, the drawing, the data, continuity and rebuilding.
- **The maintainer's decisions**: recommendations of the review retained (service catalogue
  as the business layer, Data type from the model, three parts specified at once, business impact
  analysis outside the workstream, code straight away), except the drawing: **React Flow**, and not a native
  SVG. The TypeScript, Tailwind and Shadcn/UI stack of the proposal is not retained (ADR-0004,
  ADR-0005). The proposal is removed from the repository once the workstream is opened.
- **Documentation**: `docs/reference/mapping-and-resilience.md`,
  `docs/decisions/adr-0031-mapping-and-resilience.md` and the index of decisions,
  `practices/service-configuration-management.md` (header, § 3.1, § 3.2, CFG-02, CFG-05, CFG-18,
  links), `practices/service-level-management.md` (fields of the service, SLM-01, links),
  `practices/nis2-compliance.md` (links), `practices/readme.md` (summary: 485 ✅, 22 🔜),
  `architecture.md`, `frontend.md`, `mcp-server.md`, `glossary.md`, `docs/readme.md`,
  `docs/action-plan.md` (§ F19; #478 done); `docs/F19_Service_Mapping_Resilience_SAloha_v2.md`
  deleted.
- **Next**: step 1, the model and the API.
- **Commit**: specification of CMDB mapping and resilience (CAR-01 to CAR-21, ADR-0031)
