# ADR-0012 — NIS 2 framework: structure versioned in the repository, text imported by the administrator

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-10-08
- **Status**: accepted — amended on 2026-10-08 (see the addendum); points 3 and 4 completed by [ADR-0028](adr-0028-configurable-nis2-framework.md) on 2026-12-05: the embedded structure remains the default, the Admin can import a structure that replaces it
- **Decision-maker**: Leipa

## Context

S-Aloha adds a practice for assessing compliance with the **NIS 2** directive
([NIS 2 compliance](../reference/practices/nis2-compliance.md)). The framework adopted is
ANSSI's **French Cyber Framework (ReCyF)**, which sets out the measures of Article 21
of the directive: 20 objectives, four pillars, 152 requirements, in its version 2.5 of
17 March 2026, marked "working version".

Licence, checked on 2026-10-08:

- the legal notices of ANSSI's site place its content under the **Licence Ouverte /
  Etalab 2.0**, **except** that "the commercial exploitation of this content remains subject to
  prior authorisation";
- the ReCyF document carries no licence of its own.

S-Aloha is under the **AGPLv3** ([ADR-0006](adr-0006-agplv3-licence.md)), which allows
commercial use: including the text of the requirements would impose a restriction that the
project's licence does not permit.

The mappings to the **ISO/IEC 27002:2022** controls raise a second question:
the titles of the ISO controls are protected by ISO's copyright, and these
mappings do not come from ANSSI.

## Decision

1. The repository contains only the **factual structure** of the framework, in two CSV
   files embedded in the API (`backend/Modules/ComplianceAssessment/Referential/`):
   - `objectives.csv` (`objectifs.csv` in the French edition): number, title and pillar of the 20 objectives,
     according to the mapping tables published by ANSSI, translated into English in this edition;
   - `requirements.csv` (`exigences.csv` in the French edition): code of each requirement (e.g. `5.B.4-EI/EE`), objective, theme,
     targets (EI/EE or EE) and **numbers** of the ISO 27002:2022 controls, **without titles**,
     presented as **indicative**.
2. The **text of the requirements is not in the repository**: each organisation imports it
   from ANSSI's document, through a CSV import reserved for the administrator (Configuration
   section), which it carries out under its own responsibility with regard to ANSSI's
   conditions.
3. The structure is **versioned with the code**: at each start-up, the API aligns the database
   with the embedded CSV files (additions, update of the themes, targets and controls). This
   alignment **never overwrites the imported text** and does not delete a retired requirement,
   which answers may refer to.
4. A new version of the ReCyF is handled as a change of the code: CSV files updated,
   version declared in `ReferentialStore.Version`, rules of the practice and changelog
   updated. For v2.5: requirement 13.5 targeted EI/EE, 14.5 targeted EE.

## Consequences

- The repository stays entirely under the AGPLv3; no data under conditions of use enters it.
- **The database does not contain the text at installation.** As long as it is not imported, the
  questionnaire shows each requirement by its **identifier and its ISO controls**, with a
  message that points to the import: the assessment is possible, but less readable. Flagging
  the requirements without text to the Admin is planned
  ([NIS-23](../reference/practices/nis2-compliance.md)).
- The import format is tolerant (separator `;` or `,`, columns "Référence"/"Code"
  and "Contenu"/"Texte", BOM, multi-line fields) to accept an extract from
  ANSSI's document without heavy reprocessing.
- As the ReCyF is a working version, the structure will change: versioning through the
  code keeps a record of each version (git history, changelog).
- The ISO mappings remain indicative: they help a reader who knows
  ISO 27002, without committing either ANSSI or ISO.

## Alternatives considered

- **Embed the full text** — set aside: commercial use restriction incompatible
  with the AGPLv3, and legal risk for any organisation that resells a service based
  on S-Aloha.
- **Ask ANSSI for authorisation** — not adopted at this stage: uncertain delay, and
  the structure is enough for the operation. Remains possible: an authorisation obtained
  would allow the text to be embedded through a new ADR.
- **Download the text automatically from ANSSI's site** — set aside: dependency
  on an unstable publication format (PDF), and the same licence question for the copy.
- **Manual entry of the requirements by each organisation** — set aside: 152 requirements to
  re-enter, with a risk of error on the codes and targets, which are precisely what
  the embedded structure guarantees.

## Addendum — 2026-10-08

**Correction of a fact in the context.** The mappings between the ReCyF requirements and
the **ISO/IEC 27002:2022** controls **come from ANSSI**: it publishes, in open
access, a mapping table between the ReCyF and the ISO/IEC 27001, 27002 and
27005 standards, on its portal [MesServicesCyber](https://messervices.cyber.gouv.fr). The context
above ("these mappings do not come from ANSSI") and the "indicative" mentions
that followed from it are therefore inaccurate.

**The decision does not change**: the repository versions only the **numbers** of the ISO controls,
without their titles (protected by ISO's copyright), and these numbers, taken from
ANSSI's table, fall under the same reuse conditions as the rest of the
framework. The reference documents and the interface now present these numbers
as the **corresponding ISO 27002 controls according to ANSSI's mapping
table**.
