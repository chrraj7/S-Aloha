# 🔎 Search

> Hybrid search (words and meaning) over S-Aloha's validated content: searching the
> knowledge, finding similar cases. A cross-cutting capability of the core, not an
> ITIL practice. Rule prefix: **RAG**. Conventions (✅ / 🔜, batches):
> [business rules](business-rules.md#3-conventions-of-this-reference). Decisions:
> [ADR-0013](../decisions/adr-0013-hybrid-search-separate-embeddings-service.md),
> [ADR-0022](../decisions/adr-0022-pgvector-similarity-in-postgresql.md) (pgvector).

<sub>[← Documentation](../readme.md) · [Product](product.md) · [Business rules](business-rules.md) · [Architecture](architecture.md) · [Database](database.md) · [Frontend](frontend.md) · [Operations](operations.md) · [Security](security.md) · [Glossary](glossary.md)</sub>

## 1. Purpose

Find what the organisation already knows, even when worded differently:

- **search first** in the knowledge before opening an incident or a request
  ([KB-04](practices/knowledge-management.md));
- recognise, from an incident or a problem, the **similar cases** already handled
  ([INC-19](practices/incident-management.md)).

Search is **hybrid**: a **lexical** signal (the words, PostgreSQL full text) and
a **semantic** signal (the meaning, vectors produced by the `bge-m3` model), merged.
Without the embeddings service, it stays lexical.

## 2. Indexed content

| Source | Indexed when | Indexed text | Status |
|---|---|---|---|
| Knowledge article | Status **Published** | Title, summary, content | ✅ |
| Problem | Status **Known error**, **Resolved** or **Closed** | Title, description, “Root cause: …”, “Workaround: …” | ✅ |
| Incident | Status **Resolved** or **Closed**, with a resolution | Title, description, “Resolution: …” | ✅ |
| Attachment ([SOC-25](business-rules.md#9-traceability-comments-administration)) of one of the sources above | When its record is | “Attachment: <name>”, then the extracted text (RAG-12) | ✅ |

No draft, no incident in progress, nor their attachments: only **validated** content is
offered as an answer. A result is visible only to those who see the record (RAG-13); an
attachment follows its record.

## 3. Rules

| ID | Rule | Status | Batch |
|---|---|---|---|
| RAG-01 | Only **validated content** is indexed (§ 2). A record that **leaves** these statuses (article archived or back to draft, problem reopened, incident reopened) or that is **deleted** leaves the index: every creation, modification or deletion of an article, problem or incident is queued, and reindexing removes the old passages before recreating only those of a record that is still eligible. Asynchronous removal: a few moments | ✅ | |
| RAG-02 | **Without the embeddings service** (`Embeddings:Url` empty, outage, timeout: 5 s for a search, 120 s for indexing), search stays **lexical, without an error**; passages are created without a vector and vectorised when the service is back (at startup, if any are missing) | ✅ | |
| RAG-03 | The index is **derived**: updated in the background each time an article, problem or incident is saved (EF interceptor → queue → indexer, one record at a time); built at startup if it is empty; an indexing failure **never** blocks the save | ✅ | |
| RAG-04 | **Passages** of 800 characters at most, split by paragraphs; a paragraph that is too long is split with a 100-character overlap; the title goes with each passage into the vector | ✅ | |
| RAG-05 | **Free search**: lexical = `tsvector` “english” on title and passage (GIN index; “french” in the French edition, the `EnglishSearchConfig` migration rebuilds the column), terms combined with **OR**, ranking `ts_rank_cd`; semantic = `bge-m3` cosine computed in PostgreSQL by pgvector (HNSW index on `EmbeddingVector vector(1024)`; the 20 closest, then the RAG-07 floor); **RRF** fusion (k = 60) at record level (its best passage); each result says whether it was found **by words, by meaning or both** | ✅ | |
| RAG-06 | **Similar cases** of an incident or a problem: meaning on title and description (2,000 characters at most), words on the title alone; indexed articles, problems and incidents, the record itself excluded; 5 results. An open incident therefore only sees resolved incidents | ✅ | |
| RAG-07 | **Similarity floor**: cosine `Search:MinSimilarity` = 0.5 by default. **Not measured**: to calibrate on a real query set with `bge-m3` (RAG-10) | ✅ (provisional value) | |
| RAG-08 | **Administration › Search index** (Admin): state of the service (configured, reachable, model, vectors in memory), and per source: records, passages, passages with a vector, last indexing; **rebuild** of the index in the background | ✅ | |
| RAG-13 | **Perimeters** ([PER-09](perimeters.md)): search and similar cases only return the records visible to the user (their perimeters, published articles of everyone); filtered in the lexical and vector queries, before ranking, on the live record (its current perimeter, [PER-07](perimeters.md)), without copying the perimeter into the index; the similar cases of an invisible record answer 404 | ✅ | |
| RAG-09 | From an incident's similar cases, **link** the chosen article or problem to the incident in one click (completes INC-19): a “Link” button on the articles and problems of an incident's similar cases | ✅ | 2 |
| RAG-10 | **Calibration**: a set of at least 30 queries with their expected answers; floor and number of results set from the measured precision, recorded here. **Measure of 2026-11-09** (test environment, 36 test records; 36 queries worded differently from the titles, 4 of them without an expected answer; set validated by the maintainer): right answer among the first 5 hybrid results for 81% of the queries at 0.50, **88% at 0.47**, 91% at 0.45; no query without an answer goes above 0.449, hence 0.47 (0.02 margin). Number of results unchanged: 10 for free search, 5 for similar cases. Synthetic data: to be measured again on real data after the first stable version | ✅ | 1 |
| RAG-11 | **Suggestions while typing**: when creating an incident or a request, the similar cases appear as soon as the title is entered (4 characters at least, after a short typing pause; 5 results) | ✅ | 2 |
| RAG-12 | **Attachments** indexed (text extracted from the uploaded documents, SOC-25; decisions of 2026-11-09 and of 2026-11-24, #280): plain text (txt, log, csv, json, eml), PDF with a text layer (PdfPig, Apache-2.0), Office Open XML (docx, xlsx, pptx) and OpenDocument (odt, ods, odp) read as zip archives of XML, without a library; **100,000 characters** at most per file; no OCR (images, scanned PDFs), nor doc, xls, ppt, msg or zip. The passages, prefixed “Attachment: <name>”, are **attached to the record**: same statuses (RAG-01), same rights (RAG-13). Reindexing on upload and removal; storage turned off or unreadable file: the attachment is skipped and logged, the record stays indexed (RAG-03). XML is read as a stream, without DTD or external entity, 20 million characters at most per document | ✅ (`AttachmentText`, `SearchIndexer`) | 3 |

## 4. Interface

| Place | Content | Status |
|---|---|---|
| Knowledge | “**Search first**” block under the register's title (`RecordList` accepts `intro`): free search, results marked words / meaning | ✅ |
| Incident record, problem record | “**Similar cases**” box in the Information tab | ✅ |
| Administration › Search index | State and rebuild (RAG-08); amber notice if the embeddings service is unreachable | ✅ |

## 5. API

| Route | Policy | Role |
|---|---|---|
| `GET /api/search?q=&types=&limit=` | User | Free search (RAG-05); `types`: `article`, `problem`, `incident`, comma-separated |
| `GET /api/search/similar?type=&id=` | User | Similar cases (RAG-06) |
| `GET /api/search/status` | Admin | Index state (RAG-08) |
| `POST /api/search/reindex` | Admin | Rebuild in the background (202) |

## 6. Operations

The compose `embeddings` service, memory cap and model download, running without
the service, rebuild: [operations § Search](operations.md#search).

## 7. Acceptance scenarios

- **RAG-01** — *Given* a Draft article containing “VPN gateway”, *when* searching for “gateway”, *then* it does not appear; published, it appears; archived, it disappears again (likewise for a reopened problem or a deleted incident).
- **RAG-12** — *Given* a resolved incident whose procedure is in an attached `.odt` file, *when* searching for a word of the procedure, *then* the incident is found; the attachment of an incident in progress is not; once the attachment is removed, the word no longer finds the incident.
- **RAG-02** — *Given* an empty `Embeddings:Url`, *when* searching for “VPN outage”, *then* the results come from words alone, without an error.
- **RAG-03** — *Given* an embeddings service that is down, *when* an article is published, *then* publishing succeeds; the article is found by words, then by meaning when the service is back.
- **RAG-05** — *Given* an article “Restore a VPN session that keeps dropping”, *when* searching for “remote connection that falls over”, *then* it is found **by meaning** even with no word in common.
- **RAG-06** — *Given* the incident in progress “VPN unavailable”, *then* its similar cases list at most 5 items, without itself, including resolved incidents and the linked known error.
