### Changed

- **English edition, search** (RAG-05): the lexical part of the hybrid search reads the passages with the PostgreSQL configuration “english” (English stems and stop words) instead of “french”. The `EnglishSearchConfig` migration rebuilds the column and its index; PostgreSQL computes the vectors of the passages already indexed, and the embeddings do not change.

### Upgrading

- The `EnglishSearchConfig` migration rebuilds the full-text column of `SearchPassages`: on a large index, the start-up that applies it takes a little longer.
