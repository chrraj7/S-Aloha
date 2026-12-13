# 2026-11-16 — Tests: the embeddings simulator no longer depends on the process (#311)

<sub>[← Archives](../readme.md)</sub>

- **What**: `FakeEmbeddingClient` hashes the words with FNV-1a instead of `string.GetHashCode()`.
  A word occupies the same dimension from one test run to the next.
- **Why**: the CI of `main` failed on 2026-11-14 on
  `PerimeterViewsTests.RAG_13_le_filtre_des_perimetres_precede_le_classement` (6 results instead
  of 5), then passed on the rerun, on the same commit. `string.GetHashCode()` is drawn at
  random for each process: on some runs, a word of a record created by another
  test fell on the dimension of the searched word, and that record, a neighbour in the
  vector sense (similarity above 0.47 for a passage of four words at most), was added
  to the results.
- **Checked**: `SearchTests.Le_simulacre_d_embeddings_est_le_meme_d_une_execution_a_l_autre`,
  red without the fix (dimension 609 instead of 447 in the trial). The mechanism was replayed
  by a disposable test: a resolved incident whose title is a word chosen to fall on the
  dimension of the searched word, without any common word, comes out in `/api/search`. Complete
  API suite twice in a row: 381 green.
- **Left**: a collision between two words of different tests remains possible, but it is
  now the same at each run: it shows in the PR that introduces it, no longer at
  random on `main`.
- **Files**: `tests/SAloha.Api.Tests/FakeEmbeddingClient.cs`,
  `tests/SAloha.Api.Tests/SearchTests.cs`
- **Documentation**: no rule changes; the API's code is not touched
- **Commit**: fix for #311
