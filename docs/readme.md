---
title: S-Aloha — Free ITSM, ITIL and NIS 2 compliance platform (AGPLv3)
description: >-
  Open source, sovereign ITSM and ITIL software that you host yourself:
  ticket management, CMDB with network discovery, 3-tier mapping,
  rebuild plan and NIS 2 compliance (ANSSI ReCyF framework).
---

# 📚 S-Aloha documentation

> Everything you need to understand, install and develop S-Aloha.
> To discover the product and its user documentation, the [S-Aloha website](https://chrraj7.github.io/S-Aloha/en/)
> is the best starting point; this page is the complete index, for contributors.
> First visit? Start with the [README](../README.md), then the [Product](reference/product.md).
> The mobile app, [S-Aloha Mobile](https://github.com/chrraj7/S-Aloha-mobile) (iOS, Android), has its own repository and
> documentation.

## Reference

What is always true, updated with the code.

| | Document | For |
|---|---|---|
| 🧭 | [Product](reference/product.md) | Understanding the vision, the intended audiences and the practices covered |
| 📐 | [Business rules](reference/business-rules.md) | Knowing the roles, the console and the rules shared by every practice |
| 🗂️ | [ITIL practices](reference/practices/readme.md) | **Specifying or implementing** a practice: a numbered rule, a ✅ / 🔜 status, a batch; choosing a rule to take on |
| 🏗️ | [Architecture](reference/architecture.md) | Seeing how everything fits together: containers, core, modules, API |
| 🗄️ | [Database](reference/database.md) | Reading the data model and the analysis formats |
| 🖥️ | [Frontend](reference/frontend.md) | Adding a screen or a module, following the design |
| ⚙️ | [Operations](reference/operations.md) | Installing, connecting Active Directory, upgrading |
| 📊 | [Reporting](reference/reporting.md) | Reading the dashboard: health score, indicators per tab, filters, exports |
| 🔎 | [Search](reference/search.md) | Understanding hybrid search: indexed content, similar cases, embeddings service |
| 🎛️ | [Optional features](reference/optional-features.md) | Turning on or off [assisted ticket triage](reference/assisted-ticket-triage.md), the [assisted CMDB](reference/assisted-cmdb.md) and the [MCP server](reference/mcp-server.md), run outside the API; setting up the language model |
| 🛰️ | [Inventory agent](reference/inventory-agent.md) | Installing the agent on workstations, understanding its architecture, its flows, what it collects and its security |
| 🏢 | [Organisation](reference/organisation.md) | Name, logo, message, support contact and time zone of the organisation, set by the Admin, co-branded with S-Aloha |
| 🧭 | [Resilience and NIS 2](reference/resilience-and-nis2.md) | For whoever carries security or continuity: what S-Aloha brings against point 4 of Implementing Regulation (EU) 2024/2690, requirement by requirement, and what it does not |
| 🕸️ | [Mapping and resilience](reference/mapping-and-resilience.md) | Drawing the CMDB in three tiers, from the business to the infrastructure; critical components, rebuild order and duration, NIS 2 evidence |
| ✍️ | [Assisted drafting](reference/assisted-drafting.md) | Drafts of knowledge articles and major incident reviews, prepared on request, with checked facts (in progress, F17: calibration left) |
| 🧭 | [Perimeters](reference/perimeters.md) | Rights scoped by department, site or entity (rights, visibility, administration screen) |
| 🛠️ | [Administration and frameworks](reference/administration.md) | Users and roles, health, global audit log, duplicates, categories (ADM) |
| 🛡️ | [Security](reference/security.md) | Preparing a production deployment |
| 📖 | [Glossary](reference/glossary.md) | Finding an ITIL, technical or Malagasy term |

## Decisions, plan and history

| | | Lifetime |
|---|---|---|
| ⚖️ [Decisions (ADR)](decisions/readme.md) | The structuring choices and **why** | Final: replaced, never rewritten |
| 🗺️ [Action plan](action-plan.md) | The open work streams and the roadmap | Living: empties as work progresses |
| 🗃️ [Archives](archives/readme.md) | Dated findings and journals of the topics handled | Frozen |
| 🔄 [Protocol](documentation-protocol.md) | The routine that keeps all this up to date | Living |
| 💛 [Sponsor S-Aloha](sponsoring.md) | Funding the roadmap: sponsoring, services | Living |

The cycle: a dated finding goes to the **archives**; what it reveals that lasts joins the
**reference**; what is left to do goes to the **plan**; what is settled becomes a
**decision**.

## What goes where

| I have… | I put it in… |
|---|---|
| a bug, a vulnerability | [GitHub Issues](https://github.com/chrraj7/S-Aloha/issues) ([ADR-0001](decisions/adr-0001-github-issues-source-of-truth.md)) |
| a work stream that needs an intention | [`action-plan.md`](action-plan.md) |
| an audit, a state of play | `archives/`, dated in the file name |
| a topic handled today | its journal entry, `archives/journaux/YYYY-MM-DD-identifier.md` ([protocol](documentation-protocol.md#3-log-the-subjects-handled)) |
| a notable change for those who install | a note in [`changelog.d/`](../changelog.d/readme.md) |
| a settled, structuring decision | an ADR in [`decisions/`](decisions/readme.md) |
| a lasting fact about how things work | the relevant reference document, **in the same commit as the code** ([ADR-0002](decisions/adr-0002-documentation-in-the-repository.md)) |

## Licence

Code and documentation are under the [AGPLv3](../LICENSE)
([ADR-0006](decisions/adr-0006-agplv3-licence.md)).

## Conventions

- Documentation and code identifiers in **English**, British spelling (English edition).
- Files in **lower-case-with-hyphens**; **relative** links.
- **One document, one nature**: finding, plan, decision or reference, never a mix.
- Diagrams in **Mermaid**, displayed directly by GitHub.
- Screenshots in [`screenshots/`](screenshots/), to be regenerated when the interface changes.
- The [S-Aloha website](https://chrraj7.github.io/S-Aloha/en/) presents the product and publishes the
  user documentation (reference, practices, installation), rebuilt at every merge
  (`mkdocs.yml`): this English edition under `/en/`, the French edition at the root, each with a
  link to the other. The decisions, the action plan, the archives and the protocol are not
  there: they stay here, in the repository, for contributors. Nothing is renamed or
  rewritten for the site: `scripts/mkdocs-accueil.py` turns the `readme.md` files into home
  pages, sends links to a file outside `docs/` to the repository, turns links to an
  unpublished page into text, removes the tracking notes (work stream codes, steps, decision
  dates, PR numbers, “Batch” column) and gives each page its description. A passage
  reserved for the repository is wrapped in `<!-- site:hors -->` and `<!-- /site:hors -->`:
  GitHub shows it, the site does not publish it. The menu is set in `mkdocs.yml` (`nav`),
  the site's home page in `assets/site/accueil.html`.
- The code sometimes cites the documentation (`docs/reference/frontend.md § Design`, `ADR-0005`): a
  rename requires updating these references (`grep -rn "docs/\|ADR-" backend frontend/src`).
- Before committing:

  ```bash
  python3 scripts/check-docs.py   # links, anchors and cited paths
  ```
