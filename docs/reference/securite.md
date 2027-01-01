# 🛡️ Sécurité

> Le modèle de sécurité tel qu'il est, et ce qui reste à durcir avant une mise en production. Correctifs suivis dans [GitHub Issues](https://github.com/tafarina-project/tafarina/issues) (label `security`).

<sub>[← Documentation](../readme.md) · [Produit](produit.md) · [Règles métier](regles-metier.md) · [Architecture](architecture.md) · [Base de données](base-de-donnees.md) · [Frontend](frontend.md) · [Exploitation](exploitation.md) · [Sécurité](securite.md) · [Glossaire](glossaire.md)</sub>

## Identité et authentification

- Aucune identité locale : **aucun mot de passe ni compte n'est stocké** par Tafarina. Seule la
  **date de dernière connexion** de chaque compte est retenue (ADM-12), effacée après 13 mois
  sans connexion : donnée personnelle minimale, à mentionner au registre des traitements.
  Un utilisateur qui choisit de recevoir ses notifications par courriel (SOC-22) fait retenir
  son adresse, son nom affiché, son rôle et ses groupes AD (relevés à chaque connexion) ;
  revenir à « Aucun » efface ces données.
- Connexion (`POST /api/auth/login`) : recherche de l'utilisateur dans l'AD par le compte
  de service, puis **bind LDAP avec le DN et le mot de passe de l'utilisateur** — c'est
  l'AD qui valide le mot de passe.
- Essais de mot de passe : au-delà de dix **échecs** par minute pour un même identifiant
  (`RateLimit:LoginPerMinute`), `429` jusqu'à la minute suivante, sans interroger l'annuaire.
  Le compte se fait par identifiant, pas par adresse : derrière un reverse proxy, ou à la
  sortie d'un même bureau, beaucoup d'utilisateurs partagent la même. Une connexion réussie ne compte pas. Ce que cette limite ne
  fait pas : elle n'arrête pas des essais répartis sur beaucoup d'identifiants, et des échecs
  volontaires peuvent retarder d'une minute la connexion d'un compte. La politique de
  verrouillage de l'annuaire reste la protection principale.
- Rôle déterminé par l'appartenance (`memberOf`) aux groupes configurés ; aucun groupe ⇒
  connexion refusée.
- Annuaire injoignable (serveur absent, compte de service refusé) : 503 « Annuaire
  injoignable », distinct d'un refus d'identifiants (401) ; l'erreur est journalisée (R6).
- Jeton **JWT HS256** signé avec `Jwt:Key`, vérifié sur l'émetteur, l'**audience**
  (`Jwt:Audience`, S8) et la signature, durée `Jwt:ExpiryHours` (8 h par défaut). Pas de révocation : un jeton
  reste valide jusqu'à expiration, même si l'utilisateur est retiré du groupe AD.
- **Côté navigateur** (S5, [ADR-0018](../decisions/adr-0018-jeton-en-cookie-httponly-et-csp.md)) : le
  jeton vit dans le cookie `tafarina_session`, `HttpOnly` (illisible par un script de la
  page), `SameSite=Strict`, limité à `/api`, `Secure` dès que la requête arrive en HTTPS ;
  déconnexion par `POST /api/auth/logout`. **CSRF** : une modification authentifiée par le
  cookie sans l'en-tête `X-Tafarina: 1` reçoit 403. Les clients d'API (scripts, application mobile) obtiennent le
  jeton sur demande (`returnToken`) et l'envoient en `Authorization: Bearer`.
- **Application mobile** ([Tafarina Mobile](https://github.com/tafarina-project/tafarina-mobile)) : le jeton est gardé dans le stockage
  sécurisé du système (Expo SecureStore : trousseau iOS, Keystore Android), jamais en clair ;
  un 401 efface la session locale et ramène à la connexion. Sans révocation côté serveur, un
  téléphone perdu garde une session valide jusqu'à `Jwt:ExpiryHours`. Hors d'un réseau de
  développement, le mobile vise l'adresse HTTPS de l'interface, jamais le port 8080 de l'API.
- **CSP** servie par nginx : scripts de la seule origine (le script de thème en ligne autorisé
  par son empreinte), styles et polices de la seule origine (ADR-0021), `frame-ancestors 'none'`, `object-src 'none'` ;
  avec `X-Content-Type-Options: nosniff` et `Referrer-Policy: same-origin`.
- Le jeton porte les **groupes AD directs** de l'utilisateur (SOC-10), lus à la connexion :
  un changement d'appartenance prend effet à la connexion suivante. Les noms de groupes
  sont visibles de qui détient le jeton (son titulaire).
- **Jetons d'accès personnels** du [serveur MCP](serveur-mcp.md) (MCP-03, MCP-04) : préfixe
  `sat_`, empreinte SHA-256 seule gardée, routes `GET` seulement, refusés (401) quand le
  serveur MCP est coupé ; contrairement au JWT de session, l'identité est **relue dans
  l'annuaire** au moins toutes les 5 minutes (compte retiré : 401). `GET /api/me/tokens/current`
  est ouverte sans authentification pour que le conteneur `mcp`, sans secret, distingue la
  fonctionnalité coupée (404) d'un jeton refusé (401) ; elle ne rend que le jeton présenté.

## Autorisation

Trois policies imbriquées dans `backend/Program.cs` :

| Policy | Rôles admis |
|---|---|
| `User` | User, Manager, Admin |
| `Manager` | Manager, Admin |
| `Admin` | Admin |

Toute route sauf `/api/auth/login` et les sondes `/health/live` et `/health/ready` (état seul,
sans détail, O1) exige au minimum `User`. Les routes internes des fonctionnalités optionnelles
(`/internal/…`) n'existent que sur le port interne 8081, et exigent le jeton du conteneur
`features` (`Features:Token`, 32 caractères au moins, comparé en temps constant ; policy
`FeatureContainer`) : un jeton d'utilisateur n'y ouvre rien ([OPT-10, OPT-11](fonctionnalites-optionnelles.md#3-contrat-entre-lapi-et-le-conteneur-des-fonctionnalités)). Dans l'autre sens, le conteneur `features` exige le même jeton à chaque appel de l'API, contrôle de santé compris (401 sans lui) ; il tourne sans privilège, n'est publié sur aucun port, et refuse de démarrer avec le jeton d'exemple hors démonstration (S7). Au-delà des policies, le
**rôle effectif par périmètre** (`Core/Perimeters/PerimeterAccess`, [périmètres](perimetres.md))
décide de la visibilité (404 hors de ses périmètres) et des décisions de gestionnaire (403),
dans le socle des pratiques et le module Problèmes. Le frontend masque des
actions selon le rôle, mais **le contrôle fait foi côté API**. La console est composée
côté serveur : un client ne reçoit jamais un bloc non autorisé pour son rôle. Matrice
complète : [`regles-metier.md`](regles-metier.md#1-rôles-et-droits).

**Coffre d'identifiants de la découverte** ([CFG-45](processus/gestion-de-la-configuration.md)) :
communautés SNMP v2c, phrases des utilisateurs SNMP v3 (MD5 et DES refusés, CFG-51), comptes SSH (mot de passe ou clé privée, CFG-52), jetons Proxmox VE et comptes vCenter (CFG-54) et comptes de domaine chiffrés en AES-256-GCM (chiffrement authentifié : une
valeur altérée en base est refusée), clé dérivée de `Discovery:VaultKey`, tenue hors de la
base ; l'API n'en renvoie jamais la valeur, et un échec de scan n'en cite pas. Écriture
réservée à l'Admin, comme le choix de l'hôte qui reçoit un identifiant : une tâche de scan qui
en utilise un est créée par l'Admin, seul à en changer le type, la cible, le port ou
l'identifiant ; le gestionnaire du périmètre la lance et la planifie (CFG-46, depuis le
2026-12-05 ; avant, il pouvait viser un hôte à lui et y recevoir le secret). L'inventaire SSH vérifie la clé de l'hôte avant d'envoyer l'identifiant
(confiance au premier contact ; clé changée refusée jusqu'à acceptation par l'Admin, CFG-53) et
n'exécute que des lectures, sans sudo : un compte sans droits d'administration suffit. Les API
d'hyperviseurs ne sont appelées qu'en HTTPS ; un certificat autosigné est retenu au premier
contact de la même façon (CFG-54) ; des comptes en lecture seule suffisent (PVEAuditor,
Lecture seule de vCenter). Le client de ces API et de WinRM ne suit aucune redirection (une
réponse 3xx fait échouer la collecte), se connecte sans mandataire HTTP et ne lit pas plus de
16 Mio par réponse (`HypervisorApi`). L'inventaire WinRM n'emploie que HTTPS et Negotiate ou NTLM (implémentation
gérée de .NET, `System.Net.Security.UseManagedNtlm`) : un serveur qui réclamerait Basic
n'obtient pas le mot de passe (CFG-57).

**Pièces jointes** ([SOC-25](regles-metier.md#8-notifications)) : liste fermée de types
(bureautique, texte, images matricielles) ; le type servi vient de l'extension, jamais du
navigateur, et la signature du contenu doit lui correspondre ; HTML, SVG, scripts et
exécutables sont refusés. Le nom de fichier est assaini (ni chemin ni caractère de contrôle),
l'objet rangé sous une clé aléatoire. Le téléchargement est toujours une pièce jointe
(`Content-Disposition: attachment`), avec `X-Content-Type-Options: nosniff` et une CSP
`sandbox` : le navigateur n'interprète pas le fichier. Pas d'antivirus intégré : brancher, au
besoin, l'analyse du stockage de l'organisation.

**Messagerie et stockage** ([ADM-60 à ADM-63](administration.md#7-messagerie-et-stockage)) : le mot
de passe SMTP et la clé secrète S3 sont chiffrés par le même coffre, jamais renvoyés par
l'API ni écrits au journal d'audit ; réglage réservé à l'Admin. Le certificat du serveur SMTP
est toujours vérifié ; « Aucun » chiffrement ne convient qu'à un relais du réseau interne.

## Surface exposée

| Port | Service | Contenu |
|---|---|---|
| 80 | `web` (nginx) | Frontend + proxy `/api/` |
| 8080 | `api` | API, exposée directement ; Swagger (`/swagger`) seulement avec `Swagger:Enabled` |
| 8081 | `api` (port interne) | Routes `/internal/…` du conteneur des fonctionnalités optionnelles et sondes, rien d'autre ; **jamais publié** hors du réseau compose ([OPT-11](fonctionnalites-optionnelles.md#3-contrat-entre-lapi-et-le-conteneur-des-fonctionnalités)) |
| — | `db` | Non publié hors du réseau compose |
| sortant | `api` (découverte) | Ping, ports TCP témoins, SNMP (UDP 161) vers les réseaux des tâches de scan, LDAP vers l'annuaire : à ouvrir par le pare-feu vers les seuls réseaux à inventorier ([CFG-46](processus/gestion-de-la-configuration.md)) |
| — | `sompitra` | Stockage S3 des pièces jointes (profil `pieces-jointes`) : non publié hors du réseau compose ; l'API l'atteint sur `sompitra:3900`, requêtes signées ; conteneur sans privilège, système de fichiers en lecture seule sauf les objets ([SOC-25](regles-metier.md#8-notifications)) |
| 80 | `web` → `api`, `/api/agent/…` | Routes de l'agent d'inventaire, **sans session** : enrôlement par jeton (`sae_…`, haché, 401 sans détail, 429 au-delà de 10 refus par minute et par adresse, sauf jeton valable ; sous un nom déjà connu du périmètre, l'identité attend l'accord d'un gestionnaire) puis rapports par l'identité de l'agent (`Authorization: Agent …`, secret haché, 1 Mio au plus) ; elles n'ouvrent que le dépôt d'un inventaire du poste enrôlé au sas d'un périmètre ; de la CMDB, seule l'identification technique d'un CI rapproché est tenue à jour, au nom de l'agent dans le journal d'audit. **Réseau de l'organisation seulement** : ne pas les publier sur Internet ([ADR-0034](../decisions/adr-0034-agent-d-inventaire-en-rust.md), [CFG-58 à CFG-62](processus/gestion-de-la-configuration.md#5-règles-de-gestion)) |
| — | `mcp` | Serveur MCP (profil `mcp`) : non publié ; nginx relaie `/mcp` seul. Ni base, ni secret, ni port interne : il appelle le port public de l'API avec le jeton de l'utilisateur ; origine hors `Cors:AllowedOrigins` : 403, 60 requêtes par minute et par jeton ([MCP-01, MCP-02, MCP-08](serveur-mcp.md#2-règles)) |
| — | `embeddings` | Non publié hors du réseau compose ; reçoit le texte des contenus indexés, qui **ne quitte pas le SI** (modèle exécuté localement, [ADR-0013](../decisions/adr-0013-recherche-hybride-service-embeddings-separe.md)) |

**Logos de l'organisation** ([ORG-05](organisation.md)) : `GET /api/organisation` et
`GET /api/organisation/logo` sont lisibles sans session (page de connexion, application mobile) et
ne rendent que l'identité publique. Un logo n'est accepté que PNG ou WebP, reconnu sur la
signature du fichier (jamais sur son nom ni sur le type annoncé), de 512 Ko et de 32 à 2 048
pixels de côté au plus ; le SVG, qui peut porter du script, est refusé. Il est servi avec son
type fixe et `X-Content-Type-Options: nosniff`, depuis la même origine : la CSP
(`img-src 'self'`) ne change pas.

**Rédaction assistée** (à venir, [F17](redaction-assistee.md)) : elle envoie au modèle de
langage plus de texte que les autres fonctionnalités (descriptions, commentaires publics et
notes de travail, chronologie), toujours pseudonymisé ([OPT-24](fonctionnalites-optionnelles.md#4-connecteur-de-modèle-de-langage)) ; les sources sont lues
dans les périmètres du demandeur, et son brouillon n'est visible que de lui (RED-03, RED-09) ;
un brouillon d'article, qui sera lu par toute l'organisation, ne rétablit ni comptes ni
courriels et signale les noms d'hôte et les notes de travail qu'il reprend (RED-08). Une
organisation qui emploie un modèle hébergé hors du SI l'inscrit à son registre des traitements.

**Agent d'inventaire, côté poste** ([agent d'inventaire § 5](agent-d-inventaire.md#5-sécurité),
CFG-63) : il n'ouvre aucun port et n'appelle que les deux routes `/api/agent/…`, en **HTTPS
seulement** (adresse `http://` refusée ; certificat validé par le système ou par l'autorité
fournie, jamais pour un autre nom). Le jeton d'enrôlement est effacé de sa configuration dès
l'enrôlement ; l'identité d'agent est chiffrée par DPAPI de la machine (Windows) ou gardée dans
un fichier 0600 de son compte (Linux). Il tourne sous `LocalService` ou un compte système
dédié, en lecture seule hors de sa configuration (unité systemd durcie, `ProtectHome=true`) ;
il ne collecte aucune donnée d'utilisateur et son journal ne contient aucun secret. Ses
archives sont jointes aux versions de son propre dépôt,
[tafarina-agents](https://github.com/tafarina-project/tafarina-agents), avec leurs sommes
SHA-256 et une **attestation de provenance** de sa CI
(`gh attestation verify <archive> --repo tafarina-project/tafarina-agents`), sans signature de
code : l'organisation vérifie, signe si elle le souhaite, et déploie par ses outils (CFG-64) ;
les versions de Tafarina ne les portent plus depuis la 1.4.0.

## Points de durcissement avant production

État au 2026-10-06 — constat détaillé :
[`archives/etat-initial-2026-10-06.md`](../archives/etat-initial-2026-10-06.md).

| Point | État actuel | Cible |
|---|---|---|
| Secrets | ✅ `docker-compose.yml` lit le mot de passe PostgreSQL, `Jwt:Key`, `Discovery:VaultKey` et `Ldap:BindPassword` dans l'environnement, vides à défaut (S1, [exploitation § Secrets](exploitation.md#secrets)) ; valeurs **d'exemple** de ces réglages dans `appsettings.json` et `docker-compose.demo.yml` seulement (celle de `BindPassword` dans `appsettings.json`, la démonstration ayant le compte de service de son propre annuaire), du jeton du conteneur `features` (`Features:Token`, `FEATURES_TOKEN`) dans `docker-compose.demo.yml` seulement ; hors développement, l'API **refuse de démarrer** avec elles (le conteneur `features` aussi, avec son jeton d'exemple), avec une clé JWT de moins de 64 caractères ou avec un `BindPassword` vide, qui ferait un bind anonyme (S7), sauf en démonstration (`Security:AllowSampleSecrets`, avertissement au journal) | Secrets Docker ou variables d'environnement injectées, clé JWT aléatoire ≥ 64 caractères, clé du coffre aléatoire ≥ 32 caractères fixée avant le premier identifiant |
| LDAP | ✅ LDAPS (636) pris en charge, avec l'autorité de l'annuaire (`Ldap:CaCertificatePath`) ; validation du certificat et du nom jamais désactivée ([exploitation § LDAPS](exploitation.md#ldaps)). Par défaut `UseSsl: false`, port 389 : mots de passe utilisateurs en clair sur le réseau | `UseSsl: true`, port 636 |
| Transport | ✅ `docker-compose.https.yml` : reverse proxy TLS (Caddy), seuls 80 (redirection) et 443 publiés ([exploitation § HTTPS](exploitation.md#https)). Par défaut, HTTP sur le port 80 | Lancer avec ce fichier |
| CORS | ✅ Aucune origine externe par défaut ; `Cors:AllowedOrigins` les liste, sans cookie (S3) | Laisser vide si le frontend passe par nginx (même origine) |
| Exposition | API publiée sur 8080 ; ✅ Swagger désactivé hors développement (`Swagger:Enabled`) | API joignable seulement via nginx |
| Jeton côté navigateur | ✅ Cookie `HttpOnly`, `SameSite=Strict`, en-tête anti-CSRF, CSP servie par nginx ([ADR-0018](../decisions/adr-0018-jeton-en-cookie-httponly-et-csp.md)) ; non `Secure` en HTTP seul, ni derrière un proxy HTTPS non déclaré (signalé dans Administration › Santé) | HTTPS ([S2](exploitation.md#https)) et [proxy déclaré](exploitation.md#proxy-déclaré) pour un cookie `Secure` |
| Conteneurs | ✅ `api`, `features`, `mcp` et `web` tournent sous l'utilisateur sans privilège de l'image, sans capacité, système de fichiers en lecture seule sauf `/tmp` ([`web`](exploitation.md#démarrage-rapide) garde son port 80) ; l'image de l'interface installe les versions du fichier de verrouillage (`npm ci`), celles que la CI contrôle | Garder ces réglages dans une adaptation du compose ; un fichier monté dans l'API doit être lisible de l'utilisateur 1654 |
| Révocation | Aucune avant expiration | Durée courte et/ou contrôle de l'appartenance AD |
| Tentatives de connexion | ✅ Dix échecs par minute et par identifiant (`RateLimit:LoginPerMinute`), puis `429` ; rien par adresse, partagée derrière un proxy ([§ Identité](#identité-et-authentification)) | Politique de verrouillage de l'annuaire |

**Dépendances** — contrôle : `dotnet list package --vulnerable --include-transitive`
(backend) et `npm audit` (frontend). Corrigé le 2026-10-06 (`8f918a1`) :
`Microsoft.Extensions.Caching.Memory` 8.0.0, tirée par EF Core 8.0.8
([GHSA-qj66-m88j-hmgj](https://github.com/advisories/GHSA-qj66-m88j-hmgj), gravité haute) ;
passage à EF Core et JwtBearer 8.0.31, Npgsql EF 8.0.11. Plus aucune vulnérabilité
relevée sur l'API.

Frontend, corrigé le 2026-10-06 : 16 alertes, dont 2 critiques (tinypool, exécution de code
par pollution de prototype). Passage à Vite 6.4, Vitest 4.1 et react-router 7.18 ; les
dépendances transitives (postcss, esbuild, browserslist, source-map-js) suivent.
`npm audit` : 0 vulnérabilité.

Corrigé le 2026-12-10 : `Microsoft.Bcl.Cryptography` 10.0.2, tirée par `Microsoft.IdentityModel.Tokens`
(JwtBearer), touchée par un déni de service de .NET jusqu'à la 10.0.15
([CVE-2026-128145](https://github.com/advisories/GHSA-jhxf-6qff-p2jg), gravité haute) ; épinglée en 10.0.16 dans
le projet de l'API ([#552](https://github.com/tafarina-project/tafarina/pull/552)). Le même avis vise le runtime .NET jusqu'à
la 10.0.15 : les images suivent la balise `10.0` de `mcr.microsoft.com/dotnet/aspnet`, passée en 10.0.16 le même jour.
Versions touchées et conduite à tenir : [failles corrigées](#failles-corrigées).

Mise à niveau du 2026-12-11 : .NET 11 (11.0.1, maintenu jusqu'en novembre 2028, comme .NET 10) — EF Core, JwtBearer et
`Microsoft.Bcl.Cryptography` 11.0.1, Npgsql EF 11.0.0, Swashbuckle 11.0, MailKit 5.1 — et Node.js 26 (LTS) pour
la construction du frontend, jsdom 31. L'épinglage de `System.Security.Cryptography.Pkcs` est retiré : en
.NET 11 la bibliothèque vient du runtime, donc de l'image `aspnet:11.0`, corrigée avec elle. `dotnet list package
--vulnerable --include-transitive` et `npm audit` : 0 vulnérabilité.

Mise à niveau du 2026-10-16 : .NET 10 (LTS) — EF Core et JwtBearer 10.0.13, Npgsql EF 10.0.3,
Swashbuckle 10.3, Novell LDAP 4.0 — et React 19, Vite 8, Vitest 5. `dotnet list package
--vulnerable --include-transitive` et `npm audit` : 0 vulnérabilité.

Depuis le 2026-11-18, l'audit du frontend passe par
[`scripts/check-audit-npm.py`](../../scripts/check-audit-npm.py) : deux `npm audit`, toutes
dépendances et paquet livré seul (`--omit=dev`). Un avis haut ou critique sur le paquet livré
bloque toujours ; sur l'outillage de build et de test, il bloque sauf **exception datée**,
un avis (GHSA) par exception, inscrite dans le script et donc soumise à l'étiquette
`outillage`. Une exception attend une version corrigée ; échue, elle bloque de nouveau.

Aucune exception en cours. La dernière, GHSA-fc5q-39xc-vjpf (picomatch ≤ 4.0.7, tiré par vite
et vitest), est retirée le 2026-11-24 : l'avis a été retiré par GitHub le 2026-11-18, et le
script la signalait sans objet.

## Failles corrigées

Les failles de Tafarina et celles de ses dépendances qui touchent une version publiée. Seule la branche `main`
reçoit les correctifs ([SECURITY.md](../../SECURITY.md)) ; une version publiée les porte à sa sortie.

| Date | Avis | Composant | Gravité | Versions touchées | Corrigé dans | Pour l'exploitant |
|---|---|---|---|---|---|---|
| 2026-12-18 | [GHSA-7f3m-qw72-jc84](https://github.com/tafarina-project/tafarina/security/advisories/GHSA-7f3m-qw72-jc84), avec #722 ([#730](https://github.com/tafarina-project/tafarina/issues/730)) | Connaissances : un utilisateur tiers pouvait se désigner responsable d'un article, puis confirmer sa revue ou effacer une demande d'archivage à la place du responsable ([KB-03](processus/gestion-des-connaissances.md)) | Moyenne (CVSS 3.1 4,3 : compte authentifié du périmètre, intégrité seule) | v1.0.0 à v1.1.1 | **v1.2.0** ; `main` du 2026-12-18 ([#732](https://github.com/tafarina-project/tafarina/pull/732)) | Passer à la v1.2.0 ; relire dans l'historique les changements de responsable faits par un tiers |
| 2026-12-17 | [GHSA-7f3m-qw72-jc84](https://github.com/tafarina-project/tafarina/security/advisories/GHSA-7f3m-qw72-jc84), avec #730 ([#722](https://github.com/tafarina-project/tafarina/issues/722)) | Configuration : un utilisateur tiers pouvait se désigner propriétaire d'un CI, puis enregistrer la vérification réservée au propriétaire ([CFG-11](processus/gestion-de-la-configuration.md#5-règles-de-gestion)) | Moyenne (CVSS 3.1 4,3 : compte authentifié du périmètre, intégrité seule) | v1.0.0 à v1.1.1 | **v1.2.0** ; `main` du 2026-12-17 ([#727](https://github.com/tafarina-project/tafarina/pull/727)) | Passer à la v1.2.0 ; relire dans l'historique les changements de propriétaire faits par un tiers |
| 2026-12-10 | [CVE-2026-128145](https://github.com/advisories/GHSA-jhxf-6qff-p2jg) (déni de service de .NET) | Dépendance de l'API `Microsoft.Bcl.Cryptography` 10.0.2 (validation des jetons) et runtime .NET 10.0.15 des images | Haute | v1.0.0, v1.1.0 (images publiées) | **v1.1.1** (2026-12-10, corrective tirée de la v1.1.0) ; `main` du même jour ([#552](https://github.com/tafarina-project/tafarina/pull/552)) et images `edge` construites depuis | Passer à la v1.1.1 : `docker compose pull` puis `up -d` ; une installation construite depuis les sources reconstruit ses images |
| 2026-12-05 | [GHSA-56wm-r36c-2wc6](https://github.com/tafarina-project/tafarina/security/advisories/GHSA-56wm-r36c-2wc6) (avis publié le 2026-12-07) | Coffre de la découverte : un gestionnaire de périmètre pouvait faire envoyer un identifiant du coffre vers un hôte qu'il contrôle ([CFG-46](processus/gestion-de-la-configuration.md#5-règles-de-gestion)) | Moyenne | v1.0.0 | v1.1.0 | Passer à la v1.1.0, puis relire la cible des tâches de scan qui utilisent un identifiant du coffre et remplacer le secret de tout identifiant employé par une tâche douteuse |

## Contrôles du dépôt

Réglages du dépôt GitHub public, en place depuis le 2026-10-06 :

| Contrôle | Effet |
|---|---|
| Signalement privé de vulnérabilités | Les failles arrivent hors des issues publiques ([SECURITY.md](../../SECURITY.md)) |
| Secret scanning + push protection | Un push contenant un secret reconnu est refusé |
| Dependabot (alertes, correctifs, versions) | Alerte et PR de correctif dès qu'un avis touche une dépendance ; mises à jour hebdomadaires groupées (npm, NuGet, Docker, Docker Compose, Actions) ; une mise à jour mineure ou corrective se fusionne d'elle-même, CI au vert, une majeure reste à la main : le type est celui que Dependabot écrit pour chaque dépendance dans ses commits, et une PR retouchée par quelqu'un d'autre, un type absent ou inconnu restent aussi à la main ([`dependabot.yml`](../../.github/workflows/dependabot.yml), décision détaillée dans le résumé de l'exécution) ; « Suivi Dependabot » ([`dependabot-suivi.yml`](../../.github/workflows/dependabot-suivi.yml), toutes les 6 h) supprime ensuite sa branche et lance la CI de `main`, que la fusion par le jeton du workflow ne déclenche pas |
| CodeQL ([`codeql.yml`](../../.github/workflows/codeql.yml)) | Analyse statique des workflows, du C# (compilé pour l'analyse : sans construction, moins de 85 % des types et des appels étaient résolus) et du JavaScript sur chaque pull request (fork compris), chaque poussée de `main` et chaque semaine ; une PR sans résultat CodeQL ne peut pas être fusionnée |
| CI ([architecture § Intégration continue](architecture.md#intégration-continue)) | Tests, build, audit des dépendances, santé de la doc |
| Preuve et garde-fous | Une PR prouve son changement par un test qui échoue sans lui ; elle ne peut ni retirer ni désactiver de test, ni modifier l'outillage de vérification sans l'accord du mainteneur ; sa classe de risque est calculée d'après ses chemins |
| Revue des dépendances et des workflows | Dépendance ajoutée vulnérable (haute, critique) ou sous licence incompatible refusée ; workflows analysés par actionlint et zizmor |
| Filet après fusion | CI de `main` rouge → issue `main-rouge` avec la commande d'annulation |
| Règles de `main` | Ni suppression ni push forcé ; toute modification passe par une pull request, CI au vert (DCO et Recette compris) et historique linéaire. Aucune dérogation, administrateur compris |
| Actions | Seules les actions publiées par GitHub ; jeton en lecture seule ; workflows de la première contribution d'un contributeur externe soumis à approbation |

Première analyse CodeQL : une alerte, `cs/log-forging` (gravité moyenne). L'identifiant
saisi à la connexion était journalisé tel quel en cas d'échec LDAP : des sauts de ligne
permettaient d'insérer de fausses lignes dans le journal. Ils sont retirés avant
journalisation (`backend/Core/Auth/LdapService.cs`).

Non disponibles sans GitHub Advanced Security : détection des secrets hors fournisseurs
connus et vérification de validité des secrets détectés.
