# 🧭 Resilience and NIS 2

> **Could you rebuild your IT? S-Aloha tells you in one number, and helps you prove it.** This page
> is for whoever carries security or continuity in an entity subject to NIS 2: what S-Aloha brings
> against point 4 of the annex to Implementing Regulation (EU) 2024/2690, “business continuity and
> crisis management”, requirement by requirement, and what it does not. The computations behind it
> are described in [mapping and resilience](mapping-and-resilience.md). The reference page of the
> service continuity management practice (rules prefixed **SCM**) is available in
> [French](https://chrraj7.github.io/S-Aloha/reference/processus/gestion-de-la-continuite-des-services/)
> for now.

<sub>[← Product](product.md) · [Mapping and resilience](mapping-and-resilience.md) · [NIS 2 compliance](practices/nis2-compliance.md) · [Regulatory notifications](practices/regulatory-notifications.md)</sub>

## 1. From the CMDB to rebuilding

At the heart of S-Aloha is the CMDB: it stays accurate with your help, maps your estate from
business services down to infrastructure, and tells you how long each service takes to rebuild.
Everything below is computed from it, **with no language model** and no double entry:

- a service's map gives its **rebuild order** and its **estimated duration**, compared with its
  RTO;
- a **readiness level** per service, from 0 to 5, and an **index** from 0 to 100 show where you
  stand and what is missing to move up;
- recovery and crisis **exercises** are planned over the year, run live and leave their
  measurements;
- the **state of resilience**, frozen at its date, is attached as evidence to your NIS 2
  assessment.

## 2. A ransomware attack, in four steps

**Before: knowing where you stand.** The steering page gives the index, its target, and for each
service what it lacks: an estimated duration beyond the RTO, a missing procedure, a component
never tested. Services are ranked by criticality, with the index gain of their next level.

![Rebuild capability: index, target, services by readiness level](../screenshots/34-capacite-de-reconstruction.png)

**Practising: the year's programme.** Recoveries and crises, what is done, what is late, the
services never exercised. A critical service requires a measured trial; for the others, a tabletop
exercise covers the year. Every finding gets a follow-up.

![Yearly exercise programme: completion, attendance, last recovery of each service](../screenshots/36-programme-annuel.png)

**On the day: conducting the rebuild.** The plan becomes a list of steps, started and finished one
by one; each service is declared recovered by whoever has authority over it; the projected recovery
reads against the RTO; the log keeps the decisions. The same conduct opens from a major incident, as
a real activation.

![Conduct of an operation: steps done, services recovered, projected recovery against the target RTO](../screenshots/35-conduite-d-une-operation.png)

**If S-Aloha itself no longer answers.** S-Aloha lives inside the information system: if it is down
or compromised, live conduct is neither possible nor safe. The rebuild kit is therefore kept
**offline**, printed or on a disconnected medium, and the operation is recorded afterwards.

![Offline rebuild kit: traced production, archive, content to print](../screenshots/38-dossier-hors-ligne.png)

## 3. The regulation, requirement by requirement

The headings summarise the annex to Implementing Regulation (EU) 2024/2690, point 4, in the terms
of its English version. Three levels: **Tooled** (S-Aloha carries the requirement and keeps the
record), **In part** (S-Aloha contributes, the rest is up to the organisation), **Out of scope**.

This table says what the tool **brings**. It does not say that an organisation is compliant:
compliance is assessed, requirement by requirement, in the
[NIS 2 assessment](practices/nis2-compliance.md).

### 3.1. Business continuity and disaster recovery plan (4.1)

| Point | What the text asks | Level | What S-Aloha brings | Rules |
|---|---|---|---|---|
| 4.1.1 | Lay down and maintain a business continuity and disaster recovery plan | In part | The rebuild side of the plan: a sheet per component, the order per service, the offline kit. The plan itself remains a document of the organisation | CAR-15, CAR-16, SCM-42 |
| 4.1.2 | Restore operations according to the plan | Tooled | Live conduct of a recovery: timed steps, recovery declared by whoever has authority over the service, an end on criteria; real activation from a major incident | SCM-12 to SCM-17 |
| 4.1.2 (b) | Roles and responsibilities | In part | Organiser, the person in charge of each step, participants and their attendance, the service owner who declares the recovery | SCM-04, SCM-12, SCM-14 |
| 4.1.2 (c) | Key contacts and communication channels | In part | Owners appear in the offline kit; communication channels are not described | SCM-42 |
| 4.1.2 (d) | Conditions for plan activation and deactivation | In part | Activation and end are traced; their conditions are written in the organisation's plan | SCM-16, SCM-17 |
| 4.1.2 (e) | Order of recovery for operations | Tooled | Order in waves, computed from the CMDB's dependencies | CAR-16, SCM-12 |
| 4.1.2 (f) | Recovery plans for specific operations, including recovery objectives | Tooled | Target RTO and RPO per service; duration estimated along the critical path, compared with the target | CAR-04, CAR-15, CAR-18 |
| 4.1.2 (g) | Required resources, including backups and redundancies | In part | Recovery site of each component; backups and redundancy are not described | CAR-15 |
| 4.1.2 (h) | Restoring and resuming activities from temporary measures | In part | Full or partial recovery declared per service | SCM-14 |
| 4.1.3 | Business impact analysis, from which continuity requirements derive | Out of scope | The business impact analysis is not tooled. Its results are carried: target RTO and RPO, inconsistencies flagged | CAR-04, CAR-13 |
| 4.1.4 | Test, review and update the plans at planned intervals and after significant incidents or changes; incorporate lessons learnt | Tooled | Yearly programme, 12-month coverage, evidence to confirm after a change or a major incident, findings with their follow-up, revised durations, exercise report | SCM-07, SCM-08, SCM-10, SCM-11, SCM-17, SCM-21, SCM-37 |

ENISA's guidance recommends keeping logs of the plan's activation and execution: decisions taken,
steps followed, final recovery time. Conduct produces them with no extra entry (SCM-13, SCM-15,
SCM-17).

### 3.2. Backup and redundancy management (4.2)

| Point | What the text asks | Level | What S-Aloha brings | Rules |
|---|---|---|---|---|
| 4.2.1 | Maintain backup copies and provide redundant resources | Out of scope | Backups are not described in the CMDB, redundancy is not modelled | — |
| 4.2.2 | Backup plans: recovery times, completeness, storage, access controls, restoration, retention | In part | Two aspects only: recovery times against the targets (a) and restoration, through its tests (e) | CAR-15, CAR-17, CAR-18 |
| 4.2.3 | Regular integrity checks on the backup copies | Out of scope | — | — |
| 4.2.4 | At least partial redundancy of systems, assets, personnel and communication channels | Out of scope | Critical components are ranked: they show where redundancy matters most | CAR-14 |
| 4.2.5 | Let backup and redundancy requirements inform the monitoring and adjustment of resources | Out of scope | — | — |
| 4.2.6 | Regularly test the recovery of backup copies, document the results, take corrective action | Tooled | Restore tests per component, reminded after 12 months; a trial writes the tests of the components brought back; measured gaps and follow-ups | CAR-17, SCM-06, SCM-07, SCM-20 |

### 3.3. Crisis management (4.3)

| Point | What the text asks | Level | What S-Aloha brings | Rules |
|---|---|---|---|---|
| 4.3.1 | Put in place a process for crisis management | Out of scope | S-Aloha conducts the rebuild, not the crisis | — |
| 4.3.2 | Roles in a crisis, communication with the competent authorities, security maintained in a crisis | In part | Obligatory communications and their timelines: a security incident opens its notifications, with deadlines computed and reminded. Roles in a crisis and maintaining security remain with the organisation | [DRG-10, DRG-11](practices/regulatory-notifications.md) |
| 4.3.3 | Manage and make use of information received from the CSIRTs and the authorities | Out of scope | — | — |
| 4.3.4 | Test, review and update the crisis management plan | In part | Crisis-type exercises in the register and the programme, findings followed up; the crisis management theme has no computed evidence | SCM-01, SCM-07, SCM-10 |

## 4. ANSSI's guides on remediation

The “Cyberattaques et remédiation” collection of ANSSI, the French cybersecurity agency, deals with
taking back control of a compromised information system. S-Aloha does not tool remediation as a
whole: it tools the **rebuild** and its preparation. The tables below reword what two guides
recommend, with the section and the page where to read it in the French edition; they do not quote
them.

### 4.1. *Piloter la remédiation* (December 2023)

ANSSI publishes an English edition of this guide, *Managing the remediation*; the sections and
pages below are those of the French edition.

| What the guide recommends | Where | Level | What S-Aloha brings | Rules |
|---|---|---|---|---|
| One or more pilots draw up the plan and follow its execution | II.3.a, p. 43 | Tooled | An organiser per operation, an execution plan, steps followed one by one | SCM-02, SCM-12, SCM-13 |
| Action-tracking documents for the teams | II.3.b, p. 44 | Tooled | Every step has its person in charge, its status and its timestamps | SCM-12, SCM-13 |
| A concise format for decision-makers, frequently updated | II.3.b, p. 43 | In part | The conduct board, re-read every 15 seconds, and the log entries of the “Point de situation” kind (situation report); the remediation schedule and its risk tracking are not kept there | SCM-15, SCM-25, SCM-26 |
| Plan the order in which services restart, with the business | I.3.d, p. 29; II.4.e, p. 49 | Tooled | Order in waves computed from the CMDB's dependencies; services ranked by criticality | CAR-16, SCM-12, SCM-36 |
| Validate each step and set decision points before going on | II.4.e, p. 49 | In part | Each step ends Done or Failed, a failed step is retried; the validation tests themselves are not described | SCM-13 |
| Resume an activity after validation by the business | I.3.d, p. 29; II.4.e, p. 52 | Tooled | The recovery of a service is declared by its owner, or by a manager of its perimeter | SCM-14 |
| Define the exit conditions and the service levels expected | II.4.a, p. 46-47 | In part | The operation ends when no step is running and every service is recovered or not recovered; the strategic objectives of the remediation are not modelled | SCM-17 |
| Collect lessons learnt, preferably while still fresh | II.4.d, p. 49 | Tooled | The debrief is required at closure; every finding has its follow-up, including an improvement in the register | SCM-07, SCM-08 |
| Trace the actions taken, in a running log | II.2.a, p. 35 | Tooled | Timestamped and signed log of the operation. The guide says it of containment measures; S-Aloha keeps this log for the rebuild | SCM-15 |
| Carry out the remediation outside the compromised system | II.6.d, p. 67 | Limit | S-Aloha lives inside the information system: the offline kit and after-the-fact entry take over | SCM-18, SCM-42 |
| Provide a procedure for going back to the previous state | II.4.e, p. 52 | Out of scope | — | — |
| Contain, evict, eradicate; understand the attack; select and steer providers | II.2.a to c, II.6, part III | Out of scope | S-Aloha conducts the rebuild, not the investigation nor the response to the attack | — |

### 4.2. *Préparer la remédiation* (January 2026)

Rebuilding takes more than technical sheets. S-Aloha keeps **twenty-seven preparation points**,
whose structure — reference, theme, title — it takes from the French cybersecurity agency ANSSI's
guide *Préparer la remédiation*: each point has its state, its owner, its proof (a published
knowledge article, or a note reserved for managers for a sensitive point) and its yearly review. The
organisation writes its own descriptions; it can add its own points and remove those that do not
concern it (SCM-40, SCM-41).

![Preparation: rate, points to review, state and proof of each point](../screenshots/37-preparation.png)

The twenty-seven points are sub-sections II.c to X.c of the guide, under their titles. Its first
two, on the initial qualification of an incident and the actions already taken (II.a, II.b), are
not taken up: they belong to incident response.

| What the guide recommends | Where | What S-Aloha brings | Rules |
|---|---|---|---|
| Keep a copy of the continuity kit outside the information system | III.c, p. 18 | Offline rebuild kit, as an archive or to print; each production is traced, and reminded beyond an age set by the Admin (90 days by default) | SCM-27, SCM-42 |
| Handle the information of an incident on paper, when that is safest | I.f, p. 10 | Printable conduct sheet and kit; the operation is entered after the fact | SCM-12, SCM-18, SCM-42 |
| Maintain these elements over time | III.c, p. 18 | Each point is reviewed 12 months after being declared ready. The guide sets no period: this one is S-Aloha's choice | SCM-41 |
| Use exercises to find the limits of the plans | X.b, p. 44; III.a, p. 16 | Yearly programme of recovery and crisis exercises, findings followed up | SCM-07, SCM-10 |
| Integrate these elements into continuity and recovery management | I.a, p. 6 | The points are kept within the continuity practice, and their rate shows on the steering page | SCM-30, SCM-41 |

## 5. What S-Aloha does not do

- **The business impact analysis**: recovery objectives are entered, they are not derived.
- **Strategic crisis management**: crisis cell, crisis communication, investigation of an attack.
- **Backups and redundancy**: the CMDB describes neither where a copy is kept, nor how often it is
  taken, nor a standby component. The practice measures their effects, through restore tests and
  the data loss observed.
- **Guaranteeing**: a high index says that the rebuild is prepared, tested and proven, not that a
  disaster will have no consequence. It reads over time, within the organisation, and does not
  compare two organisations.
- **Working when the information system is down**: the offline kit is then authoritative.

## 6. Try it

The [demo mode](operations.md#demo-mode) starts with one command, without Active Directory, and
loads a continuity scenario: an index, a closed exercise, a prepared exercise that you start
yourself, the preparation, the offline kit and the evidence attached to a NIS 2 assessment.

## 7. Sources and attributions

None of these bodies has validated S-Aloha: citing them implies neither recognition nor endorsement
on their part.

| Source | Rights | What this page takes from it |
|---|---|---|
| **European Commission**, Implementing Regulation (EU) 2024/2690 of 17 October 2024, annex, point 4 — <http://data.europa.eu/eli/reg_impl/2024/2690/oj> | Official text of the European Union; only the version published in the Official Journal is authentic | The number and the subject of each requirement, summarised in the terms of the English version |
| **ENISA**, *NIS2 Technical Implementation Guidance*, version 1.0, June 2025 — <https://www.enisa.europa.eu/publications/nis2-technical-implementation-guidance> | © ENISA, 2025; Creative Commons Attribution 4.0 (CC BY 4.0) | The recommendation of an activation and execution log, reworded |
| **ANSSI**, *Préparer la remédiation*, “Cyberattaques et remédiation” collection, version 1.0, January 2026 — <https://cyber.gouv.fr/piloter-la-remediation-dun-incident-cyber> | Licence Ouverte / Open Licence 2.0 (Etalab) | The structure of the preparation points, which the practice embeds, and five recommendations, reworded, with their section and page |
| **ANSSI**, *Cyberattaques et remédiation : piloter la remédiation*, version 1.0, December 2023 — same address | Licence Ouverte / Open Licence 1.0 (Etalab) | Twelve recommendations, reworded, with their section and page; no passage is copied |
