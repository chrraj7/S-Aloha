# 2026-12-13 — English edition: full-text search in English (RAG-05)

<sub>[← Archives](../readme.md)</sub>

- **What**: the lexical part of the hybrid search uses the PostgreSQL text search configuration “english”
  (`HasGeneratedTsVectorColumn` and both `to_tsquery` calls of `HybridSearch`). PostgreSQL 16 cannot change the
  expression of a generated column: the `EnglishSearchConfig` migration drops the column and its GIN index and
  creates them again, and PostgreSQL computes the vector of every passage already indexed. The embeddings and the
  semantic part do not change.
- **Why**: decision of the maintainer of 2026-12-13; the contents of the English edition are in English, and the
  French configuration neither stemmed them (“rebooted” stayed whole) nor dropped their stop words.
- **Verified**: a new test finds “Gateway QX93W rebooted” by “reboot”, by the lexical part (checked beforehand in
  PostgreSQL 16: `french` keeps `rebooted`, `english` gives `reboot`); the similar-cases test now uses English
  contents, as French function words (“du”, “en”) are no longer stop words; search, attachment search, perimeter
  views, triage reads and migration tests pass locally (the lab node did not answer).
- **Remaining**: the calibration of RAG-10 (floor and number of results) was measured on French contents; to
  measure again on the lab, at the maintainer's request.
