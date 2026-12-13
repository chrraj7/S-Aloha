# 2026-11-09 — KB-03, KB-16: the only author does not republish their rework alone

<sub>[← Archives](../readme.md)</sub>

- **What**: `KnowledgeController` overrides `StatusAfterManagerEditAsync`. Reworking the
  title, summary, content or type of a published article by a non-Admin manager
  who would be its only author (KB-16, according to the audit log) brings it back to Draft,
  without a new version. The other managers keep the KB-03 exception (the rework
  counts as publication).
- **Why**: KB-16 was checked only on entering Published; the only author
  rewrote the published article and republished it without review (#215). Tacit decision of
  2026-11-09 (option A), as for changes (#210, #214).
- **Files**: `backend/Modules/KnowledgeManagement/Controllers/KnowledgeController.cs`,
  `tests/SAloha.Api.Tests/KnowledgeLot3Tests.cs`
- **Documentation**: knowledge specification (KB-03, KB-16, transitions, scenarios)
- **Commit**: fix for #215
