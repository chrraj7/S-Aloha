# 📚 Knowledge management

> ITIL practice *Knowledge management*. Code: `backend/Modules/KnowledgeManagement`,
> `frontend/src/modules/knowledge-management`. Rule prefix: **KB**. Common core and
> conventions (✅ / 🔜, batches): [business rules](../business-rules.md).

<sub>[← Business rules](../business-rules.md) · [All practices](readme.md)</sub>

## 1. Purpose and scope

*ITIL purpose: maintain and improve the effective, efficient and convenient use
of information and knowledge across the organisation.*

An **article** captures a solution, a procedure, a known error or a frequent
answer, so that it can be used again (faster incident resolution, consistent request
fulfilment). The practice covers writing, validation, publication,
periodic review and withdrawal. Out of scope: the documentation of the S-Aloha project
itself.

## 2. Roles and rights

| ITIL role | Application role | Responsibilities |
|---|---|---|
| Author | User | Writes and updates the drafts |
| Article owner | AD owner | Accountable for accuracy, leads the reviews |
| Knowledge manager | Manager | Validates and publishes, archives |

| Action | User | Manager | Admin | Status |
|---|---|---|---|---|
| Create, change a draft | ✔ | ✔ | ✔ | ✅ |
| Publish | ✘ | ✔ | ✔ | ✅ |
| Edit a published article | ✔ (back to Draft) | ✔ (stays published) | ✔ | ✅ |
| Submit one's draft for publication | ✔ | — | — | ✅ KB-21 |
| Confirm at review, request archiving | Owner | ✔ | ✔ | ✅ KB-17 |
| Archive, reactivate | ✘ | ✔ | ✔ | ✅ KB-18 |
| Delete | ✘ | ✘ | ✔ | ✅ |

## 3. Data

Common fields (reference `KB-YYYY-NNNN`, title, summary = description, status,
AD owner, creator, dates): [common core](../business-rules.md#5-rules-shared-by-the-practices).

| Field | Type | Mand. | Values / rule | Status |
|---|---|---|---|---|
| `ArticleType` | text 20 | ✔ | Solution, Procedure, Known error, FAQ | ✅ |
| `Content` | text | on publication | Content in Markdown, rendered without raw HTML (KB-10) | ✅ |
| `Keywords` | text 300 | | Keywords, separated by commas | ✅ |
| `ReviewDate` | date | | Next review; publication + 12 months if empty (KB-11) | ✅ |
| `PublishedBy`, `PublishedAt` | text, date | auto | Publication (SOC-08) | ✅ |
| `SubmittedAt`, `SubmittedBy` | date, text | auto | Draft submitted for publication, cleared on publication or archiving (KB-21) | ✅ |
| `LastReviewedAt`, `LastReviewedBy` | date, text | auto | Last confirmed review (KB-17) | ✅ |
| `ArchiveRequestedAt`, `ArchiveRequestedBy`, `ArchiveRequestReason` | date, text, text 500 | on request | Archiving requested at review, settled by the manager's decision (KB-17) | ✅ |
| `HelpfulCount`, `NotHelpfulCount` | integer | auto | Readers' feedback on the published version, reset at each publication | ✅ KB-13 |
| `Version` | integer | auto | Incremented at each publication | ✅ KB-15 |
| Versions (`KnowledgeArticleVersions`) | list | auto | Version, title, summary, type, content, authors, publication; deleted with the article | ✅ KB-15 |
| Votes (`KnowledgeFeedbacks`) | list | auto | One vote per reader and per article (useful or not), changeable | ✅ KB-13 |

## 4. Life cycle

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Draft
    Draft --> Published : Manager, content
    Published --> Draft : edited by a User
    Published --> Archived : Manager
    Archived --> Draft : reactivation
```

| From → To | Who | Conditions (400 otherwise) | Effects | Status |
|---|---|---|---|---|
| — → Draft | Everyone | Title, type | Reference | ✅ |
| Draft → Published | Manager | Content filled in | `PublishedAt`, `PublishedBy`; default `ReviewDate` (KB-11); submission settled; version + 1, kept (KB-15); four eyes (KB-16) | ✅ |
| Published → Draft | Auto | Edit of the title, summary, content or type by a User, or by a non-Admin manager who would be its only author (KB-16) | Publication cleared | ✅ |
| Published → Archived | Manager | | Archiving request settled; removed from suggestions and from search by default | ✅ KB-18 |
| Archived → Draft | Manager | | | ✅ KB-18 |
| Draft → Archived | Manager | Abandoning a draft | | ✅ KB-18 |

## 5. Business rules

| ID | Rule | Status | Batch |
|---|---|---|---|
| KB-01 | Article types: Solution, Procedure, Known error, FAQ; summary, content, keywords, review date | ✅ | |
| KB-02 | **Published**: manager only, content mandatory; timestamps `PublishedAt` / `PublishedBy`, cleared on going back to Draft | ✅ | |
| KB-03 | **Editing a published article** (title, summary, content or type) sends it back to **Draft**; an edit by a manager counts as publication, unless they would be the only author of the new version (KB-16, except Admin): the article then goes back to Draft (tacit decision of 2026-11-09, #215); keywords, review date and owner can be changed freely | ✅ | |
| KB-04 | The register's **search** covers the title, the reference, the keywords and the content, case-insensitive; the register does not return the content (SOC-13). At the top of the register, the "**Search first**" block queries **hybrid search** (words and meaning) over published articles, established problems and resolved incidents ([RAG-05](../search.md)) | ✅ | |
| KB-05 | **Review due**: a Published article whose review date has passed comes up in the managers' "Follow-ups" | ✅ | |
| KB-10 | The content is rendered as **Markdown** (headings, lists, code, quotes, bold, italics, http(s) and mailto links), without interpreting raw HTML; **Reading** tab of the record | ✅ | |
| KB-11 | On publication, an empty review date is set to **publication + 12 months** | ✅ | |
| KB-12 | **Known error article** created from a problem (PRB-30): type *Known error*, title, symptoms (description of the problem) and workaround carried over, linked to the problem; when the problem is Closed *Fixed*, the article is suggested for archiving (managers' Follow-ups) | ✅; article draft from a resolved incident, on request: ✅ [assisted drafting](../assisted-drafting.md) (RED-01, optional feature) | |
| KB-13 | **Readers' feedback**: "useful / not useful" on a published article, one vote per user; 3 more "not useful" than "useful" flag it as a follow-up to its owner | ✅ (changeable vote; flagged: notification to the owner when the threshold is crossed, console of the owner, My work, and of the managers, Follow-ups; a new publication starts again without votes) | 3 |
| KB-14 | **Usage**: number of incidents and requests linked to the article (INC-19), shown on the record | ✅ | |
| KB-15 | **Versions**: each publication keeps the previous version (content, author, date), viewable on the record | ✅ (each publication is kept: number, content, authors, publisher, date; an edit of a published article by a manager republishes it as a new version; "Published versions" box on the record) | 3 |
| KB-16 | **Four eyes**: a manager does not publish an article of which they are the only author, except Admin | ✅ (authors: the creator and anyone who changed the title, summary, type or content, according to the audit log; 400 otherwise; also applies at each republication: an edit of a published article by its only author sends it back to Draft, KB-03); a draft from [assisted drafting](../assisted-drafting.md) changes nothing: the assistance is not an author (RED-10, ✅) | 3 |
| KB-17 | **Review**: at the review date, the owner (in person or through their AD group) or a manager confirms the article (new review date, one year by default, without going back to Draft) or requests its archiving, with a reason; the request comes up in the managers' "Decisions" | ✅ | |
| KB-18 | **Archive** and reactivate: manager only; transitions per § 4 (SOC-05) | ✅ | |

## 6. Deadlines, calculations and alerts

| ID | Rule | Status | Batch |
|---|---|---|---|
| KB-20 | Notifications (SOC-21): draft submitted for publication → managers; publication → author; review due → owner | ✅ | |
| KB-21 | **Submit for publication**: a User marks their draft "ready" (content required); it comes up in the managers' "Decisions" | ✅ | |

## 7. Links with other practices

| Link | Direction | Rule | Status |
|---|---|---|---|
| Problem → Article | Known error | KB-12, PRB-30 | ✅ |
| Incident → Article | Solution used (link, counted by KB-14); suggestion | INC-19, KB-14 | ✅ (link, usage; suggestion through the similar cases, [RAG-06, RAG-09](../search.md)) |
| Request → Article | Fulfilment procedure | Manual link | ✅ |
| Change → Article | Implementation procedure | Manual link | ✅ |

## 8. Console and indicators

Console ✅: articles to review and known error articles to archive (Follow-ups,
managers, KB-12); drafts submitted for publication and archiving requests (Decisions,
KB-21, KB-17); articles judged not very useful (managers' Follow-ups, My work of the
owner, KB-13); my articles (My work).

| Indicator | Calculation | Status |
|---|---|---|
| Volume by status and by type | | ✅ (status) / 🔜 |
| Most used articles | KB-14, top 10 | ✅ KB-30 ([REP-45](../reporting.md#7-compliance-and-metrics)) |
| Share of up-to-date articles | Published ones whose review is not due | ✅ KB-31 (REP-45) |
| Incidents resolved with an article | Resolved incidents linked to an article / resolved incidents | ✅ KB-32 (REP-45) |

## 9. API

| Route | Policy | Role |
|---|---|---|
| `GET /api/knowledge` (filters `status`, `q`, `owner`), `GET /api/knowledge/{id}` | User | Register (without content), record |
| `POST /api/knowledge`, `PUT /api/knowledge/{id}` | User (Published: Manager) | Writing, transitions |
| `DELETE /api/knowledge/{id}` | Admin | Deletion |
| `POST /api/knowledge/{id}/submit` | User | Submit a draft for publication (KB-21) |
| `POST /api/knowledge/{id}/review` (`{ nextReviewDate }`), `POST /api/knowledge/{id}/archive-request` (`{ reason }`) | Owner of the article, Manager | Review confirmed, archiving requested (KB-17) |
| `GET /api/knowledge/{id}/usage` | User | Linked incidents and requests (KB-14) |
| `GET /api/search/similar?type=incident&id=` | User | Suggestions for an incident: similar cases (INC-19, [RAG-06](../search.md)) |
| `GET/POST /api/knowledge/{id}/feedback` (`helpful`) | User | My vote; useful / not useful feedback on a published article (KB-13) |
| `GET /api/knowledge/{id}/versions` | User | Published versions (KB-15) |

## 10. Acceptance scenarios

- **KB-02** — *Given* a draft without content, *when* a Manager publishes it, *then* 400; a User who publishes, 403.
- **KB-03** — *Given* a Published article, *when* a User changes its content, *then* it goes back to Draft, `PublishedAt` empty; if they change only the keywords, it stays Published. *Given* a Published article whose only author is a non-Admin manager, *when* they rewrite its content, *then* it goes back to Draft without a new version; edited by another manager, it stays Published with one more version.
- **KB-10** — *Given* a content "`# Steps`" and "`<script>`", *then* the record shows a heading and the text `<script>` escaped.
- **KB-11** — *When* a Manager publishes an article without a review date on 7 October 2026, *then* its review date is 7 October 2027.
- **KB-17** — *Given* a Published article owned by Fara, *when* Fara confirms the article without a date, *then* it stays Published and its review moves to one year later; another User, 403.
- **KB-18** — *When* a User archives an article, *then* 403; a Manager, the article becomes Archived.
- **KB-21** — *When* a User submits a draft with content, *then* it appears in the managers' "Decisions" until it is published.
- **KB-12** — *Given* a problem moved to Known error, *when* the suggestion is accepted, *then* a *Known error* draft carries over the workaround and is linked to the problem.
