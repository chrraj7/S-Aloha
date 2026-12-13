# ADR-0013 — Hybrid search: embeddings in a separate service, PostgreSQL full text, vectors without pgvector

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-10-08
- **Status**: accepted — point 3 ("vectors without pgvector") replaced by [ADR-0022](adr-0022-pgvector-similarity-in-postgresql.md) on 2026-11-09; the set-aside alternative "service hosted by a third party" is revisited by [ADR-0023](adr-0023-optional-features-and-language-model.md) on 2026-11-23 for the language model only, at the Admin's choice (the embeddings service stays local)
- **Decision-maker**: Leipa

## Context

S-Aloha's search compares strings (title, reference, keywords): it does not find
an article that describes the same symptom in other words, nor the already resolved incident
that resembles the one being handled. The ITIL practices need this: search the
knowledge before opening a ticket, recognise an incident already seen, link an incident
to a known problem ([KB-04](../reference/practices/knowledge-management.md),
[INC-19](../reference/practices/incident-management.md)).

A **hybrid** search combines two signals: the **words** (full text) and the **meaning**
(similarity between vectors produced by an embeddings model). The decision-maker's decisions:
the model runs in a **separate service**; the first phase indexes only **S-Aloha's
data** (no file repository); the application must work **without** this service.

## Decision

1. **Embeddings model in a separate service**: `bge-m3` (multilingual, 1024
   dimensions) served by Ollama, called over HTTP by the API (`Embeddings:Url`,
   `Embeddings:Model`). With no service configured, unreachable or too slow, the search
   stays **lexical**, without error ([RAG-02](../reference/search.md)).
2. **PostgreSQL full text**: `tsvector` column ("english" configuration in this edition, "french" in the French edition; title and
   passage), GIN index, `ts_rank_cd` ranking.
3. **Vectors without pgvector**: stored as `real[]` in the database, loaded **in memory** in
   the API (1024 × 4 bytes per passage), cosine similarity calculated in the API.
4. **Fusion** of the two rankings by **Reciprocal Rank Fusion** (k = 60), at the level of
   the record (its best passage).
5. **Derived index**: passages of 800 characters at most, updated in the background at
   each save of a validated content, rebuildable at any time.

Full specification: [search](../reference/search.md).

## Consequences

- No new dependency for PostgreSQL: the standard image is enough.
- The API loads no model: its memory remains that of a web application. The embeddings
  service needs about 1.2 GB of weights downloaded at first start-up and a
  memory limit of 3 GB.
- The API's memory grows with the index: about 4 KB per passage, i.e. 40 MB for
  10,000 passages. **Switch-over threshold to watch**: beyond a few tens of
  thousands of passages, or if the vector search time exceeds a hundred or so
  milliseconds, move to pgvector (new ADR).
- The search remains usable in all cases: a deployment without the embeddings
  service keeps a full-text search better than string comparison.
- The similarity floor (0.5 by default) **is not measured**: it must be calibrated
  on a real set of queries with `bge-m3` ([RAG-07](../reference/search.md)).
- Changing the embeddings model, or restoring a database, requires rebuilding
  the index (Administration › Search index).

## Alternatives considered

- **ONNX model inside the API's process** — set aside: about 2 GB of weights and memory
  in the web process, risk of stopping for lack of memory, slower start-up.
- **pgvector** — set aside at this stage: requires changing the PostgreSQL image, for a volume
  (a few thousand passages) that in-memory calculation handles without difficulty. To
  be reconsidered at the threshold given above.
- **External search engine** (Elasticsearch, OpenSearch, Meilisearch) — set aside: one more
  heavy service to operate, while PostgreSQL's full-text index is enough.
- **Embeddings service hosted by a third party** — set aside: the data of the incidents and
  problems would leave the organisation's IT estate, contrary to the principle of hosting
  in-house.
- **Semantic search alone** — set aside: it misses the exact matches
  (references, server names, error codes) that full text finds for sure.
