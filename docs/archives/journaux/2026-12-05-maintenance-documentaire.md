# 2026-12-05 — Documentation maintenance after F15

<sub>[← Archives](../readme.md)</sub>

- **What**: pass of the documentation routine over the merges from 2026-11-27 to 2026-12-01
  (#436 to #483: navigation in spaces, workstream F15, dependency updates). The reference
  is realigned with the code where the PRs had not done so:
  - versions cited: EF Core and JwtBearer 10.0.15, Npgsql EF 10.0.4, Testcontainers 4.17 and
    image `pgvector/pgvector:0.8.7-pg18` of the API tests (architecture); Ollama 0.40.18 and
    Garage v2.6.0, raised by Dependabot (operations); the MCP server counted among the
    optional services of the compose file;
  - discovery diagram (Configuration § 4.2): SNMP v3, SSH, WinRM, Proxmox VE and vCenter,
    done on 2026-10-19 (CFG-51 to CFG-57), are no longer “to come” there; only the roaming agent is;
  - frontend tree of the architecture (§ 7), left in the state from before the modules:
    rail of spaces, palette, common record, one configuration per practice;
  - summary of the rules: the administration console (ADM, 20 rules) and the navigation in
    spaces (NAV, 9 rules) were not counted there; they now are, all done: 442 ✅,
    23 🔜;
  - README: the navigation in spaces, the “Go to” palette and “+ New”, in French and
    in English;
  - changelog: the 17 notes pending in `changelog.d/` poured into “Unreleased”,
    sorted by section.
- **Why**: the Monday pass of 2026-11-30 did not take place, and Dependabot's
  updates do not touch the documentation. The notes with several sections (`### Modifié`
  then `### Corrigé` in the same file) are not poured correctly by
  `scripts/changelog.py --assembler`, which reads only the first section and copies the
  following ones into the body: the assembly is done separately, and the script's defect reported.
- **Checked on 2026-12-05**: the notes of the v1.0.0 release no longer cite an edition of ITIL;
  the repository's social preview is still the social image of 2026-11-27, that of 2026-12-01
  ([#470](https://github.com/chrraj7/S-Aloha/pull/470)) remains to be uploaded by the maintainer.
- **Settled from the action plan**: Q2 (CI), done on 2026-10-06 and extended since; the mention of
  issues #120 to #126, all done.
- **Documentation**: `README.md`, `CHANGELOG.md`, `docs/action-plan.md`,
  `docs/reference/architecture.md`, `docs/reference/operations.md`,
  `docs/reference/practices/readme.md`, `docs/reference/practices/service-configuration-management.md`
- **Commit**: documentation maintenance of 2026-12-05
