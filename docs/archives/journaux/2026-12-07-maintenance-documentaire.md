# 2026-12-07 — Evening documentation maintenance: action plan checked again after F16 and F17

<sub>[← Archives](../readme.md)</sub>

- **What**: pass of the documentation routine after the day's merges (#523 to #526); each pending
  point of the action plan checked again on GitHub and in the repository.
  - **Settled from the action plan**: the **security advisory** of v1.0.0,
    [GHSA-56wm-r36c-2wc6](https://github.com/chrraj7/S-Aloha/security/advisories/GHSA-56wm-r36c-2wc6) (CFG-46), published on
    2026-12-07; the repository's **social preview**, which is indeed the social image of 2026-12-01 (same
    SHA-256 hash as `docs/screenshots/partage-1280x640.png`).
  - **Screenshots**: none redone since 2026-12-01; the list to redo is completed with the NIS 2
    summary (18, maturity rule, #507) and network discovery (25, inventory agents, #509), and
    with a new screenshot of Administration › Organisation; sign-in (01) and the probable outage (27)
    are unchanged, so the social image is not to be redone.
  - **Next steps prepared**: WinRM (CFG-57) entrusted to a contributor with a Windows Server, through
    the *help wanted* issue [#531](https://github.com/chrraj7/S-Aloha/issues/531); mobile app tested against v1.1.0, the latest published, then compatible
    version named in its README.
  - **Rest of the plan** rewritten: the inventory agent and the organisation are done; assisted
    drafting remains (F17, code after the launch), the good first issues (#478, #502 to #504, #527 to #530),
    Q5 (#519), the operator's action and the community, launch included (12 to 26 January 2027).
  - **Public board of the project** ([S-Aloha — feuille de route](https://github.com/users/chrraj7/projects/3)) aligned
    with the plan: F12 marked abandoned, F13 phase 4 done, cards F16 (done) and F17 (to do), screenshots and
    WinRM added (the WinRM card replaced by issue #531), good first issues #527 to #530 added. Roadmap of the mobile app:
    organisation and compatibility trial added (S-Aloha Mobile, PR #9).
  - **Reference**: `architecture.md` (folder `Core/Organisation`, routes of the organisation, missing
    since #523); `operations.md` (image `ollama/ollama:0.40.20`, raised by #514); README (organisation
    in the features, roadmap with assisted drafting, English part); summary
    of the rules dated 2026-12-07.
- **Checked**: 472 ✅ rules and 14 🔜 recounted on the rule tables, in line with the summary;
  security advisory and social preview read on GitHub; latest merges of the Vigie and of the agents'
  knowledge base up to date.
- **Documentation**: `docs/action-plan.md`, `docs/reference/architecture.md`,
  `docs/reference/operations.md`, `docs/reference/practices/readme.md`, `README.md`
- **Commit**: documentation maintenance of 2026-12-07 (evening)
