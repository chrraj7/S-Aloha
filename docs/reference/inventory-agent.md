# 🛰️ Agent d'inventaire

> Petit service installé sur les postes que la découverte sans agent n'interroge pas (pare-feu
> entrant, pas de compte WinRM ou SSH) : il relève l'inventaire du poste et l'envoie à
> S-Aloha, qui le range au **sas de staging** comme tout actif découvert. Il **appelle, il
> n'écoute pas**, ne collecte **aucune donnée d'utilisateur** et ne parle qu'en **HTTPS**, sur
> le réseau de l'organisation (sur site ou par son VPN). Règles : [CFG-58 à
> CFG-64](practices/service-configuration-management.md#5-règles-de-gestion) ; décision :
> [ADR-0026](../decisions/adr-0026-nomadic-inventory-agent.md).

<sub>[← Gestion de la configuration](practices/service-configuration-management.md) · [Exploitation](operations.md) · [Sécurité](security.md) · [Architecture](architecture.md)</sub>

## 1. En bref

| | |
|---|---|
| **Pour quoi** | Inventorier les postes (portables, postes d'un site, serveurs fermés) que le balayage, SNMP, l'annuaire, SSH ou WinRM ne voient pas en entier |
| **Ce qu'il envoie** | Nom, système, type, constructeur, modèle, numéro de série, interfaces réseau, logiciels installés, services démarrés ([§ 4](#4-données-collectées)) |
| **Où ça va** | Au sas du périmètre de son jeton, source « Agent » ; rapproché, signalé en Shadow IT ou en fin de support comme le reste ; **rien n'entre dans la CMDB** sans validation ([CFG-40, CFG-41](practices/service-configuration-management.md#5-règles-de-gestion)) |
| **Quand** | Au démarrage du service, puis à l'intervalle du périmètre : 24 heures par défaut, de 1 à 168, avec un aléa de 10 % ([CFG-61](practices/service-configuration-management.md#5-règles-de-gestion)) |
| **Plateformes** | Windows x64 (service sous `LocalService`) et Linux x64 (unité systemd sous un compte dédié) ; exécutable autonome en fichier unique, sans runtime à installer |
| **Côté S-Aloha** | Un gestionnaire crée les jetons d'enrôlement, suit les agents et règle la fréquence (Configuration › Découverte, onglet « Agents d'inventaire », [CFG-58 à CFG-62](practices/service-configuration-management.md#5-règles-de-gestion)) ; la console signale les agents silencieux ou en retard de version |
| **Preuve NIS 2** | L'état de la découverte (agents actifs et silencieux compris) se joint aux exigences de recensement et de maintien en condition ([NIS-25](practices/nis2-compliance.md#5-règles-de-gestion)) |

## 2. Architecture

```mermaid
flowchart LR
    subgraph Poste["Poste de l'organisation"]
        direction TB
        SVC["Service saloha-agent<br/>(LocalService ou compte saloha-agent)"]
        COL["Collecte<br/>registre, SMBIOS / os-release, DMI,<br/>paquets, services, interfaces"]
        CAL["Calendrier<br/>intervalle ± 10 %,<br/>nouvel essai 5 min → 1 h"]
        ID["Identité d'agent<br/>DPAPI machine / fichier 0600"]
        CFG["agent.json<br/>adresse HTTPS, jeton, autorité"]
        SVC --> COL
        SVC --> CAL
        SVC --> ID
        SVC --> CFG
    end
    subgraph SA["S-Aloha (réseau de l'organisation)"]
        direction TB
        ENR["POST /api/agent/enroll<br/>jeton sae_… → identité saa_…"]
        REP["POST /api/agent/report<br/>Authorization: Agent id.secret"]
        ME["MatchingEngine<br/>rapprochement, Shadow IT, obsolescence"]
        SAS[("Sas de staging<br/>source « Agent »")]
        CMDB[("CMDB")]
        GES["Gestionnaire<br/>jetons, agents, intervalle"]
        ENR --> SAS
        REP --> ME --> SAS
        SAS -- "validation d'un gestionnaire" --> CMDB
        GES -. "crée le jeton, révoque" .-> ENR
    end
    SVC -- "HTTPS sortant seulement" --> ENR
    SVC -- "HTTPS sortant seulement" --> REP
```

L'agent est un projet .NET à part, `agent/SAloha.Agent` (même langage que l'API, ADR-0026),
sans référence à l'API : il n'en connaît que les deux routes.

| Fichier | Rôle |
|---|---|
| `Program.cs` | Commandes `run` (service), `once`, `inventory`, `version` ([§ 6](#6-installation-et-commandes)) |
| `AgentWorker.cs` | Service hébergé (service Windows, unité systemd `Type=notify`) : un cycle au démarrage, puis au rythme du calendrier |
| `AgentRunner.cs` | Un cycle : lire la configuration, s'enrôler s'il le faut, relever l'inventaire, le déposer ; décider du délai suivant |
| `AgentConfig.cs` | Lecture et contrôle de `agent.json` (HTTPS obligatoire) ; effacement du jeton après l'enrôlement |
| `IdentityStore.cs` | Identité d'agent : chiffrée par DPAPI à la portée de la machine (Windows), fichier créé en 0600 (Linux) |
| `AgentApi.cs` | Client HTTPS : enrôlement, rapport, classement des réponses ; certificat validé par le système ou par l'autorité fournie |
| `Schedule.cs` | Intervalle à 10 % près, nouvelles tentatives à délai croissant, délai d'un 429 |
| `Inventory/` | Collecte : commune (`Inventory.cs` : nom, interfaces), Linux, Windows, lecture de la table SMBIOS (`Smbios.cs`) |
| `agent/README.md` | Le README joint aux archives : vérifier, installer, commandes |
| `agent/install/` | Installation : `linux/install.sh`, unité `saloha-agent.service`, règle `saloha-agent.tmpfiles` ; `windows/install.ps1` |
| `scripts/publier-agent.sh`, `.github/workflows/agent.yml` | Archives, sommes SHA-256 et attestation de provenance, jointes à chaque release (CFG-64) |

## 3. Flux

### 3.1 Enrôlement puis premier rapport

```mermaid
sequenceDiagram
    autonumber
    actor G as Gestionnaire
    participant UI as S-Aloha (interface)
    participant I as Installation (admin du poste)
    participant A as Agent
    participant API as API S-Aloha
    G->>UI: Crée un jeton d'enrôlement pour le périmètre (durée, usages)
    UI-->>G: sae_… affiché une seule fois
    G->>I: Transmet l'adresse HTTPS et le jeton (déploiement)
    I->>A: install.sh / install.ps1 : agent.json, service démarré
    A->>A: Relève l'inventaire
    A->>API: POST /api/agent/enroll {token, hostname, système, version}
    API-->>A: 201 {agentId, secret saa_…, intervalHours}
    A->>A: Garde l'identité (DPAPI / 0600), efface le jeton de agent.json
    A->>API: POST /api/agent/report (Authorization: Agent id.secret)
    API->>API: Rapprochement, sas du périmètre (source « Agent »)
    API-->>A: 200 {intervalHours}
    A->>A: Prochain envoi : intervalle ± 10 %
```

Le jeton d'enrôlement ne dépose jamais de rapport ; l'identité d'agent ne sert qu'à déposer
ceux d'un poste, dans un périmètre. Réenrôlé dans le même périmètre (nouveau jeton, même
nom), le poste remplace son identité précédente, révoquée, et garde son actif du sas
([CFG-59](practices/service-configuration-management.md#5-règles-de-gestion)).

### 3.2 Cycle et réponses de l'API

```mermaid
stateDiagram-v2
    [*] --> Cycle: démarrage du service
    Cycle --> Attente: 200 — intervalle ± 10 %
    Cycle --> Attente: réseau, certificat, 5xx — 5, 10, 20, 40 min, puis 1 h
    Cycle --> Attente: 429 — délai Retry-After (1 min au moins)
    Cycle --> Attente: 400, 413 — intervalle (le rapport ne passera pas tel quel)
    Cycle --> Cycle: 401 avec un jeton dans agent.json — identité effacée, réenrôlement
    Cycle --> Attente: 401 sans jeton, jeton refusé, configuration invalide — 1 h
    Attente --> Cycle
```

| Réponse | Ce que fait l'agent | Journal |
|---|---|---|
| 200 | Prochain rapport à l'intervalle rendu par l'API, à 10 % près | « Rapport déposé (n logiciels, n services) ; prochain dans x h » |
| Réseau absent, nom introuvable, certificat refusé, délai dépassé, 5xx | Nouvel essai dans 5 min, puis 10, 20, 40, et 1 h ensuite ; remis à zéro au premier succès. Aucun relevé mis en file : chaque essai envoie un relevé du moment | Avertissement avec le motif, sans contenu |
| 429 | Attend le délai `Retry-After` de l'API (au moins une minute) : deux rapports à moins de 30 minutes, ou trop d'enrôlements refusés depuis l'adresse | Avertissement |
| 400, 413 | Attend l'intervalle : le même rapport serait refusé de même | Erreur avec le motif de l'API |
| 401 au rapport | Identité révoquée ou remplacée : elle est effacée ; avec un jeton dans la configuration, réenrôlement immédiat ; sinon nouvel essai dans 1 h | Erreur : « fournir un nouveau jeton » |
| 401 à l'enrôlement | Jeton expiré, révoqué ou épuisé : gardé dans la configuration, nouvel essai dans 1 h | Erreur : « en fournir un nouveau » |

### 3.3 Suivi, révocation, mise à jour

- **Suivi** ([CFG-62](practices/service-configuration-management.md#5-règles-de-gestion)) : l'onglet « Agents d'inventaire » liste les agents des périmètres gérés avec leur actif du sas ; la console relance un agent **silencieux depuis plus de 30 jours** ou d'une **version antérieure à celle de l'API**.
- **Révocation** : par le gestionnaire, agent par agent ; le rapport suivant reçoit 401 et l'agent efface son identité. Un jeton révoqué n'enrôle plus, sans toucher aux agents déjà enrôlés.
- **Mise à jour** : pas de mise à jour automatique (ADR-0026) ; l'organisation déploie le nouveau binaire par ses outils (GPO, Intune, gestionnaire de paquets, script) : remplacer le fichier, puis redémarrer le service. L'identité et la configuration sont gardées ; relancer le script d'installation demande un nouveau jeton et réenrôle le poste.

## 4. Données collectées

| Champ du rapport | Windows | Linux |
|---|---|---|
| `hostname`, `fqdn`, `domain` | Nom de l'ordinateur, résolution DNS, suffixe du domaine | `hostname`, résolution DNS |
| `operatingSystem`, `osVersion` | `ProductName` du registre (« Windows 11 » à partir du build 22000), `DisplayVersion` (24H2…) | `PRETTY_NAME` d'`/etc/os-release` |
| `kind` | `ProductType` (poste de travail ou serveur), sinon le type de châssis | Type de châssis DMI (bureau, portable… → poste de travail ; serveur, lame, baie → serveur) |
| `manufacturer`, `model`, `serialNumber` | Table SMBIOS du micrologiciel (`GetSystemFirmwareTable`), sans WMI | `/sys/class/dmi/id` (`sys_vendor`, `product_name`, `product_serial` rendu lisible au groupe de l'agent par l'installation) |
| `interfaces` | Interfaces actives hors boucle locale : nom, MAC, adresses (16 au plus, 64 interfaces au plus) | idem |
| `software` | Clés « Uninstall » de HKLM (64 et 32 bits), hors composants système et mises à jour ; 5 000 au plus | Paquets dpkg, sinon rpm, sinon apk ; 5 000 au plus |
| `services` | Services démarrés ; 300 au plus | Unités systemd `.service` en cours ; 300 au plus |
| `agentVersion` | Version de l'agent, comparée à celle de l'API (CFG-62) | idem |

**Jamais collecté** : compte connecté ou dernier utilisateur, profils et clés de registre
d'utilisateur (HKCU), fichiers, historique de navigation, processus, contenu des disques.
Sous Linux, l'unité systemd interdit au service l'accès aux répertoires personnels
(`ProtectHome=true`). `saloha-agent inventory` affiche le rapport exact qui serait envoyé,
sans rien envoyer : l'organisation vérifie elle-même ce qui part.

## 5. Sécurité

| Sujet | Mesure |
|---|---|
| Transport | **HTTPS seulement** : une adresse `http://` est refusée au démarrage, sans rien envoyer. Certificat validé par le magasin du système ; ou, si `caFile` est donné, par cette seule autorité (chaîne construite sur elle) ; un nom de serveur qui ne correspond pas est toujours refusé. Pas de redirection suivie |
| Exposition | L'agent n'ouvre aucun port. Les routes `/api/agent/…` ne s'exposent pas hors du réseau de l'organisation (décision du 2026-12-05, [exploitation](operations.md)) |
| Jeton d'enrôlement (`sae_…`) | Écrit dans `agent.json` par l'installation, **effacé du fichier** dès l'enrôlement réussi ; côté S-Aloha, gardé haché, à durée et usages limités, révocable |
| Identité d'agent (`saa_…`) | Windows : chiffrée par **DPAPI à la portée de la machine**, dans `%ProgramData%\S-Aloha\Agent` dont l'héritage est coupé (Administrateurs, SYSTEM, LocalService) ; Linux : `/var/lib/saloha-agent/identity.json`, **créé en 0600** dans un dossier 0700 du compte de l'agent. Elle ne sert qu'à déposer les rapports de ce poste |
| Compte du service | Windows : `LocalService` ; Linux : compte système `saloha-agent` sans shell ni répertoire personnel, sans capacité, système de fichiers en lecture seule sauf sa configuration et son identité (`ProtectSystem=strict`), familles d'adresses restreintes |
| Journal | Jamais le jeton ni le secret (l'identité s'écrit « agent 42 ») ; motifs d'échec sans contenu de requête ; journald sous Linux, journal des événements (Application, source `saloha-agent`) sous Windows |
| Code | Pas de mise à jour automatique ni de signature fournie : binaires publiés avec leurs sommes SHA-256 et une attestation de provenance de la CI ([CFG-64](practices/service-configuration-management.md#5-règles-de-gestion)) ; l'organisation signe si elle le souhaite |

## 6. Installation et commandes

**Prérequis** : un jeton d'enrôlement (Configuration › Découverte › Agents d'inventaire,
gestionnaire du périmètre) et l'adresse HTTPS de S-Aloha joignable depuis le poste.

> **Disponibilité** : l'agent et son API (CFG-58 à CFG-64) sont arrivés après la v1.1.0, et aucune
> nouvelle version tirée de `main` n'est prévue (décision du mainteneur du 2026-12-07) ; la v1.1.1, corrective
> tirée de la v1.1.0, ne les contient pas. Ils sont sur `main` : l'API
> dans les images `edge` ([exploitation § Versions et images](operations.md#versions-et-images)),
> l'agent à construire depuis les sources ([§ 8](#8-construction-et-tests)). Une installation en v1.1.0 ou
> v1.1.1 n'a pas les routes `/api/agent/…`. Les archives prêtes à télécharger viendront avec la prochaine
> release.

**Télécharger et vérifier** ([CFG-64](practices/service-configuration-management.md#5-règles-de-gestion)) :
chaque [release](https://github.com/chrraj7/S-Aloha/releases) publiée depuis CFG-64 porte
`saloha-agent-<version>-linux-x64.tar.gz` (binaire, `install.sh`, unité systemd, règle
tmpfiles), `saloha-agent-<version>-win-x64.zip` (`saloha-agent.exe`, `install.ps1`), chacun
avec la licence et un README, et `SHA256SUMS`. Prendre la version de l'agent égale à celle de
S-Aloha : la console signale un agent plus ancien (CFG-62).

```bash
sha256sum -c SHA256SUMS --ignore-missing
gh attestation verify saloha-agent-X.Y.Z-linux-x64.tar.gz --repo chrraj7/S-Aloha
```

L'attestation de provenance prouve que l'archive sort de ce dépôt, du workflow
`agent.yml` et du commit de la release ; l'organisation la vérifie avec la CLI GitHub
(`gh attestation verify`) avant de déployer. Aucune signature de code n'est fournie : une organisation qui en veut une signe le binaire avec
son propre certificat avant de déployer.

**Linux x64** (root, dans le dossier extrait de l'archive) :

```bash
sudo ./install.sh --server https://saloha.exemple.org --token sae_… [--ca /chemin/autorite.pem]
journalctl -u saloha-agent -f
```

Le script crée le compte `saloha-agent`, installe le binaire dans `/opt/saloha-agent`, écrit
`/etc/saloha-agent/agent.json` (0600, au compte de l'agent), installe la règle tmpfiles du
numéro de série et l'unité systemd, puis démarre le service.

**Windows x64** (PowerShell en administrateur, dans le dossier extrait de l'archive) :

```powershell
.\install.ps1 -Server https://saloha.exemple.org -Token sae_... [-CaFile C:\chemin\autorite.pem]
```

Le script copie le binaire dans `%ProgramFiles%\S-Aloha\Agent`, écrit la configuration dans
`%ProgramData%\S-Aloha\Agent` (ACL restreinte), crée la source du journal des événements et
le service `SAlohaAgent` (démarrage automatique différé, `LocalService`, redémarrage sur
échec), puis le démarre.

**Configuration** (`agent.json`) :

```json
{
  "server": "https://saloha.exemple.org",
  "enrollmentToken": "sae_…",
  "caFile": "/etc/saloha-agent/ca.pem"
}
```

| Emplacement | Windows | Linux |
|---|---|---|
| Binaire | `%ProgramFiles%\S-Aloha\Agent\saloha-agent.exe` | `/opt/saloha-agent/saloha-agent` |
| Configuration | `%ProgramData%\S-Aloha\Agent\agent.json` | `/etc/saloha-agent/agent.json` |
| Identité | `%ProgramData%\S-Aloha\Agent\identity.dat` (DPAPI) | `/var/lib/saloha-agent/identity.json` (0600) |
| Journal | Observateur d'événements › Application › `saloha-agent` | `journalctl -u saloha-agent` |

`SALOHA_AGENT_CONFIG` et `SALOHA_AGENT_IDENTITY`, ou `--config` et `--identity`, remplacent
ces emplacements.

| Commande | Effet |
|---|---|
| `saloha-agent run` | Le service (commande des scripts d'installation) |
| `saloha-agent once` | Un cycle, enrôlement compris, puis s'arrête : code 0 si le rapport est déposé ; pour vérifier une installation |
| `saloha-agent inventory` | Affiche le rapport qui serait envoyé, sans rien envoyer |
| `saloha-agent version` | Version de l'agent |

**Désinstaller** : Linux — `systemctl disable --now saloha-agent`, puis supprimer
`/opt/saloha-agent`, `/etc/saloha-agent`, `/var/lib/saloha-agent`, l'unité et
`/etc/tmpfiles.d/saloha-agent.conf` ; Windows — `sc.exe stop SAlohaAgent`,
`sc.exe delete SAlohaAgent`, puis supprimer les deux dossiers. Révoquer ensuite l'agent dans
S-Aloha.

## 7. Dépannage

| Symptôme (journal) | Cause probable | Que faire |
|---|---|---|
| « L'agent ne parle qu'en HTTPS » | `server` en `http://` | Donner l'adresse HTTPS de S-Aloha |
| « certificat du serveur refusé » | Autorité interne inconnue du système, ou nom qui ne correspond pas | Fournir l'autorité (`--ca`, `-CaFile`) ; vérifier que l'adresse porte le nom du certificat |
| « Jeton d'enrôlement refusé » | Jeton expiré, révoqué ou épuisé | Créer un jeton et le mettre dans `enrollmentToken` |
| « Ni identité d'agent ni jeton » | Identité effacée (révoquée) sans nouveau jeton | Ajouter un jeton à la configuration |
| « Identité d'agent refusée » | Agent révoqué, ou poste réenrôlé ailleurs | Nouveau jeton si le poste doit rester inventorié |
| « trop tôt selon S-Aloha » | Deux rapports à moins de 30 minutes (redémarrages répétés) | Rien : l'agent attend le délai indiqué |
| Numéro de série absent (Linux) | Règle tmpfiles non appliquée | `systemd-tmpfiles --create /etc/tmpfiles.d/saloha-agent.conf` |
| Agent « silencieux » dans la console | Poste hors du réseau de l'organisation depuis plus de 30 jours, ou service arrêté | Vérifier le service et le VPN ; `saloha-agent once` pour un essai |

## 8. Construction et tests

```bash
bash scripts/publier-agent.sh vX.Y.Z publication     # les deux archives et SHA256SUMS
dotnet publish agent/SAloha.Agent -c Release -r linux-x64 -p:Version=X.Y.Z -o publication/linux   # le binaire seul
dotnet test tests/SAloha.Agent.Tests
```

Avec un identifiant d'exécution, le projet est publié autonome, en fichier unique compressé
(environ 40 Mo, 33 Mo en archive) ; sans, il se construit et se teste comme une bibliothèque.
La version vient de `-p:Version` (celle de la release, comme les images).

**Distribution** ([CFG-64](practices/service-configuration-management.md#5-règles-de-gestion)) :
le workflow [`agent.yml`](../../.github/workflows/agent.yml) se déclenche quand le mainteneur
**publie une release** : `scripts/publier-agent.sh` construit les deux archives et
`SHA256SUMS`, `actions/attest-build-provenance` atteste les archives, puis elles sont
jointes à la release. Le workflow ne crée ni ne publie aucune release lui-même. Sur une pull
request qui touche `agent/`, le script ou le workflow, la même construction tourne, sans rien
publier.

| Tests | Ce qu'ils prouvent |
|---|---|
| `tests/SAloha.Agent.Tests` (sans réseau ni base, dans la CI) | Calendrier (aléa, délai croissant, 429) ; configuration (HTTPS seulement, jeton effacé, droits du fichier gardés) ; identité en 0600, secret jamais affiché ; cycle complet contre une API simulée (enrôlement, rapport, 401, 413, 400, réseau absent), sans jeton ni secret au journal ; certificat validé par l'autorité fournie, jamais pour un autre nom ; lecture d'os-release, des paquets, des services, de la table SMBIOS, des noms Windows ; contrat exact du rapport, sans champ d'utilisateur |
| `AgentEndToEndTests` (tests de l'API) | Le cycle de l'agent contre la vraie API : enrôlement, poste au sas du périmètre (source « Agent », numéro de série, adresse, logiciels), agent relié à son actif, 429 respecté, identité effacée après révocation |

## 9. Hors de cette version

- macOS et ARM (ADR-0026 : Windows x64 et Linux x64 d'abord) ; paquets `.deb`, `.rpm` ou MSI.
- Toute exposition hors du réseau de l'organisation (écartée par la décision du 2026-12-05).
