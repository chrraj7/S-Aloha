# 🛰️ Inventory agent

> A small service installed on the workstations that agentless discovery does not query (inbound
> firewall, no WinRM or SSH account): it reads the workstation's inventory and sends it to
> S-Aloha, which stores it in the **staging area** like any discovered asset. It **calls, it does
> not listen**, collects **no user data** and only talks **HTTPS**, on
> the organisation's network (on site or through its VPN). Rules: [CFG-58 to
> CFG-64](practices/service-configuration-management.md#5-règles-de-gestion); decision:
> [ADR-0026](../decisions/adr-0026-nomadic-inventory-agent.md).

<sub>[← Service configuration management](practices/service-configuration-management.md) · [Operations](operations.md) · [Security](security.md) · [Architecture](architecture.md)</sub>

## 1. In short

| | |
|---|---|
| **What for** | Inventorying the workstations (laptops, workstations of a site, closed servers) that the sweep, SNMP, the directory, SSH or WinRM do not fully see |
| **What it sends** | Name, system, type, vendor, model, serial number, network interfaces, installed software, running services ([§ 4](#4-data-collected)) |
| **Where it goes** | To the staging area of its token's perimeter, source “Agent”; matched, flagged as Shadow IT or end of support like the rest; **nothing enters the CMDB** without validation ([CFG-40, CFG-41](practices/service-configuration-management.md#5-règles-de-gestion)) |
| **When** | When the service starts, then at the perimeter's interval: 24 hours by default, from 1 to 168, with a 10% jitter ([CFG-61](practices/service-configuration-management.md#5-règles-de-gestion)) |
| **Platforms** | Windows x64 (service under `LocalService`) and Linux x64 (systemd unit under a dedicated account); standalone single-file executable, no runtime to install |
| **On the S-Aloha side** | A manager creates the enrolment tokens, follows the agents and sets the frequency (Configuration › Discovery, “Inventory agents” tab, [CFG-58 to CFG-62](practices/service-configuration-management.md#5-règles-de-gestion)); the console flags silent agents or agents behind in version |
| **NIS 2 evidence** | The state of discovery (active and silent agents included) is attached to the inventory and maintenance requirements ([NIS-25](practices/nis2-compliance.md#5-règles-de-gestion)) |

## 2. Architecture

```mermaid
flowchart LR
    subgraph Poste["Organisation workstation"]
        direction TB
        SVC["saloha-agent service<br/>(LocalService or saloha-agent account)"]
        COL["Collection<br/>registry, SMBIOS / os-release, DMI,<br/>packages, services, interfaces"]
        CAL["Schedule<br/>interval ± 10%,<br/>retry 5 min → 1 h"]
        ID["Agent identity<br/>machine DPAPI / 0600 file"]
        CFG["agent.json<br/>HTTPS address, token, authority"]
        SVC --> COL
        SVC --> CAL
        SVC --> ID
        SVC --> CFG
    end
    subgraph SA["S-Aloha (organisation's network)"]
        direction TB
        ENR["POST /api/agent/enroll<br/>sae_… token → saa_… identity"]
        REP["POST /api/agent/report<br/>Authorization: Agent id.secret"]
        ME["MatchingEngine<br/>matching, Shadow IT, obsolescence"]
        SAS[("Staging area<br/>source “Agent”")]
        CMDB[("CMDB")]
        GES["Manager<br/>tokens, agents, interval"]
        ENR --> SAS
        REP --> ME --> SAS
        SAS -- "a manager's validation" --> CMDB
        GES -. "creates the token, revokes" .-> ENR
    end
    SVC -- "outbound HTTPS only" --> ENR
    SVC -- "outbound HTTPS only" --> REP
```

The agent is a separate .NET project, `agent/SAloha.Agent` (same language as the API, ADR-0026),
without a reference to the API: it only knows its two routes.

| File | Role |
|---|---|
| `Program.cs` | `run` (service), `once`, `inventory`, `version` commands ([§ 6](#6-installation-and-commands)) |
| `AgentWorker.cs` | Hosted service (Windows service, systemd unit `Type=notify`): one cycle at startup, then at the schedule's pace |
| `AgentRunner.cs` | One cycle: read the configuration, enrol if needed, read the inventory, submit it; decide the next delay |
| `AgentConfig.cs` | Reading and checking of `agent.json` (HTTPS mandatory); erasing the token after enrolment |
| `IdentityStore.cs` | Agent identity: encrypted by DPAPI at machine scope (Windows), file created as 0600 (Linux) |
| `AgentApi.cs` | HTTPS client: enrolment, report, classification of the responses; certificate validated by the system or by the authority provided |
| `Schedule.cs` | Interval within 10%, retries with an increasing delay, delay of a 429 |
| `Inventory/` | Collection: common (`Inventory.cs`: name, interfaces), Linux, Windows, reading of the SMBIOS table (`Smbios.cs`) |
| `agent/README.md` | The README attached to the archives: verify, install, commands |
| `agent/install/` | Installation: `linux/install.sh`, `saloha-agent.service` unit, `saloha-agent.tmpfiles` rule; `windows/install.ps1` |
| `scripts/publier-agent.sh`, `.github/workflows/agent.yml` | Archives, SHA-256 sums and provenance attestation, attached to each release (CFG-64) |

## 3. Flows

### 3.1 Enrolment then first report

```mermaid
sequenceDiagram
    autonumber
    actor G as Manager
    participant UI as S-Aloha (interface)
    participant I as Installation (workstation admin)
    participant A as Agent
    participant API as S-Aloha API
    G->>UI: Creates an enrolment token for the perimeter (duration, uses)
    UI-->>G: sae_… shown only once
    G->>I: Passes on the HTTPS address and the token (deployment)
    I->>A: install.sh / install.ps1: agent.json, service started
    A->>A: Reads the inventory
    A->>API: POST /api/agent/enroll {token, hostname, system, version}
    API-->>A: 201 {agentId, secret saa_…, intervalHours}
    A->>A: Keeps the identity (DPAPI / 0600), erases the token from agent.json
    A->>API: POST /api/agent/report (Authorization: Agent id.secret)
    API->>API: Matching, perimeter's staging area (source “Agent”)
    API-->>A: 200 {intervalHours}
    A->>A: Next submission: interval ± 10%
```

The enrolment token never submits a report; the agent identity only serves to submit
those of one workstation, in one perimeter. Enrolled again in the same perimeter (new token, same
name), the workstation replaces its previous identity, which is revoked, and keeps its staging asset
([CFG-59](practices/service-configuration-management.md#5-règles-de-gestion)).

### 3.2 Cycle and API responses

```mermaid
stateDiagram-v2
    [*] --> Cycle: service starts
    Cycle --> Waiting: 200 — interval ± 10%
    Cycle --> Waiting: network, certificate, 5xx — 5, 10, 20, 40 min, then 1 h
    Cycle --> Waiting: 429 — Retry-After delay (1 min at least)
    Cycle --> Waiting: 400, 413 — interval (the report will not go through as it is)
    Cycle --> Cycle: 401 with a token in agent.json — identity erased, enrolled again
    Cycle --> Waiting: 401 without a token, token refused, invalid configuration — 1 h
    Waiting --> Cycle
```

| Response | What the agent does | Log |
|---|---|---|
| 200 | Next report at the interval returned by the API, within 10% | “Report submitted (n software, n services); next in x h” |
| No network, name not found, certificate refused, timeout, 5xx | Retry in 5 min, then 10, 20, 40, and 1 h after that; reset at the first success. No reading queued: each attempt sends a reading of the moment | Warning with the reason, without content |
| 429 | Waits for the API's `Retry-After` delay (at least one minute): two reports less than 30 minutes apart, or too many refused enrolments from the address | Warning |
| 400, 413 | Waits for the interval: the same report would be refused in the same way | Error with the API's reason |
| 401 on the report | Identity revoked or replaced: it is erased; with a token in the configuration, enrolled again at once; otherwise retry in 1 h | Error: “provide a new token” |
| 401 on enrolment | Token expired, revoked or used up: kept in the configuration, retry in 1 h | Error: “provide a new one” |

### 3.3 Follow-up, revocation, update

- **Follow-up** ([CFG-62](practices/service-configuration-management.md#5-règles-de-gestion)): the “Inventory agents” tab lists the agents of the managed perimeters with their staging asset; the console chases an agent **silent for more than 30 days** or of a **version older than the API's**.
- **Revocation**: by the manager, agent by agent; the next report gets 401 and the agent erases its identity. A revoked token no longer enrols, without affecting the agents already enrolled.
- **Update**: no automatic update (ADR-0026); the organisation deploys the new binary with its own tools (GPO, Intune, package manager, script): replace the file, then restart the service. The identity and the configuration are kept; running the installation script again asks for a new token and enrols the workstation again.

## 4. Data collected

| Report field | Windows | Linux |
|---|---|---|
| `hostname`, `fqdn`, `domain` | Computer name, DNS resolution, domain suffix | `hostname`, DNS resolution |
| `operatingSystem`, `osVersion` | `ProductName` from the registry (“Windows 11” from build 22000), `DisplayVersion` (24H2…) | `PRETTY_NAME` from `/etc/os-release` |
| `kind` | `ProductType` (workstation or server), otherwise the chassis type | DMI chassis type (desktop, laptop… → workstation; server, blade, rack → server) |
| `manufacturer`, `model`, `serialNumber` | The firmware's SMBIOS table (`GetSystemFirmwareTable`), without WMI | `/sys/class/dmi/id` (`sys_vendor`, `product_name`, `product_serial` made readable to the agent's group by the installation) |
| `interfaces` | Active interfaces except loopback: name, MAC, addresses (16 at most, 64 interfaces at most) | same |
| `software` | HKLM “Uninstall” keys (64 and 32 bits), except system components and updates; 5,000 at most | dpkg packages, otherwise rpm, otherwise apk; 5,000 at most |
| `services` | Running services; 300 at most | Running systemd `.service` units; 300 at most |
| `agentVersion` | The agent's version, compared with the API's (CFG-62) | same |

**Never collected**: signed-in account or last user, user profiles and registry keys
(HKCU), files, browsing history, processes, disk contents.
On Linux, the systemd unit forbids the service access to home directories
(`ProtectHome=true`). `saloha-agent inventory` shows the exact report that would be sent,
without sending anything: the organisation checks for itself what goes out.

## 5. Security

| Topic | Measure |
|---|---|
| Transport | **HTTPS only**: an `http://` address is refused at startup, without sending anything. Certificate validated by the system's store; or, if `caFile` is given, by this authority only (chain built on it); a server name that does not match is always refused. No redirect followed |
| Exposure | The agent opens no port. The `/api/agent/…` routes are not exposed outside the organisation's network (decision of 2026-12-05, [operations](operations.md)) |
| Enrolment token (`sae_…`) | Written to `agent.json` by the installation, **erased from the file** as soon as enrolment succeeds; on the S-Aloha side, kept hashed, limited in duration and uses, revocable |
| Agent identity (`saa_…`) | Windows: encrypted by **DPAPI at machine scope**, in `%ProgramData%\S-Aloha\Agent` whose inheritance is cut (Administrators, SYSTEM, LocalService); Linux: `/var/lib/saloha-agent/identity.json`, **created as 0600** in a 0700 folder of the agent's account. It only serves to submit this workstation's reports |
| Service account | Windows: `LocalService`; Linux: `saloha-agent` system account without a shell or home directory, without capabilities, read-only file system except its configuration and identity (`ProtectSystem=strict`), restricted address families |
| Log | Never the token or the secret (the identity is written “agent 42”); failure reasons without request content; journald on Linux, event log (Application, source `saloha-agent`) on Windows |
| Code | No automatic update and no signature provided: binaries published with their SHA-256 sums and a CI provenance attestation ([CFG-64](practices/service-configuration-management.md#5-règles-de-gestion)); the organisation signs if it wishes |

## 6. Installation and commands

**Prerequisites**: an enrolment token (Configuration › Discovery › Inventory agents,
manager of the perimeter) and S-Aloha's HTTPS address reachable from the workstation.

> **Availability**: the agent and its API (CFG-58 to CFG-64) arrived after v1.1.0, and no
> new version taken from `main` is planned (maintainer's decision of 2026-12-07); v1.1.1, a patch release
> taken from v1.1.0, does not contain them. They are on `main`: the API
> in the `edge` images ([operations § Versions and images](operations.md#versions-and-images)),
> the agent to be built from the sources ([§ 8](#8-build-and-tests)). An installation on v1.1.0 or
> v1.1.1 does not have the `/api/agent/…` routes. Ready-to-download archives will come with the next
> release.

**Download and verify** ([CFG-64](practices/service-configuration-management.md#5-règles-de-gestion)):
each [release](https://github.com/chrraj7/S-Aloha/releases) published since CFG-64 carries
`saloha-agent-<version>-linux-x64.tar.gz` (binary, `install.sh`, systemd unit, tmpfiles
rule), `saloha-agent-<version>-win-x64.zip` (`saloha-agent.exe`, `install.ps1`), each
with the licence and a README, and `SHA256SUMS`. Take the agent version equal to that of
S-Aloha: the console flags an older agent (CFG-62).

```bash
sha256sum -c SHA256SUMS --ignore-missing
gh attestation verify saloha-agent-X.Y.Z-linux-x64.tar.gz --repo chrraj7/S-Aloha
```

The provenance attestation proves that the archive comes from this repository, from the
`agent.yml` workflow and from the release's commit; the organisation checks it with the GitHub CLI
(`gh attestation verify`) before deploying. No code signature is provided: an organisation that wants one signs the binary with
its own certificate before deploying.

**Linux x64** (root, in the folder extracted from the archive):

```bash
sudo ./install.sh --server https://saloha.example.org --token sae_… [--ca /path/authority.pem]
journalctl -u saloha-agent -f
```

The script creates the `saloha-agent` account, installs the binary in `/opt/saloha-agent`, writes
`/etc/saloha-agent/agent.json` (0600, owned by the agent's account), installs the serial number's
tmpfiles rule and the systemd unit, then starts the service.

**Windows x64** (PowerShell as administrator, in the folder extracted from the archive):

```powershell
.\install.ps1 -Server https://saloha.example.org -Token sae_... [-CaFile C:\path\authority.pem]
```

The script copies the binary into `%ProgramFiles%\S-Aloha\Agent`, writes the configuration into
`%ProgramData%\S-Aloha\Agent` (restricted ACL), creates the event log source and
the `SAlohaAgent` service (delayed automatic start, `LocalService`, restart on
failure), then starts it.

**Configuration** (`agent.json`):

```json
{
  "server": "https://saloha.example.org",
  "enrollmentToken": "sae_…",
  "caFile": "/etc/saloha-agent/ca.pem"
}
```

| Location | Windows | Linux |
|---|---|---|
| Binary | `%ProgramFiles%\S-Aloha\Agent\saloha-agent.exe` | `/opt/saloha-agent/saloha-agent` |
| Configuration | `%ProgramData%\S-Aloha\Agent\agent.json` | `/etc/saloha-agent/agent.json` |
| Identity | `%ProgramData%\S-Aloha\Agent\identity.dat` (DPAPI) | `/var/lib/saloha-agent/identity.json` (0600) |
| Log | Event Viewer › Application › `saloha-agent` | `journalctl -u saloha-agent` |

`SALOHA_AGENT_CONFIG` and `SALOHA_AGENT_IDENTITY`, or `--config` and `--identity`, replace
these locations.

| Command | Effect |
|---|---|
| `saloha-agent run` | The service (command of the installation scripts) |
| `saloha-agent once` | One cycle, enrolment included, then stops: code 0 if the report is submitted; to check an installation |
| `saloha-agent inventory` | Shows the report that would be sent, without sending anything |
| `saloha-agent version` | The agent's version |

**Uninstall**: Linux — `systemctl disable --now saloha-agent`, then delete
`/opt/saloha-agent`, `/etc/saloha-agent`, `/var/lib/saloha-agent`, the unit and
`/etc/tmpfiles.d/saloha-agent.conf`; Windows — `sc.exe stop SAlohaAgent`,
`sc.exe delete SAlohaAgent`, then delete both folders. Then revoke the agent in
S-Aloha.

## 7. Troubleshooting

| Symptom (log) | Probable cause | What to do |
|---|---|---|
| “The agent only talks HTTPS” | `server` as `http://` | Give S-Aloha's HTTPS address |
| “server certificate refused” | Internal authority unknown to the system, or a name that does not match | Provide the authority (`--ca`, `-CaFile`); check that the address carries the certificate's name |
| “Enrolment token refused” | Token expired, revoked or used up | Create a token and put it in `enrollmentToken` |
| “No agent identity and no enrolment token” | Identity erased (revoked) without a new token | Add a token to the configuration |
| “Agent identity refused” | Agent revoked, or workstation enrolled again elsewhere | A new token if the workstation must stay inventoried |
| “too early according to S-Aloha” | Two reports less than 30 minutes apart (repeated restarts) | Nothing: the agent waits for the indicated delay |
| Serial number missing (Linux) | tmpfiles rule not applied | `systemd-tmpfiles --create /etc/tmpfiles.d/saloha-agent.conf` |
| Agent “silent” in the console | Workstation outside the organisation's network for more than 30 days, or service stopped | Check the service and the VPN; `saloha-agent once` for a test |

## 8. Build and tests

```bash
bash scripts/publier-agent.sh vX.Y.Z publication     # both archives and SHA256SUMS
dotnet publish agent/SAloha.Agent -c Release -r linux-x64 -p:Version=X.Y.Z -o publication/linux   # the binary alone
dotnet test tests/SAloha.Agent.Tests
```

With a runtime identifier, the project is published standalone, as a compressed single file
(about 40 MB, 33 MB as an archive); without one, it builds and is tested like a library.
The version comes from `-p:Version` (that of the release, like the images).

**Distribution** ([CFG-64](practices/service-configuration-management.md#5-règles-de-gestion)):
the [`agent.yml`](../../.github/workflows/agent.yml) workflow is triggered when the maintainer
**publishes a release**: `scripts/publier-agent.sh` builds both archives and
`SHA256SUMS`, `actions/attest-build-provenance` attests the archives, then they are
attached to the release. The workflow neither creates nor publishes any release itself. On a pull
request that touches `agent/`, the script or the workflow, the same build runs, without
publishing anything.

| Tests | What they prove |
|---|---|
| `tests/SAloha.Agent.Tests` (without network or database, in the CI) | Schedule (jitter, increasing delay, 429); configuration (HTTPS only, token erased, file permissions kept); identity as 0600, secret never shown; full cycle against a simulated API (enrolment, report, 401, 413, 400, no network), without a token or secret in the log; certificate validated by the authority provided, never for another name; reading of os-release, packages, services, the SMBIOS table, Windows names; exact contract of the report, without a user field |
| `AgentEndToEndTests` (API tests) | The agent's cycle against the real API: enrolment, workstation in the perimeter's staging area (source “Agent”, serial number, address, software), agent linked to its asset, 429 respected, identity erased after revocation |

## 9. Outside this version

- macOS and ARM (ADR-0026: Windows x64 and Linux x64 first); `.deb`, `.rpm` or MSI packages.
- Any exposure outside the organisation's network (ruled out by the decision of 2026-12-05).
