# 2026-11-27 — Mobile app referenced; entry documentation up to date

<sub>[← Archives](../readme.md)</sub>

- **What**: the mobile app [S-Aloha Mobile](https://github.com/chrraj7/S-Aloha-mobile)
  (iOS and Android, Expo, separate repository in English) was cited nowhere. It now is in the
  README (“Mobile app” section, navigation, roadmap, “Under the hood”,
  contribution, documentation, English part), the product (§ Access: browser and mobile),
  the architecture (overview, § 4), security (token in SecureStore, lost phone,
  HTTPS), operations (`EXPO_PUBLIC_API_URL`, address of the interface in production), the
  contribution guide, the Support page (workstream to sponsor), the home of the
  documentation and of the wiki, and the action plan (roadmap, pending action).
  Along the way: the README's roadmap and the Support page without search in attachments
  (RAG-12, done on 2026-11-24) or the hardening (S1 to S3 done on the code side); architecture
  overview aligned with the compose file (ASP.NET Core 10 and not 8, pgvector,
  containers `garage`, `features` and `mcp` with their profiles); home of the wiki aligned with the
  featuring of the assisted features (more than 400 rules, and not 250).
- **Why**: the maintainer's request, in session: update the documentation base after
  v1.0.0 and link the mobile version.
- **Proof**: what the documentation says about the mobile app is read in its repository (README,
  `docs/ARCHITECTURE.md`, `docs/ROADMAP.md`, `src/api.ts`) and in the API: `returnToken` exists
  (`Core/Auth/AuthDtos.cs`), the token is accepted as `Authorization: Bearer`, port 8080 of
  the API is published by the compose file; compatibility of the mobile app with v1.0.0 not tested (action
  in the plan). Wiki built as a dry run; `scripts/check-docs.py` without problems.
- **Files**: `scripts/sync-wiki.py`
- **Documentation**: `README.md`, `CONTRIBUTING.md`, `docs/readme.md`, `docs/sponsoring.md`,
  `docs/action-plan.md`, `docs/reference/` (product, architecture, security, operations)
- **Commit**: mobile app referenced
