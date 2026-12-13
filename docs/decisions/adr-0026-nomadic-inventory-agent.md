# ADR-0026 — Nomadic inventory agent: self-contained .NET executable, outbound HTTPS report to the staging area, enrolment by perimeter token

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-11-24
- **Status**: accepted on 2026-12-05, on the organisation's network only (see the maintainer's decision)
- **Decision-maker**: Leipa

## Context

S-Aloha's discovery is **agentless**: the API fetches the information through
the directory, the IP sweep, SNMP, SSH, WinRM and the hypervisors
([configuration management § 4.2](../reference/practices/service-configuration-management.md#42-discovery-and-staging-area)).
It therefore only sees what can be reached from the network where the API runs. **Nomadic
workstations** — laptops working from home, travelling, at a site without a permanent link —
escape the inventory, although they are often the most exposed. Phase 4 of workstream
F13 ([action plan](../action-plan.md#découverte-automatique-et-cmdb-augmentée-f13)) plans
for them a **light agent** that sends its inventory, and leaves its form, its
language, the signing of the binary, the enrolment and the reporting frequency to be decided.

Constraints:

- nothing must enter the CMDB without going through the staging area (CFG-40, CFG-41);
- a nomadic workstation cannot be reached: it is the one that calls, when it has a network;
- a secret that circulates on hundreds of workstations will end up leaking: it must only open
  the submission of a report, in a single perimeter;
- the project has neither a budget nor a code signing certificate; it already has a CI that publishes
  images.

## Decision

1. **A self-contained .NET executable** (`agent/SAloha.Agent`, published as a single file, with no
   runtime to install) for Windows x64 and Linux x64, installed as a **service** (Windows
   service, systemd unit) under an unprivileged account. Same language as the API: the
   reading of the inventory takes up the logic of the SSH and WinRM collectors, contributors
   have no other toolchain to learn.
2. **It collects the workstation's inventory and nothing else**: what SSH and
   WinRM already give (name, system, vendor, model, serial number, interfaces, installed
   software, services). No user data: no logged-in account, no files, no
   browsing.
3. **It calls, it does not listen**: a report over outbound HTTPS to the API, when the
   service starts then every 24 hours by default, with jitter; the report arrives in the staging area
   as a discovered asset with the source "Agent" and follows the same reconciliation.
4. **Enrolment in two steps**: a manager creates an **enrolment token** for a
   perimeter (lifetime, number of uses, revocable); the agent exchanges it once for its own
   **agent identity** (identifier and secret), which is used only to submit its
   reports and is revoked on its own. The enrolment token never submits a report.
5. **Distribution without a paid certificate**: the binaries are published with each version,
   with their SHA-256 sums and a **provenance attestation** from the CI (verifiable proof
   that they come from this repository and this commit). An organisation that wants an Authenticode
   signature signs with its own certificate before deploying through its tools (GPO,
   Intune, package manager). No automatic update: the organisation deploys
   the versions; the API flags the agents that are behind.

The specification is in [configuration management](../reference/practices/service-configuration-management.md#5-business-rules)
(CFG-58 to CFG-64); the NIS 2 evidence fed by the discovery in
[NIS 2 compliance](../reference/practices/nis2-compliance.md#5-business-rules) (NIS-25).

## Consequences

- Nomadic workstations enter the staging area like the other assets; shadow IT and
  obsolescence (CFG-42, CFG-47) cover them.
- To receive the reports outside the internal network, the operator publishes **only the
  agent's routes** (`/api/agent/…`: enrolment and report, distinct from the management routes) on its exposed entry point, or requires
  the VPN: the operations documentation gives both set-ups.
- A .NET project, its tests and the publication of binaries are added to the CI: a tooling
  change (`outillage` label, set by the maintainer).
- Without an Authenticode signature, Windows SmartScreen warns when the binary is run manually;
  a deployment through the organisation's tools is not affected.

## Alternatives considered

- **Agent in Go** — smaller binary, but a second language in the repository for a single
  component; set aside.
- **Existing agents** (osquery, GLPI agent) whose reports the API would read — set aside: one more
  dependency to install and follow, and formats that are not those of the staging area.
- **Perimeter token used for each report** — set aside: a leak would expose the whole
  perimeter until revocation, which would cut off all the agents at once.
- **Code signing certificate** — postponed: annual cost, and the targeted organisations
  deploy through their own tools, which can sign.
- **The API querying the workstations through the VPN** — this is already possible through WinRM and SSH when
  the workstation is connected; the agent covers precisely the case where it is not.

## Points submitted to the maintainer

Proposed here, to be confirmed with the specification: .NET language (point 1); no user
data (point 2); 24 hours by default, adjustable from 1 to 168 per perimeter
(point 3); exposure of the agent's routes only or VPN, at the operator's choice
(consequences); provenance attestation rather than a paid certificate, and no automatic
update (point 5); Windows x64 and Linux x64 platforms first (macOS and ARM
later).

## Maintainer's decision — 2026-12-05

**Accepted, on the organisation's network only.** Confirmed: .NET language (point 1),
no user data (point 2), 24 hours by default, adjustable from 1 to 168 per
perimeter (point 3), no automatic update, binaries published with their SHA-256 sums
and a provenance attestation (point 5), Windows x64 and Linux x64 first.

**Set aside**:

- **No exposure outside the network**: neither the agent's routes published on the Internet, nor a
  set-up described to do so. The agent reports when the workstation is on the organisation's
  network, on site or through its VPN. It serves the workstations that the agentless
  discovery does not query (inbound firewall, no WinRM or SSH account); a workstation that
  never comes back to the network is not inventoried. The consequence "agent's routes or
  VPN" above no longer applies.
- **No code signing**: neither a purchased certificate nor a third-party signing service.
  The organisation that wants an Authenticode signature signs with its own certificate before
  deploying.
