# 2026-12-01 — Tests: lexical search read again once the index is written

<sub>[← Archives](../readme.md)</sub>

- **What**: `SearchTests.Seul_le_contenu_valide_est_indexe` waits for search to see
  the article, then checks `lexical` on a new search, like the other tests of the
  file.
- **Why**: the CI of `main` failed on 2026-12-01 on this test (`lexical` false, line 69),
  for a commit that touched only the interface; the same test passed on the previous commit.
  `HybridSearch.SearchAsync` searches the lexical before the vector: when background
  indexing writes the passages between the two queries, the first response that sees
  the article finds it only through the vector. The indexing queue processes one record at
  a time; loaded by the previous tests, it makes this case possible in CI.
- **Checked**: the mechanism was replayed by a disposable trial (wait of 400 ms between the two
  queries and of 200 ms before writing the passages): the test from before fails at the same line,
  the fixed test passes. Without the trial: complete `SearchTests` class, 12 green.
- **Files**: `tests/SAloha.Api.Tests/SearchTests.cs`
- **Documentation**: no rule changes; the API's code is not touched
- **Commit**: fix for an unstable test on `main`
