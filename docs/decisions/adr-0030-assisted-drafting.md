# ADR-0030 — Assisted drafting: text drafts returned as suggestions, with checked facts

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-12-07
- **Status**: proposed
- **Decision-maker**: Leipa

## Context

Assisted ticket triage and the assisted CMDB
([ADR-0023](adr-0023-optional-features-and-language-model.md)) ask the
language model for **values**: a category, a type, a relationship, taken from a
closed list and validated by a schema ([OPT-25](../reference/optional-features.md#4-language-model-connector)).
Yet part of a service desk's work is **text**: the knowledge article
that is not written after resolving an incident, the review of a major incident
that is reconstructed by hand from the history. This text is then missing from the search
([RAG-01](../reference/search.md)) and from assisted triage, which vote on resolved
incidents and published articles.

A chat assistant built into the console was studied on 2026-12-07 and set aside (see
the alternatives): free text impossible to validate, conversations to keep, no
measurement possible. The MCP server ([ADR-0024](adr-0024-mcp-server-separate-read-only-container.md))
remains the way for free discussion, with the assistant each person uses.

## Decision

1. **One more optional feature**, "Assisted drafting" (key
   `assisted-drafting`), in the shared `features` container, through the single
   language model connector (OPT-21). Switched off by default; mandatory dependency: the language
   model set (OPT-03).
2. **Drafts, never a sending.** The text produced is a **suggestion**
   ([OPT-14](../reference/optional-features.md#3-contract-between-the-api-and-the-features-container)):
   the user who asked for it rereads it, changes it if needed, then accepts or dismisses it
   (OPT-15). Nothing is published, sent or saved without this step. The draft is visible
   only to its requester, whose perimeters have bounded the sources; it is never recalculated
   automatically, even if the record changes in the meantime.
3. **First batch of two tasks**, chosen because their draft has a destination in
   S-Aloha and a human validation already provided for by the practice:
   - **Knowledge article** drawn from a resolved incident: it becomes an article with the status
     Draft, which follows the submission ([KB-21](../reference/practices/knowledge-management.md))
     and the four eyes of publication (KB-16);
   - **Major incident review**: description and timeline suggested for the problem
     linked to the major incident ([INC-15](../reference/practices/incident-management.md));
     it fills the problem's description if it is empty, otherwise is added to it under a
     subheading.
   The drafts are written in English, like the interface.
4. **On request only.** A request is born from a click; no draft is produced
   automatically. A prompt, calculated without a model, suggests the step ("This resolved incident has
   no article: prepare a draft?").
5. **Facts checked by calculation.** The output remains JSON validated by the task's schema
   (OPT-25); in addition, any reference, date, time, number or pseudonymisation token
   present in the draft must appear in the sources sent. Otherwise, the draft is
   dismissed and counted. For the comparison to be calculable, dates and times are written in an
   imposed format, in the organisation's time
   ([ADR-0029](adr-0029-organisation-identity-and-time.md)). This check does not establish that a text is right; it prevents a
   verifiable fact from being invented. The rest is up to the review.
6. **No partial stream.** A request goes through the feature's queue (OPT-28); the
   draft arrives whole, validated, on the record. The user can leave the page: the
   draft waits for them.
7. **The assistance is not an author.** Whoever accepts becomes the creator or the author of
   the change; the audit log carries the origin "Assisted drafting" (OPT-08); the
   four eyes of KB-16 do not change.
8. **Measured and calibrated like the others**: drafts accepted as they are, corrected,
   rejected, expired, and articles published afterwards; fictitious test set before activation;
   a task below 70 % is switched off by default, as for the assisted CMDB (CMA-11).

## Consequences

- The value of a suggestion exceeds 2,000 characters (an article): the column
  `Proposals.After` widens (migration).
- The suggestions contract (OPT-14, OPT-15) gains two fields suggestible as text
  (`article` on an incident, `description` on a problem), an acceptance by creation
  (the article), on the model of the assisted CMDB's merge, a **requester** (the only one to see
  and decide on a draft) and an exception to the rule of stale suggestions: a
  draft is never recalculated, the review only says that the record has changed.
- The container reads, on behalf of a user, the comments and the history of a
  record: two more internal reads, same views as the public API (OPT-13).
- A published article is visible to the whole organisation ([PER-05](../reference/perimeters.md))
  when the incident is visible only to its perimeter: an article draft never restores
  the accounts or the emails, and flags the hostnames and addresses it cites, like the
  work notes it relies on (RED-08).
- The language model now also serves users who are waiting: a draft request
  goes before the next batch of a background analysis in the model's queue.
- An organisation that uses a model hosted outside its IT estate sends more text to it
  (comments, descriptions): always pseudonymised (OPT-24), to be entered in its record of processing.

## Alternatives considered

- **Chat assistant built into the console** (choice of agents and models,
  conversation history, comparison of two models) — set aside: free text impossible
  to validate by a schema, conversations to keep in clear against OPT-27, measurement reduced to
  impressions, and a large model needed, hence most often hosted. Free discussion
  goes through the MCP server.
- **Integrating third-party chat software** into the interface — set aside: its identity
  is not S-Aloha's (a shared account or a container token that sees all
  perimeters, refused by ADR-0024), its licence and its update cycle are not
  ours. Such software can plug into the MCP server, like any client.
- **Draft produced automatically** at each incident resolution — set aside: model load
  without a request, drafts never read, measurement skewed by expirations.
- **Free text without a fact check** — set aside: a date or a reference invented in
  a major incident review is the costliest defect and the easiest to check.
- **Direct sending** (reminder, communication) — postponed: S-Aloha broadcasts nothing today,
  and a text that leaves the application also leaves the measurement. The reminder and the summary
  of a thread, returned as a comment, form a second batch.
