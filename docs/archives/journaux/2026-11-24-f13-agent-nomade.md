# 2026-11-24 — F13 phase 4 specified: roaming inventory agent and NIS 2 evidence of discovery (CFG-58 to CFG-64, NIS-25, ADR-0026)

<sub>[← Archives](../readme.md)</sub>

- **What**: specification of the rest of phase 4 of F13, 8 rules in batch 3. Roaming agent
  (configuration): enrolment token per perimeter (CFG-58), exchanged once for a
  specific agent identity (CFG-59), HTTPS report to the staging area, source “Agent”, reconciled
  like the others (CFG-60), frequency of 24 hours adjustable per perimeter (CFG-61), tracking,
  silent agents or agents behind in version, revocation (CFG-62), the executable itself —
  self-contained .NET, unprivileged service, HTTPS only, no user data
  (CFG-63) —, distribution with checksums and provenance attestation (CFG-64). NIS 2
  compliance: state of discovery attached as frozen evidence to the requirements of inventory,
  mapping and maintenance in operational condition (NIS-25). ADR-0026, **proposed**.
- **Correction**: CFG-47 and the link “Discovery → NIS 2 compliance” cited
  objectives 4, 5 and 6 of the ReCyF; according to the embedded structure (`objectifs.csv`), objective 4 is
  about human resources and objective 6 about physical access: the evidence of discovery
  targets objectives 1 and 5 (themes “Recensement des SI”, “Cartographie des systèmes
  d'information”, “Maintien en condition opérationnelle et de sécurité”).
- **Why**: phase 4 was waiting for its decisions (form of the agent, language, signature,
  enrolment, frequency); handling of the action plan's workstreams requested by the
  maintainer on 2026-11-24.
- **Proof**: requirement codes and themes of the scenarios read from `exigences.csv`;
  `scripts/check-docs.py` without problems.
- **Files**: —
- **Documentation**: `docs/reference/practices/service-configuration-management.md`,
  `docs/reference/practices/nis2-compliance.md`, `docs/reference/practices/readme.md`
  (23 🔜 in batch 3), `docs/decisions/adr-0026-nomadic-inventory-agent.md` (new),
  `docs/decisions/readme.md`, `docs/action-plan.md`
- **Settled from the action plan**: the specification of F13 phase 4; the confirmation of the
  points of ADR-0026 remains, then the implementation.
- **Commit**: F13 phase 4
