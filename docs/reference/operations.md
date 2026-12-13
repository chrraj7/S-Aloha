# ⚙️ Exploitation

> Installer, configurer, mettre à jour.

<sub>[← Documentation](../readme.md) · [Produit](product.md) · [Règles métier](business-rules.md) · [Architecture](architecture.md) · [Base de données](database.md) · [Frontend](frontend.md) · [Exploitation](operations.md) · [Sécurité](security.md) · [Glossaire](glossary.md)</sub>

## Démarrage rapide

```bash
# 1. Adapter la configuration AD dans docker-compose.yml (service api, section environment)
# 2. Fournir les secrets, hors du dépôt (§ Secrets ci-dessous)
# 3. Lancer
docker compose --env-file /etc/s-aloha/secrets.env up -d --build
# 4. Ouvrir http://localhost  (API + Swagger : http://localhost:8080/swagger)
```

### Secrets

`docker-compose.yml` ne contient **aucun secret** (S1) : le mot de passe PostgreSQL, la clé
JWT, la clé du coffre et le mot de passe du compte de service de l'annuaire y sont lus dans
l'environnement, et valent une chaîne vide à défaut.

| Variable | Sert à | Sans elle |
|---|---|---|
| `POSTGRES_PASSWORD` | mot de passe de la base (service `db`) et de la chaîne de connexion de l'API | PostgreSQL refuse de démarrer |
| `JWT_KEY` | `Jwt__Key`, 64 caractères au moins | l'API refuse de démarrer (S7) |
| `LDAP_BIND_PASSWORD` | `Ldap__BindPassword`, mot de passe du compte de service de l'annuaire (`Ldap__BindUser`) | l'API refuse de démarrer (S7) : un bind sans mot de passe serait anonyme |
| `DISCOVERY_VAULT_KEY` | `Discovery__VaultKey`, 32 caractères au moins, à fixer avant le premier identifiant puis à ne plus changer | l'API démarre, mais le coffre refuse d'enregistrer un identifiant, un mot de passe SMTP ou une clé S3 (« Coffre d'identifiants non configuré ») |
| `FEATURES_TOKEN` | `Features__Token` de l'API et du conteneur `features`, le même des deux côtés, 32 caractères au moins ; seulement avec le profil `fonctionnalites` ([§ Fonctionnalités optionnelles](#fonctionnalités-optionnelles)) | le conteneur refuse tout appel : tri assisté et CMDB assistée indisponibles |

Les fournir par un fichier d'environnement **hors du dépôt**, lisible du seul exploitant
(`--env-file`), ou par les variables du shell qui lance `docker compose` :

```bash
install -d -m 700 /etc/s-aloha
install -m 600 /dev/null /etc/s-aloha/secrets.env
{
  echo "POSTGRES_PASSWORD=$(openssl rand -hex 24)"
  echo "JWT_KEY=$(openssl rand -hex 48)"
  echo "DISCOVERY_VAULT_KEY=$(openssl rand -hex 32)"
} >> /etc/s-aloha/secrets.env
```

Y ajouter `LDAP_BIND_PASSWORD=…`, le mot de passe du compte de service créé dans l'annuaire :
celui-là ne se génère pas ici.

Le mot de passe entre dans une chaîne de connexion : ni `;` ni guillemet (la sortie
hexadécimale d'`openssl rand -hex` convient). Une installation existante garde son mot de
passe de base : PostgreSQL ne le lit qu'à la création du volume `pgdata`.

Projet compose `s-aloha`, quatre services, plus trois facultatifs (`garage`, `features`, `mcp`) :

| Service | Image / build | Port exposé | Rôle |
|---|---|---|---|
| `db` | `pgvector/pgvector:0.8.7-pg16` | — | Base `saloha` (PostgreSQL 16 et extension `vector`, [ADR-0022](../decisions/adr-0022-pgvector-similarity-in-postgresql.md)), volume persistant `pgdata`, healthcheck `pg_isready` |
| `api` | `backend/Dockerfile` (SDK .NET 11 → runtime ASP.NET 11, `SAloha.Api.dll`) | 8080 | API REST + Swagger ; démarre quand `db` est sain ; healthcheck sur `/health/ready` ([§ Santé](#santé-et-version)) |
| `web` | `frontend/Dockerfile` (node → nginx) | 80 | Build React ; proxifie `/api/` vers `api:8080` (`frontend/nginx.conf`) ; répond 404 sur `/internal/…` (OPT-11) |
| `embeddings` | `ollama/ollama:0.40.20` | — (réseau interne) | Modèle `bge-m3` pour la recherche hybride ; volume `ollama` ; plafond mémoire 3 Go ; facultatif ([§ Recherche](#recherche)) |
| `garage` | `dxflrs/garage:v2.6.0` | — (réseau interne) | Stockage objet S3 des pièces jointes ; démarré seulement avec le profil `pieces-jointes` ; configuration `garage/garage.toml`, volumes `garage-meta` et `garage-data` ([§ Pièces jointes et courriels](#pièces-jointes-et-courriels)) |
| `mcp` | `features/SAloha.Mcp/Dockerfile` (SDK .NET 11 → runtime ASP.NET 11, `SAloha.Mcp.dll`) | — (réseau interne) | Serveur MCP en lecture seule ; démarré seulement avec le profil `mcp` ; nginx y relaie `/mcp`, il appelle le port public de l'API `api:8080` ; ni base, ni secret ; healthcheck sur `/health`, sans jeton ([§ Fonctionnalités optionnelles](#fonctionnalités-optionnelles)) |
| `features` | `features/SAloha.Features/Dockerfile` (SDK .NET 11 → runtime ASP.NET 11, `SAloha.Features.dll`) | — (réseau interne) | Fonctionnalités optionnelles hors de l'API (tri assisté des tickets, CMDB assistée) ; démarré seulement avec le profil `fonctionnalites` ; atteint l'API sur son port interne `api:8081`, jamais publié ; healthcheck sur `/health`, avec le jeton ([§ Fonctionnalités optionnelles](#fonctionnalités-optionnelles)) |

Les `.dockerignore` de `backend/`, `frontend/` et `features/SAloha.Features/` limitent le contexte de construction aux
sources : ni `bin/`, `obj/` ni `node_modules/`, `dist/` du poste n'entrent dans les images,
qui restaurent et construisent tout elles-mêmes.

## Mode démonstration

Pour essayer S-Aloha **sans Active Directory** ([ADR-0009](../decisions/adr-0009-public-demo-mode.md)) :

```bash
docker compose -f docker-compose.yml -f docker-compose.demo.yml up -d           # images publiées
docker compose -f docker-compose.yml -f docker-compose.demo.yml up -d --build   # depuis les sources
```

Le mode démonstration est public : `docker-compose.demo.yml` porte la clé JWT, la clé du
coffre et le mot de passe de base d'exemple (absents de `docker-compose.yml`, S1), et le déclare (`Security__AllowSampleSecrets: "true"`, avertissement au journal de l'API). Hors
démonstration, l'API refuse de démarrer avec ces valeurs (S7).

`docker-compose.demo.yml` ajoute le service `annuaire`, un contrôleur de domaine Samba AD
construit depuis `demo/annuaire/` (domaine `SALOHA.LAN`, base `DC=saloha,DC=lan`), et y
branche l'API. Au premier démarrage, l'annuaire crée les trois groupes S-Aloha, le compte
de service `svc-saloha` et un compte par rôle :

| Compte | Mot de passe | Groupe | Rôle |
|---|---|---|---|
| `demo.admin` | `Demo-Admin-2026` | `GRP-SALOHA-ADMINS` | Admin |
| `demo.manager` | `Demo-Manager-2026` | `GRP-SALOHA-MANAGERS` | Manager |
| `demo.user` | `Demo-User-2026` | `GRP-SALOHA-USERS` | User |

- Premier démarrage : environ une minute, le temps de provisionner le domaine ; l'API
  attend que l'annuaire soit prêt.
- **Données d'exemple** : le service ponctuel `donnees` charge, par l'API, un jeu fictif
  et relié (`demo/donnees/charger.py`) : cinq services et quatre SLA (dont un en
  brouillon), neuf CI et leurs relations, sept incidents dans tous les statuts dont un
  majeur, quatre problèmes (erreur connue avec analyse 5 Pourquoi et actions RACI dont une
  en retard, analyse Ishikawa en cours, problème clos), quatre changements (réussi,
  planifié, évalué, standard tiré d'un modèle du catalogue), trois demandes, quatre articles publiés, trois
  améliorations. Depuis le 2026-12-11, il charge aussi ce que la présentation met en avant :
  la **résilience** (cibles RTO et RPO de trois services, deux CI de type Données et leurs
  relations, neuf fiches de reconstruction, quatre tests de restauration dont un échoué et un
  de plus de 12 mois), une **auto-évaluation NIS 2** renseignée aux trois cinquièmes, un
  **incident de sécurité** et sa **déclaration réglementaire** à l'ANSSI, à déclarer, et deux
  **projets** (Scrum avec un sprint, Kanban). Il ne fait rien si des problèmes existent déjà. Toutes les dates de
  création sont celles du chargement : les MTTR du reporting valent donc 0 sur une pile
  neuve.
- **Tri assisté des tickets** : en démonstration, le conteneur `features` démarre d'office
  (Docker Compose 2.24 ou plus, pour lever son profil) et le chargeur active le tri dès que le
  conteneur répond. Il charge aussi le jeu d'essai du tri (`demo/donnees/tri-assiste.json`) :
  32 incidents résolus, avec catégorie, service et groupe, qui servent de voisins, puis une
  panne probable de quatre incidents ouverts sur l'accès distant. Le bandeau « Panne
  probable » et la notification des gestionnaires se voient donc dès le premier démarrage, et
  l'encadré « Suggestions » à la saisie d'un incident. Sans le conteneur, le tri reste coupé.
  La CMDB assistée et le serveur MCP restent coupés.
- L'annuaire est conservé dans le volume `annuaire` ; `docker compose … down -v` repart
  d'un domaine neuf.
- Le conteneur de l'annuaire est **privilégié**, les mots de passe sont **publics** et le
  LDAP n'est pas chiffré : **jamais en production**.

## Versions et images

Les versions suivent le [versionnage sémantique](https://semver.org/lang/fr/) (`vMAJEUR.MINEUR.CORRECTIF`).
La première version publiée est la **v1.0.0**, stable (2026-11-24), la suivante la **v1.1.0**
(correctif de sécurité CFG-46, contenu des pages revu), puis la **v1.1.1**, corrective (2026-12-10,
CVE-2026-128145 : une dépendance de l'API et le runtime .NET), tirée de la v1.1.0 sur la branche `pub/1.1` ; les préversions 0.1.0 et
0.2.0 ont été retirées le 2026-10-23, leurs images le 2026-10-24. Les images sont publiées sur
le registre GitHub par `scripts/publier-images.sh` :

- **`edge`** — l'état de `main`, à chaque fusion, une fois la CI verte (job *Images edge*
  de `.github/workflows/ci.yml`) : version affichée `0.0.0-edge`, commit dans Administration ›
  Santé et dans l'étiquette `org.opencontainers.image.revision` ; pour essayer ce qui
  arrive (`S_ALOHA_VERSION=edge`) ;
- **`vX.Y.Z` et `latest`** — à chaque tag `vX.Y.Z` poussé par le mainteneur
  (`.github/workflows/publication.yml` ; trois nombres, sans suffixe ; la création des tags
  `v*` est réservée aux administrateurs du dépôt) ; `latest`, la plus haute version publiée,
  est le **défaut des fichiers compose** depuis la v1.0.0 : une corrective d'une série plus
  ancienne publie son tag sans faire reculer `latest`.

L'**agent d'inventaire**, installé sur les postes et non dans le compose, est publié autrement :
à la publication de chaque release, `.github/workflows/agent.yml` y joint ses archives
Windows x64 et Linux x64, `SHA256SUMS` et une attestation de provenance (CFG-64 ;
téléchargement, vérification et installation : [agent d'inventaire](inventory-agent.md#6-installation-et-commandes)).

| Image | Contenu |
|---|---|
| `ghcr.io/chrraj7/s-aloha-api` | API ASP.NET Core |
| `ghcr.io/chrraj7/s-aloha-web` | Interface servie par nginx |
| `ghcr.io/chrraj7/s-aloha-annuaire-demo` | Annuaire Samba AD du mode démonstration |
| `ghcr.io/chrraj7/s-aloha-mcp` | Serveur MCP en lecture seule, hors de l'API ; port 8080 sur le réseau du compose seulement, relayé par nginx sur `/mcp`, utilisateur sans privilège ([serveur MCP](mcp-server.md)) |
| `ghcr.io/chrraj7/s-aloha-features` | Conteneur des fonctionnalités optionnelles (tri assisté des tickets, CMDB assistée), hors de l'API ; port 8080 sur le réseau du compose seulement, utilisateur sans privilège ([fonctionnalités optionnelles](optional-features.md#7-exploitation)) |

Les fichiers compose référencent ces images : `docker compose up -d` les télécharge (`latest`),
`docker compose pull` les met à jour, `--build` les construit depuis les sources. Pour figer
une version : `S_ALOHA_VERSION=v1.1.1 docker compose up -d`. Notes de version :
[releases](https://github.com/chrraj7/S-Aloha/releases).

## Configuration

La configuration par défaut est dans `backend/appsettings.json`. Les **variables
d'environnement** du compose ont priorité (séparateur `__`) : `Ldap__Host`, `Jwt__Key`,
`ConnectionStrings__Default`…

| Clé | Défaut | Rôle |
|---|---|---|
| `ConnectionStrings:Default` | `Host=db;Database=saloha;Username=saloha;…` | Connexion PostgreSQL ; le compose y place `POSTGRES_PASSWORD` ([§ Secrets](#secrets)) |
| `Database:MigrateOnStartup` | `true` | Migrations appliquées au démarrage de l'API ; `false` : confiées à une étape de déploiement (`--migrate`), et l'API refuse de démarrer s'il en reste ([§ Évolutions de schéma](#évolutions-de-schéma)) |
| `Ldap:Host`, `Ldap:Port`, `Ldap:UseSsl` | `dc01.mondomaine.local`, `389`, `false` | Contrôleur de domaine |
| `Ldap:BaseDn` | `DC=mondomaine,DC=local` | Racine de recherche |
| `Ldap:BindUser`, `Ldap:BindPassword` | `CN=svc-saloha,OU=Services,…` (mot de passe vide dans le compose : `LDAP_BIND_PASSWORD`, [§ Secrets](#secrets)) | Compte de service (lecture seule suffit) ; hors développement, un mot de passe vide ou d'exemple empêche le démarrage (S7) |
| `Ldap:UserFilter` | `(&(objectClass=user)(sAMAccountName={0}))` | Recherche de l'utilisateur à la connexion |
| `Ldap:TimeoutSeconds` | `5` | Délai maximal de connexion à l'annuaire et de chaque opération ; au-delà, « Annuaire injoignable » (503) |
| `Ldap:CaCertificatePath` | vide | Fichier PEM de l'autorité qui a émis le certificat du contrôleur de domaine (LDAPS) ; vide : magasin de certificats du système. Voir [LDAPS](#ldaps) |
| `Ldap:Groups:Admin` / `Manager` / `User` | `GRP-SALOHA-ADMINS` / `-MANAGERS` / `-USERS` | Mapping groupe AD → rôle |
| `Jwt:Key` | valeur d'exemple (vide dans le compose : `JWT_KEY`, [§ Secrets](#secrets)) | Clé de signature HS256 — **à changer** : hors développement, la valeur d'exemple ou une clé de moins de 64 caractères empêche le démarrage (S7) |
| `Jwt:Issuer` | `S-Aloha` | Émetteur du jeton |
| `Jwt:Audience` | `S-Aloha` (l'émetteur si vide) | Audience du jeton, émise et vérifiée (S8) |
| `Cors:AllowedOrigins` | vide | Origines externes admises par le CORS de l'API, sans cookie (S3), ex. `Cors__AllowedOrigins__0=https://portail.mondomaine.local` (une barre oblique finale est retirée, #239) ; vide : aucune requête d'une autre origine — le frontend fourni passe par nginx, même origine |
| `Security:AllowSampleSecrets` | `false` | Hors développement, l'API refuse de démarrer avec les valeurs d'exemple (`Jwt:Key`, `Discovery:VaultKey`, `BindPassword`, mot de passe de base), une clé JWT de moins de 64 caractères ou un `BindPassword` vide (S7) ; `true` seulement en démonstration |
| `Jwt:ExpiryHours` | `8` | Durée de validité du jeton |
| `Embeddings:Url` | vide (`http://embeddings:11434` dans le compose) | Service d'embeddings ; vide : recherche lexicale seule |
| `Embeddings:Model` | `bge-m3` | Modèle d'embeddings |
| `Features:Url` | vide | Adresse du conteneur `features` des fonctionnalités optionnelles (vide dans le compose : `FEATURES_URL`, `http://features:8080` avec le profil `fonctionnalites`) ; vide : tri assisté et CMDB assistée indisponibles, et la page Santé ne cherche pas le conteneur ([fonctionnalités optionnelles](optional-features.md), OPT-01) |
| `Features:Token` | vide | Jeton du conteneur `features`, le même des deux côtés, 32 caractères au moins (OPT-10) ; fourni hors du dépôt, comme les autres secrets (`FEATURES_TOKEN`, [§ Secrets](#secrets)) ; hors développement, le jeton d'exemple de la démonstration empêche le démarrage de l'API et du conteneur (S7) |
| `Features:InternalPort` | `8081` | Port interne des routes `/internal/…` (OPT-11) ; l'image l'ouvre par `ASPNETCORE_HTTP_PORTS=8080;8081` ; à ne jamais publier ; `0` : routes internes désactivées |
| `Features:EventRetentionDays` | `7` | Conservation du fil d'événements des fonctionnalités optionnelles ; purge quotidienne (OPT-12) |
| `Features:LanguageModelCallRetentionDays` | `90` | Conservation des traces des appels au modèle de langage ; purge quotidienne (OPT-27) |
| `AssistedCmdb:MaxItems` | `500` | CMDB assistée : plafond de l'exploitation, CI au plus par analyse, sélection ou périmètre entier (CMA-01) ; l'Admin règle la limite en dessous (CMA-12) |
| `AssistedCmdb:StaleMinutes` | `30` | CMDB assistée : sans compte rendu du conteneur depuis ce délai, une analyse active est interrompue (CMA-01) |
| `Mcp:Url` | vide | Adresse du conteneur `mcp` (serveur MCP) ; vide : serveur MCP indisponible (étape 6 du chantier F14) |
| `Audit:RetentionYears` | `3` | Durée de conservation du journal d'audit ; purge quotidienne des lignes plus anciennes (SOC-20) |
| `Notifications:IntervalMinutes` | `15` | Intervalle du relevé des notifications datées ([SOC-21](business-rules.md#8-notifications)) ; `0` : jamais. Un Admin peut le déclencher : `POST /api/notifications/run` |
| `Search:MinSimilarity` | `0.47` | Plancher de similarité cosinus, calibré ([RAG-07](search.md), RAG-10) |
| `Logging:Format` | vide | Format du journal : `json` (une ligne JSON par événement) ou `text` ; vide : JSON hors développement ([ADR-0017](../decisions/adr-0017-observability-json-log-and-opentelemetry.md)) |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | vide | Collecteur OpenTelemetry (OTLP) ; vide : aucune trace ni métrique exportée |
| `Admin:LastLoginRetentionMonths` | `13` | Conservation de la date de dernière connexion d'un compte inactif (ADM-12) ; purge quotidienne |
| `Discovery:VaultKey` | valeur d'exemple (vide dans le compose : `DISCOVERY_VAULT_KEY`, [§ Secrets](#secrets)) | Clé du coffre d'identifiants de la découverte (32 caractères au moins) — **à changer avant le premier identifiant, puis à ne plus changer** ([CFG-45](practices/service-configuration-management.md)) ; hors développement, la valeur d'exemple empêche le démarrage (S7) |
| `Discovery:IntervalMinutes` | `5` | Relevé des tâches de scan échues ; `0` : lancements manuels seulement |
| `Discovery:MaxConcurrency` | `10` | Hôtes sondés à la fois par une tâche ([CFG-46](practices/service-configuration-management.md)) |
| `Discovery:JobTimeoutMinutes` | `30` | Durée maximale d'un scan |
| `Discovery:TimeZone` | `Europe/Paris` | Valeur initiale du fuseau de l'organisation, reprise une fois, au premier démarrage qui crée ses réglages ([ORG-10](organisation.md)). Ensuite, les fenêtres de scan suivent le fuseau réglé dans Administration › Organisation ([ORG-17](organisation.md)) ; changer la variable ne change plus rien |
| `Discovery:AutoReconcile` | `true` | Rapprochement automatique des actifs sûrs (score ≥ 80, [CFG-41](practices/service-configuration-management.md)) |

## Active Directory

```json
"Ldap": {
  "Host": "dc01.mondomaine.local",
  "Port": 389,
  "UseSsl": false,
  "BaseDn": "DC=mondomaine,DC=local",
  "BindUser": "CN=svc-saloha,OU=Services,DC=mondomaine,DC=local",
  "BindPassword": "***",
  "Groups": {
    "Admin":   "GRP-SALOHA-ADMINS",
    "Manager": "GRP-SALOHA-MANAGERS",
    "User":    "GRP-SALOHA-USERS"
  }
}
```

- Créer les trois groupes dans l'AD (ou mapper des groupes existants) et y placer les
  utilisateurs. **Un utilisateur hors de ces groupes ne peut pas se connecter.**
- Rôles et droits : [`business-rules.md`](business-rules.md#1-rôles-et-droits).
- En production : `UseSsl: true` et port **636** (LDAPS), voir ci-dessous. En LDAP simple (389),
  le mot de passe de chaque utilisateur circule **en clair** entre l'API et l'annuaire.

### LDAPS

Un contrôleur de domaine répond en LDAPS dès qu'il porte un certificat de serveur valide, par
exemple émis par les services de certificats Active Directory (inscription automatique).
S-Aloha vérifie ce certificat : chaîne, validité et **nom du serveur**. La validation n'est
jamais désactivée.

1. **Le nom** : `Ldap:Host` doit être un nom présent dans le certificat (en général le nom
   complet du contrôleur, `dc01.mondomaine.local`), pas son adresse IP.
2. **L'autorité** : celle d'une AD d'entreprise est inconnue du conteneur. Exportez son
   certificat racine (sur un poste du domaine : `certutil -ca.cert autorite.cer`, ou la console
   des services de certificats), convertissez-le en PEM, et fournissez-le à l'API :

   ```bash
   openssl x509 -inform der -in autorite.cer -out autorite-annuaire.pem   # .cer binaire (DER)
   # Un fichier PEM peut réunir plusieurs autorités (racine et intermédiaire).
   chmod 644 autorite-annuaire.pem
   ```

   ```yaml
   # docker-compose.ldaps.yml, à ajouter aux autres : docker compose -f docker-compose.yml -f docker-compose.ldaps.yml up -d
   services:
     api:
       environment:
         Ldap__Port: "636"
         Ldap__UseSsl: "true"
         Ldap__CaCertificatePath: "/etc/saloha/autorite-annuaire.pem"
       volumes:
         - ./autorite-annuaire.pem:/etc/saloha/autorite-annuaire.pem:ro
   ```

   La chaîne du serveur doit aboutir à une autorité de ce fichier, et son certificat porter
   l'usage « authentification serveur » (modèle « Contrôleur de domaine » ou « Kerberos
   Authentication » des services de certificats), comme l'exige la validation du système. Sa
   révocation n'est pas interrogée (un annuaire interne n'a souvent ni liste de révocation ni
   OCSP joignable).
   Le même réglage sert à la connexion et à la découverte Active Directory.
3. **Vérifier** depuis la machine de S-Aloha, avant de relancer :

   ```bash
   openssl s_client -connect dc01.mondomaine.local:636 -CAfile autorite-annuaire.pem </dev/null | grep "Verify return code"
   # attendu : Verify return code: 0 (ok)
   ```

Fichier introuvable ou sans certificat : l'erreur le dit au journal de l'API (« Ldap:CaCertificatePath … ») et
la connexion répond « Annuaire injoignable ». Certificat refusé : même réponse, avec la cause
TLS dans le journal ; vérifiez le nom, l'autorité et les dates.


## Mise à jour d'une installation antérieure à S-Aloha

Le renommage du 2026-10-06 ([ADR-0003](../decisions/adr-0003-modular-platform-by-itil-practice.md))
change les valeurs **par défaut**. Une installation existante qui reprend la nouvelle
configuration telle quelle **ne retrouvera ni sa base ni ses utilisateurs** :

| Élément | Avant | Après | Que faire |
|---|---|---|---|
| Base / utilisateur PostgreSQL | `problemdb` / `problem` | `saloha` / `saloha` | Garder l'ancienne chaîne via `ConnectionStrings__Default` et `POSTGRES_*`, **ou** exporter puis réimporter (`pg_dump` / `psql`) |
| Projet compose | nom du dossier | `s-aloha` | Le volume `pgdata` prend le préfixe du projet : l'ancien volume n'est pas monté. Le copier ou le déclarer `external` |
| Groupes AD | `GRP-PROBLEM-*` | `GRP-SALOHA-*` | Renommer les groupes ou surcharger `Ldap__Groups__*` |
| Compte de service | `svc-problemapp` | `svc-saloha` | Surcharger `Ldap__BindUser` ou créer le compte |
| Issuer JWT | `ProblemMgmt` | `S-Aloha` | Aucun : les sessions en cours expirent, reconnexion |

Avant toute mise à jour : sauvegarde de la base (`docker compose exec db pg_dump -U <user> <base>`).

## Référentiel NIS 2

La pratique [Conformité NIS 2](practices/nis2-compliance.md) embarque la **structure** du
Référentiel Cyber France (objectifs, codes d'exigences, thématiques, cibles), alignée en
base à chaque démarrage. Le **texte** des exigences n'est pas fourni
([ADR-0012](../decisions/adr-0012-nis2-framework-versioned-structure-imported-text.md)) :
l'administrateur l'importe, une fois, depuis le document publié par l'ANSSI, sous sa
responsabilité au regard des conditions d'usage de l'ANSSI.

1. Extraire du document un tableau à deux colonnes : identifiant de l'exigence (en-tête
   « Référence » ou « Code », ex. `5.B.4-EI/EE`) et texte (« Contenu » ou « Texte ») ; les
   autres colonnes sont ignorées.
2. Enregistrer en CSV, séparateur `;` ou `,`, UTF-8 (BOM accepté) ; un texte sur plusieurs
   lignes doit être entre guillemets.
3. **Paramétrage › Référentiel NIS 2** (Admin) : importer le fichier, puis lire le compte
   rendu (exigences mises à jour, inchangées, codes inconnus, exigences encore sans texte).

**À l'installation, la base ne contient pas le texte** : tant qu'il n'est pas importé, le
questionnaire affiche l'identifiant et les mesures ISO de chaque exigence, avec un message
qui renvoie vers cette page d'import.

Un nouvel import met à jour les textes présents dans le fichier et laisse les autres
intacts ; une mise à jour de S-Aloha ne touche jamais au texte importé.

## Recherche

La recherche hybride ([recherche](search.md), [ADR-0013](../decisions/adr-0013-hybrid-search-separate-embeddings-service.md))
s'appuie sur le service **`embeddings`** du compose : Ollama et le modèle `bge-m3`,
joignable par l'API sur le réseau interne (`http://embeddings:11434`), **aucun port
publié**.

- **Premier démarrage** : `docker compose up` télécharge l'image `ollama/ollama:0.40.20` puis
  le modèle `bge-m3` (**environ 1,2 Go**) dans le volume `ollama` ; les démarrages suivants
  le réutilisent. Prévoir l'espace disque et 3 Go de mémoire (`mem_limit`).
- **L'API n'attend pas le service** : tant que le modèle n'est pas prêt, la recherche est
  lexicale ; les vecteurs manquants sont calculés dès que le service répond.
- **Sans recherche sémantique** : vider `Embeddings__Url` dans l'environnement du service
  `api` et ne pas démarrer le service : `docker compose up -d db api web`. La recherche
  reste lexicale (plein texte PostgreSQL), sans erreur.
- **pgvector** ([ADR-0022](../decisions/adr-0022-pgvector-similarity-in-postgresql.md)) : la
  similarité des vecteurs est calculée par PostgreSQL (extension `vector`, index HNSW),
  plus dans la mémoire de l'API. Un PostgreSQL externe ou géré doit proposer l'extension
  `vector` en version **0.8.0 ou plus** : sans elle, la migration `Pgvector` échoue au
  démarrage ; avec une version plus ancienne, la recherche reste lexicale (la requête
  vectorielle est journalisée en avertissement).
- **Passer d'une base créée avec `postgres:16-alpine`** à l'image pgvector (Debian) : le tri
  du texte diffère entre les deux bibliothèques C, les index de texte ne sont plus fiables.
  Le plus sûr : `docker compose exec db pg_dump -U saloha -Fc saloha > saloha.dump`, arrêter,
  supprimer le volume `pgdata`, démarrer `db` avec la nouvelle image, puis
  `docker compose exec -T db pg_restore -U saloha -d saloha --clean --if-exists < saloha.dump`.
  Sinon, sur place : changer l'image, démarrer `db` seul, puis
  `docker compose exec db psql -U saloha -d saloha -c 'REINDEX DATABASE saloha'` avant l'API.
- **Reconstruire l'index** (Administration › Index de recherche, ou
  `POST /api/search/reindex`) après une **restauration de base** ou un **changement de
  modèle** : l'index est dérivé, il se reconstruit entièrement depuis les enregistrements.

## Santé et version

**Sondes** (O1), sans jeton, pour Docker et Kubernetes :

| Route | Répond 200 quand | Sinon |
|---|---|---|
| `GET /health/live` | le processus sert des requêtes (vie : `livenessProbe`) | pas de réponse |
| `GET /health/ready` | la base répond aussi (disponibilité : `readinessProbe`) | 503 |

Le corps se réduit à l'état (`Healthy`, `Unhealthy`) : ni hôte, ni version, ni message
d'erreur. L'annuaire et le service d'embeddings n'entrent pas dans la disponibilité : l'API
sert sans eux (connexion refusée en 503, recherche par les mots). Dans `docker-compose.yml`, le
healthcheck du service `api` appelle `/health/ready` par `bash` (l'image ASP.NET n'a ni `curl`
ni `wget`).

**Administration › Santé** (Admin) vérifie à la demande la base (et les migrations en
attente), l'annuaire (liaison du compte de service), le service d'embeddings, le coffre de la
découverte, le passage des tâches de fond et le rattrapage des échéances SLA du démarrage,
et affiche la version déployée. La version et le
commit sont donnés au build de l'image API par le workflow de publication (`--build-arg
VERSION`, `COMMIT`) ; une image construite à la main affiche `0.0.0-dev`.

## Journal et traces

- **Journal** sur la sortie standard, en **JSON** hors développement (`Logging:Format`) :
  horodatage UTC, niveau, catégorie, message, exception, et les portées `TraceId` et `SpanId`
  de la requête. Il se lit tel quel par `docker compose logs api`, `kubectl logs` ou un
  collecteur (Loki, ELK). Aucun mot de passe, jeton ni secret du coffre n'y figure.
- **Corrélation** : chaque réponse de l'API porte l'en-tête `traceparent` (W3C) ; son
  deuxième segment est le `TraceId` des lignes du journal de la même requête. Un incident
  signalé par un utilisateur (outils de développement du navigateur, onglet Réseau) se
  retrouve ainsi dans le journal.
- **OpenTelemetry** (facultatif) : définir `OTEL_EXPORTER_OTLP_ENDPOINT` (ex.
  `http://otel-collector:4317`) et, au besoin, `OTEL_SERVICE_NAME` (défaut `s-aloha-api`) et
  les autres variables standard `OTEL_*`. L'API exporte alors ses **traces** (requêtes HTTP,
  appels HTTP sortants dont les embeddings, PostgreSQL, connexions à l'annuaire, tâches de
  découverte) et ses **métriques** (HTTP, `saloha.directory.login.duration`,
  `saloha.discovery.runs`, `saloha.discovery.assets`, `saloha.notifications`). Les valeurs
  de la chaîne de requête sont masquées dans les traces HTTP.

## HTTPS

Sans HTTPS, le mot de passe AD et le cookie de session circulent en clair : à mettre en place
avant toute utilisation réelle. `docker-compose.https.yml` place un reverse proxy
[Caddy](https://caddyserver.com/) devant S-Aloha ; il publie seulement les ports 80
(redirection vers HTTPS) et 443, et retire la publication des ports 80 du service `web` et 8080
de l'API :

```bash
S_ALOHA_HOST=saloha.mondomaine.local \
  docker compose -f docker-compose.yml -f docker-compose.https.yml up -d
```

`S_ALOHA_HOST` est le nom sous lequel on ouvre S-Aloha (défaut : `localhost`) ; il doit
résoudre vers ce serveur. `S_ALOHA_TLS` choisit l'origine du certificat (variable
d'environnement ou fichier `.env`) :

| `S_ALOHA_TLS` | Certificat | À faire |
|---|---|---|
| `internal` (défaut) | Autorité interne de Caddy | Faire approuver son certificat racine par les postes : `docker compose exec caddy cat /data/caddy/pki/authorities/local/root.crt` |
| `adresse@exemple.org` | Let's Encrypt, automatique | Nom public, ports 80 et 443 joignables depuis Internet |
| `/certs/serveur.pem /certs/cle.pem` | Le vôtre (autorité de l'entreprise) | Déposer les deux fichiers dans `https/certs/` (jamais versionnés) |

Le cookie de session devient `Secure` (voir ci-dessous). Un autre reverse proxy (Traefik,
nginx, ingress Kubernetes) convient aussi, s'il transmet `X-Forwarded-Proto: https`. Après un
changement de certificat, `docker compose restart caddy`. Le jeu de fichiers de Caddy
(certificats émis, autorité interne) vit dans le volume `caddy-data` : le sauvegarder avec les
autres volumes.

**Agents d'inventaire** : les routes `/api/agent/…` (enrôlement et rapports, sans session) ne
servent qu'au réseau de l'organisation, sur site ou par son VPN
([ADR-0026](../decisions/adr-0026-nomadic-inventory-agent.md)). Une installation dont le
reverse proxy est joignable depuis Internet (Let's Encrypt ci-dessus) les en écarte, par
exemple en refusant `/api/agent/` aux adresses extérieures. L'agent n'accepte que HTTPS : un
certificat d'une autorité interne se fournit à son installation (`--ca`, `-CaFile`).
Installation sur les postes, configuration, journal et dépannage :
[Agent d'inventaire](inventory-agent.md).

## Session et HTTPS

Le jeton de session vit dans un cookie `HttpOnly` posé par l'API ([ADR-0018](../decisions/adr-0018-token-in-httponly-cookie-and-csp.md)).
Il n'est `Secure` que si la requête arrive en HTTPS : derrière un reverse proxy TLS, celui-ci
transmet `X-Forwarded-Proto: https` ; nginx du service `web` relaie l'en-tête reçu du proxy
amont (Traefik, ingress), ou son propre schéma à défaut. En HTTP seul
(évaluation), la session fonctionne, mais le cookie circule en clair : HTTPS reste exigé en
production ([HTTPS](#https)). Un script qui appelle l'API se connecte avec `"returnToken": true` et envoie
le jeton reçu en `Authorization: Bearer` (exemple : `demo/donnees/charger.py`).

L'application mobile [S-Aloha Mobile](https://github.com/chrraj7/S-Aloha-mobile) fait de même. Elle vise l'adresse donnée par
`EXPO_PUBLIC_API_URL`, à laquelle elle ajoute `/api` : en production, l'adresse HTTPS de
l'interface (nginx relaie `/api/`), par exemple `https://saloha.example.org` ; la valeur
par défaut, `http://localhost:8080`, ne sert qu'au développement, contre le port de l'API du
compose. Un téléphone doit joindre cette adresse depuis son réseau (VPN ou exposition
maîtrisée) ; l'installation est décrite dans le dépôt du mobile.

## Découverte du réseau

La découverte automatique ([gestion de la configuration § 4.2](practices/service-configuration-management.md#42-découverte-et-sas-de-staging))
s'exécute **dans l'API**, en tâche de fond : rien d'autre à déployer.

- **Accès réseau** : l'API doit joindre les réseaux balayés (ICMP, ports TCP témoins, UDP 161
  pour SNMP v2c et v3, TCP 22 pour SSH, TCP 5986 pour WinRM en HTTPS), les API d'hyperviseurs
  (Proxmox VE 8006, vCenter 443, en HTTPS) et l'annuaire (LDAP 389 ou LDAPS 636). Un conteneur sans droit ICMP ne voit que
  les hôtes qui ouvrent un port ; l'adresse MAC n'est connue que des hôtes du même segment
  que l'API (table ARP).
- **Sobriété** : une tâche à la fois, `Discovery:MaxConcurrency` hôtes en parallèle, réseaux
  de /24 au plus ; planifier les tâches dans une fenêtre hors heures ouvrées.
- **Coffre** : la clé `Discovery__VaultKey` se fournit comme `Jwt__Key`, par l'environnement
  ou un secret de l'orchestrateur, jamais dans le dépôt. La perdre ou la changer rend les
  secrets illisibles : il faut alors les ressaisir (Paramétrage › Découverte du réseau ›
  Identifiants ; Administration › Messagerie et stockage pour le mot de passe SMTP et la clé
  secrète S3).
- **Démarrage** : un scan interrompu par un arrêt de l'API est noté en échec ; un scan en file
  repart.
- **Comptes de découverte** : en lecture seule et sans élévation — compte SSH sans sudo,
  jeton Proxmox au rôle PVEAuditor, rôle Lecture seule de vCenter, compte Windows membre de
  « Remote Management Users » (WinRM en HTTPS, port 5986, à activer sur les hôtes).
  L'authentification WinRM est NTLM, assurée par .NET lui-même
  (`System.Net.Security.UseManagedNtlm`, réglé dans le `runtimeconfig.json` de l'API) : aucune
  bibliothèque GSSAPI n'est requise dans l'image. WinRM reste **à valider sur un Windows réel**
  ([CFG-57](practices/service-configuration-management.md)).
- **Clés et certificats** : la clé d'hôte SSH et le certificat autosigné d'un hyperviseur ou
  d'un hôte WinRM sont retenus au premier contact ; après une réinstallation, l'Admin accepte
  la nouvelle clé (Paramétrage › Découverte du réseau › Clés et certificats).
- **Constructeurs (OUI)** : la base est vide à l'installation ; l'Admin importe `oui.csv`
  depuis le site de l'IEEE (onglet Constructeurs) et l'importe de nouveau pour la tenir à jour.

## Taille des imports

nginx du service `web` admet des corps de requête de **16 Mo** sur `/api/`, et de **101 Mo**
sur `/api/attachments` (pièces jointes, taille maximale réglable jusqu'à 100 Mo)
(`client_max_body_size`), pour les imports de fichiers : registre OUI (≈ 4 Mo une fois
envoyé, 12 Mo admis par l'API) et texte du référentiel NIS 2 (5 Mo). Un proxy placé devant
garde sa propre limite : ingress-nginx refuse au-delà de 1 Mo par défaut
(`nginx.ingress.kubernetes.io/proxy-body-size: 16m`, à porter à la taille des pièces jointes) ;
Traefik n'en impose pas. Un refus
de taille s'affiche « Fichier trop volumineux pour le serveur (413) ».

## Fonctionnalités optionnelles

Le tri assisté des tickets et la CMDB assistée tournent dans le conteneur `features`, hors
de l'API ([fonctionnalités optionnelles](optional-features.md), ADR-0023). Le
conteneur se démarre avec le profil `fonctionnalites` ; l'API le cherche à `FEATURES_URL`, et
les deux partagent `FEATURES_TOKEN` :

```sh
{
  echo "FEATURES_TOKEN=$(openssl rand -hex 32)"
  echo "FEATURES_URL=http://features:8080"
} >> /etc/s-aloha/secrets.env
docker compose --env-file /etc/s-aloha/secrets.env --profile fonctionnalites up -d
```

Puis, dans **Administration › Fonctionnalités optionnelles** : le conteneur apparaît
joignable, avec la liste de ce qu'il propose, et l'Admin active chaque fonctionnalité. Un
conteneur arrêté laisse ses fonctionnalités indisponibles (page Santé : « Dégradé »), rien
d'autre. Sans `FEATURES_URL`, l'API ne le cherche pas. Le conteneur ne garde rien : il n'y a
rien à sauvegarder.

Le **serveur MCP** a son conteneur, `mcp` ([serveur MCP](mcp-server.md), ADR-0024), démarré
avec le profil `mcp` ; l'API le cherche à `MCP_URL`. Il n'a ni jeton ni secret : chaque
requête porte le jeton personnel d'un utilisateur, qu'il relaie au port public de l'API.

```sh
echo "MCP_URL=http://mcp:8080" >> /etc/s-aloha/secrets.env
docker compose --env-file /etc/s-aloha/secrets.env --profile mcp up -d
```

L'Admin active ensuite le serveur MCP dans **Réglages › Administration › Fonctionnalités optionnelles** ;
chaque utilisateur crée son jeton dans **Réglages › Mon compte › Jetons d'accès**, où figure
l'adresse à donner à son assistant (`https://<adresse de S-Aloha>/mcp`). nginx relaie `/mcp`
au conteneur en résolvant son nom à chaque requête par le DNS de Docker (`127.0.0.11`) : sans
le conteneur, `/mcp` répond 404. Hors de Docker Compose (Kubernetes…), adapter le `resolver`
de `frontend/nginx.conf` au DNS du cluster. Une page web d'une autre origine que
`Cors__AllowedOrigins` (aucune par défaut) est refusée, les clients hors navigateur
n'envoyant pas d'origine. Limites : `Mcp__CallsPerMinute`, `Mcp__MaxResults`,
`Mcp__MaxTextLength` (60, 20, 2 000).

**Modèle de langage de la CMDB assistée** : mesuré sur `qwen2.5:7b` par Ollama, sur 16 cœurs
sans carte graphique ([CMA-11](assisted-cmdb.md#3-règles)) : 5,1 Go de mémoire, 6 à 9 minutes
pour analyser 55 CI. Une requête atteint 3 400 jetons : régler le serveur sur un contexte de
8 192 jetons au moins (Ollama : `OLLAMA_CONTEXT_LENGTH=8192`). Le modèle prend tout le
processeur pendant une analyse : ne pas le loger dans l'Ollama des embeddings, dont la recherche
attend une réponse en quelques secondes.

## Pièces jointes et courriels

Les deux se règlent dans **Administration › Messagerie et stockage**
([ADR-0020](../decisions/adr-0020-configurable-s3-attachments-and-smtp.md), ADM-60 à
ADM-63), et s'essaient depuis la même page. Les secrets y sont chiffrés par la clé du coffre
(`Discovery:VaultKey`), qui doit donc être fixée.

**Stockage des pièces jointes** — tout service compatible S3 convient ; `docker-compose.yml`
fournit un nœud **Garage** (profil `pieces-jointes`, configuration `garage/garage.toml`) :

```sh
export GARAGE_RPC_SECRET=$(openssl rand -hex 32)      # à garder : le même à chaque démarrage
docker compose --profile pieces-jointes up -d garage
G="docker compose exec garage /garage"
$G layout assign -z dc1 -c 10G $($G status | awk '/HEALTHY NODES/{getline;getline;print $1}')
$G layout apply --version 1
$G bucket create s-aloha
$G key create s-aloha-app                              # affiche Key ID et Secret key
$G bucket allow --read --write --owner s-aloha --key s-aloha-app
```

Puis, dans la console : adresse `http://garage:3900`, région `garage`, bucket `s-aloha`, clé
d'accès et clé secrète affichées, adressage par chemin, « Tester le dépôt ». Le bucket fait
partie de la **sauvegarde**, avec la base : une pièce jointe dont l'objet manque ne se
télécharge plus.

**Courriels** — le SMTP de l'organisation (ou un relais), son compte si besoin, l'adresse
d'expéditeur et l'**adresse de l'interface**, qui donne les liens vers les fiches. Chacun
choisit ensuite, dans « Mes préférences », de recevoir ses notifications au fil de l'eau ou
en résumé quotidien (SOC-22) ; l'envoi suit le relevé périodique (`Notifications:IntervalMinutes`).

## Journal de démarrage

Npgsql 10 tente par défaut le chiffrement GSS, et donc la bibliothèque `libgssapi_krb5`,
absente de l'image : l'API le désactive (`GSS Encryption Mode=Disable`) sauf si la chaîne de
connexion le fixe, pour que le journal reste entièrement en JSON.

## Licence et code source

S-Aloha est sous **AGPLv3** ([ADR-0006](../decisions/adr-0006-agplv3-licence.md)).
L'interface affiche un lien « Code source · AGPLv3 » (page de connexion, pied de la barre
latérale) vers le dépôt d'origine.

**Si vous modifiez S-Aloha** et le mettez à disposition de vos utilisateurs, la section 13
de la licence vous oblige à leur offrir le code source de *votre* version. Publiez-le
(dépôt public ou interne accessible aux utilisateurs) et pointez le lien dessus au build :

```yaml
# docker-compose.yml, service web
web:
  build:
    context: ./frontend
    args:
      VITE_SOURCE_URL: "https://git.mon-organisation.fr/dsi/s-aloha"
```

Sans modification du code, aucune action n'est nécessaire.

## Changer de SGBD (SQL Server)

Remplacer le package `Npgsql.EntityFrameworkCore.PostgreSQL` par
`Microsoft.EntityFrameworkCore.SqlServer`, `UseNpgsql` par `UseSqlServer` dans
`backend/Program.cs`, et le service `db` du compose par une image
`mcr.microsoft.com/mssql/server`. Les migrations sont propres à PostgreSQL : les régénérer
pour SQL Server, et adapter la détection des tables de `DatabaseSchema` (`to_regclass`).

## Évolutions de schéma

Le schéma suit les migrations EF, appliquées **automatiquement au démarrage** de l'API
([base de données § Gestion du schéma](database.md#gestion-du-schéma)).

**Migrations en étape de déploiement** (O1) — sur une grosse base, ou pour qu'un
orchestrateur ne lance l'API que sur un schéma à jour : `Database__MigrateOnStartup=false`
pour l'API, et une étape qui exécute la même image avec l'option `--migrate` (Job ou
conteneur d'initialisation Kubernetes, `docker compose run --rm api --migrate`) : elle
applique les migrations, aligne le référentiel NIS 2 embarqué, puis s'arrête (code 0). L'API
démarrée sans migrer refuse une base en retard, avec un message qui indique l'étape à lancer.

**Mettre à jour une installation** : sauvegarder la base (`pg_dump`), puis redéployer
(`docker compose up -d --build`). Une base créée par une version antérieure aux migrations
(`EnsureCreated`) est reprise telle quelle : seules les tables manquantes sont créées, les
données sont conservées. Le journal de l'API le signale (« Base créée sans migrations »).

Après le démarrage, en tâche de fond, l'API calcule aussi l'**échéance SLA** des incidents
qui n'en ont pas encore et dont le service a un SLA En vigueur
([INC-21](practices/incident-management.md)) : incidents antérieurs au calcul, ou dont le
SLA est apparu depuis. Ce rattrapage ne retarde plus l'écoute de l'API, et un échec ne
l'empêche plus de démarrer : il est signalé dans Administration › Santé.

**Ajouter une migration** (développement) — après modification du modèle :

```bash
cd backend
dotnet ef migrations add <NomDeLaMigration> -o Core/Data/Migrations
```

L'outil `dotnet-ef` (version 11 : `dotnet tool update -g dotnet-ef --version 11.*`) exécute
l'API, qui cible .NET 11. Relire la migration générée (pas de suppression de
colonne ou de table non voulue) et la commiter avec le code du modèle.
