# ADR-0022 — pgvector: vector similarity is calculated in PostgreSQL

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-11-09
- **Status**: accepted — replaces point 3 of [ADR-0013](adr-0013-hybrid-search-separate-embeddings-service.md) ("vectors without pgvector")
- **Decision-maker**: Leipa

## Context

[ADR-0013](adr-0013-hybrid-search-separate-embeddings-service.md) kept the passages'
vectors in memory in the API (brute-force cosine) and set pgvector aside until
a volume threshold. Two needs change the picture before the first stable version:

- a **second consumer** of the index is planned (MCP server, after v1.0.0):
  vectors that exist only in the memory of one process cannot be shared;
- changing the PostgreSQL image **before** v1.0.0 requires no migration from the
  installations; afterwards, it would be a breaking change for each of them.

Maintainer's decision of 2026-11-09: adopt pgvector now. Meilisearch remains set aside
(an external index to keep up to date, perimeters included, PER-07 and RAG-13).

## Decision

1. **Image** `pgvector/pgvector:0.8.7-pg16` (same PostgreSQL 16, `vector` extension);
   the extension is declared in the model (`HasPostgresExtension("vector")`) and created by
   the `Pgvector` migration.
2. **Generated column** `EmbeddingVector vector(1024)`, calculated by PostgreSQL from
   `Embedding` (`real[]`, the only column known to the EF model); a vector of another
   dimension is `NULL` there. The dimension is that of `bge-m3` (`SearchPassage.Dimensions`):
   a model of another dimension requires a migration.
3. **HNSW index** (`vector_cosine_ops`) on this column; query "the 20 nearest
   first, the similarity floor afterwards" (a distance filter in the same `WHERE`
   clause sets the index aside), iterative scan `hnsw.iterative_scan = relaxed_order` so
   that the filter by type does not empty the list; the candidates are re-ranked by their
   exact distance.
4. **No more in-memory copy**: `VectorStore` is removed; any process that reads the database
   sees the same index, as soon as it is written, without reloading.

The rest of ADR-0013 holds: separate embeddings service, PostgreSQL full text, RRF
fusion, derived index, lexical search without the service.

## Measurements (2026-11-09, random vectors of 1024 dimensions, PostgreSQL 16 in a container)

| Method | 10,000 passages | 50,000 passages |
|---|---|---|
| Exact calculation in PostgreSQL, `real[]` conversion at each row | ≈ 195 ms | ≈ 1.1 s |
| Exact calculation on a stored `vector` column | ≈ 100 ms | ≈ 800 ms |
| **HNSW index** (type filter included) | — | **≈ 4 ms** (≈ 87 ms cold) |

The exact calculation in PostgreSQL is slower than in-memory brute force (the 4 KB
vectors are stored out of line, TOAST): it is the HNSW index that makes pgvector a gain.
Building the index on 50,000 existing passages takes about two minutes, once;
afterwards it grows at each insertion.

## Consequences

- **API memory**: it no longer grows with the index.
- **Image**: Debian (glibc) instead of Alpine (musl). A database created by the old image
  must be **backed up then restored** (or its indexes rebuilt by `REINDEX
  DATABASE`): text sorting differs between the two C libraries
  ([operations § Search](../reference/operations.md#search)).
- **Managed PostgreSQL**: the `vector` extension must be available there **in version 0.8.0 or
  later** (iterative index scan, `hnsw.iterative_scan`), which is the case with
  most hosting providers; without the extension, the migration fails at start-up; with an
  older version, the vector query fails, is logged, and the search
  stays lexical (RAG-02).
- **Approximate search**: HNSW may miss a neighbour; over 20 candidates re-ranked
  exactly, the effect is negligible, to be checked on real data: the calibration of RAG-10 (2026-11-09) was measured before pgvector, with an exact in-memory cosine.
- **Possible next step**: the perimeter filter (RAG-13, currently after the ranking)
  can enter the SQL query; it will be the prerequisite of an MCP server. *Done on
  2026-11-11 (#281): filter in the query, the HNSW index is still used.*

## Alternatives considered

- **Status quo (ADR-0013)** — set aside: vectors locked in one process, memory tied to the
  volume, change of image pushed back after v1.0.0.
- **Exact calculation in PostgreSQL, without an index** — set aside after measurement (table above).
- **`Pgvector.EntityFrameworkCore` package** (`vector` type in the EF model) — set aside: its
  version 0.3.0 only declares Npgsql EF 9, S-Aloha is on EF 10; the generated column avoids
  any new .NET dependency.
- **Meilisearch** — set aside: one more service and a separate index to keep up to date (the
  perimeters included), while PostgreSQL already carries the full text and the vectors.
