# 2026-11-11 — RAG-13: perimeters filtered in the search query (#281)

<sub>[← Archives](../readme.md)</sub>

- **What**: search and similar cases filter the user's perimeters in
  the lexical (EF) and vector (SQL pgvector) queries, by a subquery on
  the live record (article published or of their perimeters, problem or incident of their
  perimeters). `SearchController.VisibleAsync` and the “three times as many candidates”
  disappear; the Admin has no filter.
- **Why**: filtered after ranking, a user with narrow perimeters received a
  short list, even an empty one, whereas visible results existed further down; the
  maintainer's agreement of 2026-11-09 (#281), possible since ADR-0022. Prerequisite for an MCP server.
- **Checked**: `RAG_13_le_filtre_des_perimetres_precede_le_classement` (four incidents of the
  head office at the top, one of the factory after; the factory's user, limit 1, finds it; an
  incident moved is found from the new perimeter at once) fails on `main` and passes;
  `SearchTests` and `PER_09` green. Execution plan (disposable trial, 3,000 passages): `Index
  Scan using "IX_SearchPassages_EmbeddingVector"` with the filter, the subqueries as
  hashed sets computed once.
- **Files**: `backend/Core/Search/HybridSearch.cs`, `backend/Core/Search/SearchController.cs`,
  `tests/SAloha.Api.Tests/PerimeterViewsTests.cs`
- **Documentation**: search (RAG-13), ADR-0022 (follow-up done)
- **Commit**: #281, RAG-13
