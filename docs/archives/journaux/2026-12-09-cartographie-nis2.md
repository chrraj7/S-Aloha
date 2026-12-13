# 2026-12-09 — Service mapping and resilience (F19, step 4): NIS 2 evidence, indicators, MCP tool

<sub>[← Archives](../readme.md)</sub>

- **What**: step 4 of workstream [F19](../../action-plan.md#cmdb-mapping-and-resilience-f19) ([reference](../../reference/mapping-and-resilience.md)); with it, **the 21 CAR rules are done**.
  - **Computed evidence of resilience** (CAR-19, `ResilienceEvidence.cs`), on the model of NIS-25:
    - themes “Cartographie des systèmes d'information”, “Continuité et reprise d'activité” and “Exercices, tests et entraînements”;
    - computation in the assessment's perimeter only;
    - type `resilience`, one per answer, next to that of discovery;
    - cited by its dated title in the export.
  - **Resilience indicators** (CAR-20): section of the Configuration and inventory tab of reporting, for managers and their perimeters, and its CSV export.
  - **MCP tool `service_map`** (CAR-21):
    - map of a service, with its gaps and its rebuild order;
    - map of a CI;
    - the computed keys of the map (`kind`, `key`, `source`, `target`) are put among the structural fields of the `Shaper`; a gap message stays classed as entered (MCP-07);
    - “My work” carries the restoration tests to redo.
- **Why**: make service mapping evidence of resilience for NIS 2, a decision at the opening of the workstream.
- **Verification**:
  - API tests: `ResilienceEvidenceTests`, 2 new;
  - feature tests: 92 green, including the MCP server;
  - interface tests: 464 green;
  - `scripts/check-docs.py` without errors.
- **Documentation**:
  - `mapping-and-resilience.md` (CAR-19 to CAR-21 ✅);
  - `practices/nis2-compliance.md` (evidence, route, link);
  - `reporting.md` (§ 8);
  - `mcp-server.md` (MCP-05, tools);
  - `practices/readme.md` (506 ✅, 1 🔜);
  - `docs/action-plan.md` (F19 done; the screenshots and the featuring remain);
  - note `changelog.d/car-nis2.md`.
- **Next**: step 5, the screenshots, at the maintainer's request, and the featuring, decided; later, the follow-up of exercises and the steering of the rebuild capacity.
- **Commit**: service mapping and resilience, step 4 (CAR-19 to CAR-21)
