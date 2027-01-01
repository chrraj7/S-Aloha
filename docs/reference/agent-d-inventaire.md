# 🛰️ Agent d'inventaire

> Petit service installé sur les postes que la découverte sans agent n'interroge pas (pare-feu
> entrant, pas de compte WinRM ou SSH) : il relève l'inventaire du poste et l'envoie à
> Tafarina, qui le range au **sas de staging** comme tout actif découvert. Il **appelle, il
> n'écoute pas**, ne collecte **aucune donnée d'utilisateur** et ne parle qu'en **HTTPS**, sur
> le réseau de l'organisation (sur site ou par son VPN). Règles : [CFG-58 à
> CFG-64](processus/gestion-de-la-configuration.md#5-règles-de-gestion) ; décision :
> [ADR-0034](../decisions/adr-0034-agent-d-inventaire-en-rust.md).

<sub>[← Gestion de la configuration](processus/gestion-de-la-configuration.md) · [Exploitation](exploitation.md) · [Sécurité](securite.md) · [Architecture](architecture.md)</sub>

## 1. En bref

| | |
|---|---|
| **Pour quoi** | Inventorier les postes (portables, postes d'un site, serveurs fermés) que le balayage, SNMP, l'annuaire, SSH ou WinRM ne voient pas en entier |
| **Ce qu'il envoie** | Nom, système, type, constructeur, modèle, numéro de série, interfaces réseau, logiciels installés, services démarrés ([§ 4](#4-données-collectées)) |
| **Où ça va** | Au sas du périmètre de son jeton, source « Agent » ; rapproché, signalé en Shadow IT ou en fin de support comme le reste ; **aucun CI n'est créé** sans validation, un CI rapproché voit son identification technique tenue à jour ([CFG-40, CFG-41](processus/gestion-de-la-configuration.md#5-règles-de-gestion)) |
| **Quand** | Au démarrage du service, puis à l'intervalle du périmètre : 24 heures par défaut, de 1 à 168, avec un aléa de 10 % ([CFG-61](processus/gestion-de-la-configuration.md#5-règles-de-gestion)) |
| **Plateformes** | Windows x64 (service sous `LocalService`) et Linux x64 (unité systemd sous un compte dédié) ; exécutable autonome de 3,3 Mo, écrit en Rust, sans runtime à installer |
| **Empreinte** | Sous Linux, 2,3 Mo de mémoire en attente et 8,4 Mo au plus haut d'un relevé, contre 96 et 73 Mo pour l'agent 1.4.0 en C# : la raison du passage à Rust ([mesures](https://github.com/tafarina-project/tafarina-agents/blob/main/docs/agent-d-inventaire.md#pourquoi-rust), [ADR-0034](../decisions/adr-0034-agent-d-inventaire-en-rust.md)) |
| **Côté Tafarina** | Un gestionnaire crée les jetons d'enrôlement, suit les agents et règle la fréquence (Configuration › Découverte, onglet « Agents d'inventaire », [CFG-58 à CFG-62](processus/gestion-de-la-configuration.md#5-règles-de-gestion)) ; la console signale les agents silencieux ou en retard de version |
| **Preuve NIS 2** | L'état de la découverte (agents actifs et silencieux compris) se joint aux exigences de recensement et de maintien en condition ([NIS-25](processus/conformite-nis2.md#5-règles-de-gestion)) |

## 2. Architecture

```mermaid
flowchart LR
    subgraph Poste["Poste de l'organisation"]
        direction TB
        SVC["Service tafarina-agent<br/>(LocalService ou compte tafarina-agent)"]
        COL["Collecte<br/>registre, SMBIOS / os-release, DMI,<br/>paquets, services, interfaces"]
        CAL["Calendrier<br/>intervalle ± 10 %,<br/>nouvel essai 5 min → 1 h"]
        ID["Identité d'agent<br/>DPAPI machine / fichier 0600"]
        CFG["agent.json<br/>adresse HTTPS, jeton, autorité"]
        SVC --> COL
        SVC --> CAL
        SVC --> ID
        SVC --> CFG
    end
    subgraph SA["Tafarina (réseau de l'organisation)"]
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

L'agent est développé dans son propre dépôt, [tafarina-agents](https://github.com/tafarina-project/tafarina-agents) : son code, ses
installateurs, ses tests et ses archives y vivent. Il ne connaît de l'API que deux routes,
celles de l'enrôlement et du rapport.

## 3. Flux

### 3.1 Enrôlement puis premier rapport

```mermaid
sequenceDiagram
    autonumber
    actor G as Gestionnaire
    participant UI as Tafarina (interface)
    participant I as Installation (admin du poste)
    participant A as Agent
    participant API as API Tafarina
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
([CFG-59](processus/gestion-de-la-configuration.md#5-règles-de-gestion)).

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

- **Suivi** ([CFG-62](processus/gestion-de-la-configuration.md#5-règles-de-gestion)) : l'onglet « Agents d'inventaire » liste les agents des périmètres gérés avec leur actif du sas ; sa colonne « Suivi » donne la date d'enrôlement, la date et l'auteur d'un accord, la date et la cause d'une révocation (par un gestionnaire, ou remplacé par un réenrôlement), pour relire les révocations et rapprocher un agent remplacé de celui qui l'a remplacé ; la console relance un agent **silencieux depuis plus de 30 jours**, d'une **version antérieure à celle de l'API**, ou **en attente d'accord**.
- **Accord** ([CFG-59](processus/gestion-de-la-configuration.md#5-règles-de-gestion)) : un poste qui s'enrôle sous un nom déjà connu du périmètre (un agent en place, ou le titre d'un CI d'équipement) attend l'accord d'un gestionnaire ; d'ici là, ses rapports sont différés (429 avec `Retry-After`) et l'agent en place reste actif. Dans la liste des agents, le gestionnaire l'accorde ou le refuse, après confirmation ; « Accorder les N agents en attente » accorde tout un déploiement, par lots de 500 ; plusieurs identités en attente sous un même nom court d'un périmètre n'en font pas partie et s'accordent une à une, l'écran le dit (accordées ensemble, seule la dernière enrôlée resterait active). Accordée, l'identité remplace l'agent en place sous ce nom, révoqué ; refusée, elle est révoquée.
- **Révocation** : par le gestionnaire, agent par agent ; le rapport suivant reçoit 401 et l'agent efface son identité. Un jeton révoqué n'enrôle plus, sans toucher aux agents déjà enrôlés.
- **Mise à jour** : pas de mise à jour automatique (ADR-0034) ; l'organisation déploie le nouveau binaire par ses outils (GPO, Intune, gestionnaire de paquets, script) : remplacer le fichier, puis redémarrer le service. L'identité et la configuration sont gardées ; relancer le script d'installation demande un nouveau jeton et réenrôle le poste.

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
(`ProtectHome=true`). `tafarina-agent inventory` affiche le rapport exact qui serait envoyé,
sans rien envoyer : l'organisation vérifie elle-même ce qui part.

## 5. Sécurité

| Sujet | Mesure |
|---|---|
| Transport | **HTTPS seulement** : une adresse `http://` est refusée au démarrage, sans rien envoyer. Certificat validé par le magasin du système ; ou, si `caFile` est donné, par cette seule autorité (chaîne construite sur elle) ; un nom de serveur qui ne correspond pas est toujours refusé. Pas de redirection suivie |
| Exposition | L'agent n'ouvre aucun port. Les routes `/api/agent/…` ne s'exposent pas hors du réseau de l'organisation (décision du 2026-12-05, [exploitation](exploitation.md)) |
| Jeton d'enrôlement (`sae_…`) | Écrit dans `agent.json` par l'installation, **effacé du fichier** dès l'enrôlement réussi ; côté Tafarina, gardé haché, à durée et usages limités, révocable |
| Identité d'agent (`saa_…`) | Windows : chiffrée par **DPAPI à la portée de la machine**, dans `%ProgramData%\Tafarina\Agent` dont l'héritage est coupé (Administrateurs, SYSTEM, LocalService) ; Linux : `/var/lib/tafarina-agent/identity.json`, **créé en 0600** dans un dossier 0700 du compte de l'agent. Elle ne sert qu'à déposer les rapports de ce poste |
| Rapprochement | Le rapport ne décrit que le poste enrôlé ; rapproché d'un CI dont le titre n'est ni le nom complet ni le nom court du poste (même numéro de série ou même adresse MAC), il met l'actif **En conflit** sans toucher au CI, et un gestionnaire tranche ([CFG-60](processus/gestion-de-la-configuration.md#5-règles-de-gestion)) |
| Compte du service | Windows : `LocalService` ; Linux : compte système `tafarina-agent` sans shell ni répertoire personnel, sans capacité, système de fichiers en lecture seule sauf sa configuration et son identité (`ProtectSystem=strict`), familles d'adresses restreintes |
| Journal | Jamais le jeton ni le secret (l'identité s'écrit « agent 42 ») ; motifs d'échec sans contenu de requête ; journald sous Linux, journal des événements (Application, source `tafarina-agent`) sous Windows |
| Code | Pas de mise à jour automatique ni de signature fournie : binaires publiés avec leurs sommes SHA-256 et une attestation de provenance de la CI ([CFG-64](processus/gestion-de-la-configuration.md#5-règles-de-gestion)) ; l'organisation signe si elle le souhaite |

## 6. Installation et commandes

L'installation sous Windows et sous Linux, les commandes de l'agent, son dépannage, sa
construction et la vérification de ses archives sont décrits dans le dépôt de l'agent :
[README](https://github.com/tafarina-project/tafarina-agents#readme) et [documentation](https://github.com/tafarina-project/tafarina-agents/blob/main/docs/agent-d-inventaire.md). Les
archives y sont jointes à ses versions.

Les versions de Tafarina jusqu'à la 1.3.0 portent encore les archives de l'agent parmi
leurs fichiers.

## 7. Hors de cette version


- macOS et ARM (ADR-0034 : Windows x64 et Linux x64 d'abord) ; paquets `.deb`, `.rpm` ou MSI.
- Toute exposition hors du réseau de l'organisation (écartée par la décision du 2026-12-05).
