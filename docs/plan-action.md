# 🗺️ Plan d'action

<sub>[← Documentation](readme.md)</sub>

> **Ce qu'il reste à faire.** Alimenté par les constats ([`archives/`](archives/readme.md)),
> vidé au fur et à mesure : un chantier terminé quitte ce plan et rejoint le journal du
> jour ([protocole](protocole-documentation.md)).
>
> Le statut de chaque bug vit dans [GitHub Issues](https://github.com/tafarina-project/tafarina/issues)
> ([ADR-0001](decisions/adr-0001-github-issues-source-de-verite.md)) ; ce plan porte les
> **chantiers** et l'ordre de traitement.
>
> *Mis à jour le 2026-10-06 : [constat initial](archives/etat-initial-2026-10-06.md),
> [revue fonctionnelle](archives/revue-fonctionnelle-2026-10-06.md).*

**Qui** débloque : *code* (réalisable sans arbitrage), *décision* (à trancher d'abord),
*action* (geste d'exploitation hors du dépôt).

## Prochaine séance

*Mise à jour le 2026-12-30.* État : **546 règles ✅, 2 🔜** : la gestion de la continuité des services, 1 sur 40 (lot 3, spécifiée le 2026-12-18 sur les décisions du mainteneur du même jour, #735, puis révisée le même jour pour un pilotage en direct de la capacité de reconstruction, [§ F20](#gestion-de-la-continuité-des-services-f20) ; étape 1, le pilotage sur l'existant, en six PR : 1a, les niveaux 0 à 4 et l'indice, SCM-34 et SCM-35, faite le 2026-12-19 ; 1b, l'objectif de l'indice, 1c, l'API du tableau par service et son export CSV, 1d, celle des priorités et de la simulation, 1e, le poste de pilotage dans l'interface, et 1f, le relevé hebdomadaire et l'évolution, faites le 2026-12-21 : l'étape 1 est finie ; étape 2, les exercices, en quatre PR : 2a, le registre, la fiche, les services visés, les participants, la préparation et l'annulation, 2b, le plan d'exécution, 2c, la réalisation sans conduite et ses tests de restauration, et 2d, les constats, leurs suites et la clôture, faites le 2026-12-21 : l'étape 2 est finie ; étape 3, l'interface des exercices : 3a, le registre et la fiche, 3b, les onglets de la fiche, 3c, le programme annuel, et 3d, le rapport d'exercice et l'export du registre, faites le 2026-12-21 : l'étape 3 est finie ; étape 4, la conduite en direct : 4a, le départ, les étapes et le journal côté API, 4b, la reprise des services, la fin et la saisie après coup, 4c, le tableau de conduite et l'activation réelle, et 4d, la conduite dans l'interface, faites le 2026-12-21 : l'étape 4 est finie ; étape 5, les échéances, les preuves et NIS 2 : 5a, les réglages, les quatre yeux, les durées à revoir et les écarts, et 5b, le niveau 5 et la preuve à confirmer, 5c-1, la couverture à 12 mois et les échéances dans la console, 5c-2, les notifications, 5d, les indicateurs et la preuve NIS 2 hors préparation, faites le 2026-12-21 : l'étape 5 est finie) ; la cartographie de la CMDB et résilience, faite (21 règles du lot 3 spécifiées le 2026-12-09, [§ F19](#cartographie-de-la-cmdb-et-résilience-f19) ; le modèle et l'API, CAR-01 à CAR-09, puis la carte, CAR-10, CAR-11 et CAR-15, puis la résilience, CAR-12 à CAR-14 et CAR-16 à CAR-18, puis la preuve NIS 2, les indicateurs et l'outil MCP, CAR-19 à CAR-21, faits le même jour ; captures le même jour, mise en avant le 2026-12-10) ; la rédaction assistée, 1 (lot 3, spécifiée le 2026-12-07, [§ F17](#rédaction-assistée-f17) ; son code a commencé le 2026-12-08 sans attendre le lancement, décision du mainteneur du 2026-12-07 : l'API, le conteneur, l'interface et la mesure ; calibrage mesuré le 2026-12-11, reste la note de relecture du mainteneur, RED-12) ; l'organisation (lot 3, [§ F16](#organisation-f16)) est spécifiée et faite le même jour : l'heure côté API, puis côté interface, puis l'identité ; toutes les règles spécifiées auparavant sont faites. F13 phase 4 est
close : l'API de l'agent (CFG-58 à CFG-62) le 2026-12-05 (#509), la preuve NIS 2 de la découverte (NIS-25) le 2026-12-07 (#510),
l'exécutable de l'agent (CFG-63) et sa distribution avec chaque release (CFG-64) le même jour ([agent d'inventaire](reference/agent-d-inventaire.md)). Le référentiel NIS 2 configurable (NIS-26 à NIS-28),
décidé le 2026-12-05 à la place de F12 (dont les 15 règles sont retirées), est fait le même
jour (#507) ([synthèse](reference/processus/readme.md), qui compte
depuis le 2026-12-05 les règles de la console d'administration et de la navigation, ADM et
NAV, toutes faites) ; les 60 règles des fonctionnalités optionnelles
(F14) faites le 2026-11-24, [RAG-10](reference/recherche.md) (calibrage) le 2026-11-09,
RAG-12 (indexation des pièces jointes) le 2026-11-24 ; tous les indicateurs des pratiques sont
au tableau de bord. Le lot 3 des pratiques, F7
(courriels, pièces jointes) et les indicateurs ont été faits le 2026-10-23
([journal](archives/journal-2026-10-23.md)).

**Versions** : préversions 0.1.0 et 0.2.0 retirées le 2026-10-23 (releases et tags). La
première version publiée est la **v1.0.0**, stable (2026-11-24, [journal des versions](../CHANGELOG.md)),
au **périmètre allégé** (décision du 2026-11-09) : `main`, la part code de S1 et les issues et
PR en cours soldées ; elle attendait aussi F14, livré le 2026-11-24. Ses notes de version disent
les **réserves** : RAG-10 à
remesurer sur des données réelles, F12, F13 phase 4 (agent nomade), WinRM à valider sur un
Windows réel (CFG-57), `dotnet format` (Q5), C8 et C9. Le tag a été posé par le mainteneur.
La **v1.1.0** (décision du 2026-12-05) porte le correctif de sécurité CFG-46, la navigation en
espaces, le contenu des pages revu (F15) et REP-70, sans migration ; préparée par la PR
« Version 1.1.0 », elle est taguée le 2026-12-05 (`v1.1.0`, tag avancé au jour même par décision
du mainteneur), ses images et sa release publiées le même jour ; l'avis de sécurité de la v1.0.0
([GHSA-56wm-r36c-2wc6](https://github.com/tafarina-project/tafarina/security/advisories/GHSA-56wm-r36c-2wc6), CFG-46) est publié le
2026-12-07. Le lancement (C7), prévu sur elle en janvier, est **reporté sans date** (décision du mainteneur du 2026-12-11 : la publication attend, le produit d'abord). La décision du 2026-12-07 (pas de nouvelle version tirée de `main`) est **levée le 2026-12-18** par le mainteneur : la
**v1.2.0**, tirée de `main`, porte les nouveautés arrivées depuis la v1.1.0 (référentiel NIS 2 configurable, preuve NIS 2
de la découverte, agent d'inventaire, organisation, rédaction assistée, cartographie et résilience, .NET 11), avec sept
migrations de la base ; préparée par la PR « Version 1.2.0 », taguée le même jour, sur délégation du mainteneur à sa
session locale. Mise à jour éprouvée le 2026-12-18 d'une base v1.1.1 peuplée vers l'image de `main`. La **v1.1.1**, corrective de sécurité (CVE-2026-128145, décision du
2026-12-10), est **tirée de la v1.1.0** sur la branche `pub/1.1` ([#554](https://github.com/tafarina-project/tafarina/pull/554)), sans
les nouveautés de `main` ; taguée et publiée par le mainteneur le 2026-12-10 (images `v1.1.1` et `latest`, runtime .NET
10.0.16). La **v1.3.0**, tirée de `main`, porte la gestion de la continuité des services (F20 : niveau de préparation
par service et indice de capacité de reconstruction, exercices de reprise et de crise, activation réelle depuis un incident
majeur, dossier de reconstruction hors ligne, preuve NIS 2 enrichie), avec quatorze migrations de la base, toutes additives ;
taguée et publiée le 2026-12-22 (images `v1.3.0` et `latest`, [journal des versions](../CHANGELOG.md)), avec ses réserves.
La **v1.4.0**, tirée de `main`, renomme le produit : S-Aloha devient Tafarina
([ADR-0033](decisions/adr-0033-s-aloha-devient-tafarina.md)) ; nom, emblème, menu en espaces, tous les identifiants
techniques, images sous `ghcr.io/tafarina-project/tafarina-*`, agent d'inventaire dans son dépôt ; aucune migration de la
base, mais un [guide de mise à jour](reference/exploitation.md#mise-à-jour-dune-installation-s-aloha-vers-tafarina-140)
à suivre ; taguée et publiée le 2026-12-28 (images `v1.4.0` et `latest`), avec ses réserves.
La **v1.5.0**, tirée de `main`, complète le poste de pilotage de la reconstruction et fournit
Sompitra à la place de Garage ([ADR-0035](decisions/adr-0035-sompitra-stockage-des-pieces-jointes.md)) ; aucune
migration de la base ; taguée et publiée le 2026-12-29 (images `v1.5.0` et `latest`), avec ses réserves.
La **v1.5.1**, tirée de `main`, est une version de sécurité : périmètres, agents d'inventaire, découverte et
conteneurs sans privilège ; une migration additive ; taguée et publiée le 2026-12-30 (images `v1.5.1` et `latest`), avec ses réserves.
La **v1.5.2**, tirée de `main`, soumet à l'accord d'un gestionnaire l'enrôlement d'un agent sous un nom déjà connu et
corrige quinze défauts ; deux migrations additives ; taguée et publiée le 2027-01-01 (images `v1.5.2` et `latest`), avec ses réserves.
La dernière version publiée est la v1.5.2.

**Application mobile** : [Tafarina Mobile](https://github.com/tafarina-project/tafarina-mobile), client iOS et Android (Expo, React Native,
TypeScript), vit dans son propre dépôt, en anglais, avec sa feuille de route ; première
fondation fusionnée le 2026-11-23 (connexion AD, session dans SecureStore, incidents récents
en lecture seule) ; depuis le 2026-12-12, elle traite les incidents (registre avec recherche, vues
cumulables, filtres et tri, fiche, commentaires, déclaration, modification, affectation, changements
de statut, incident majeur, liens et historique) et les demandes de service (soumission depuis le
catalogue, pour soi ou pour autrui, approbation, traitement, tâches, requalification, satisfaction), fait
avancer les problèmes et les changements dans leurs statuts, lit les articles, les éléments de
configuration et les services, et donne les notifications, les indicateurs, la recherche et le choix du
serveur. Elle s'en tient à l'API existante (décision du 2026-12-12). Elle est référencée dans le README et la référence depuis le 2026-11-27
([produit](reference/produit.md#accès--navigateur-et-mobile)).

**Interface** (décision du 2026-11-30) : la navigation est passée en espaces le 2026-11-30 ([#446](https://github.com/tafarina-project/tafarina/pull/446), [ADR-0027](decisions/adr-0027-navigation-en-espaces.md)) ; le chantier **F15** a revu ensuite le contenu des pages, dans l'ordre de ses étapes ([§ F15](#contenu-des-pages-f15)), captures comprises (livré le 2026-12-01). Ses constats restants, ouverts en onze issues ([#472](https://github.com/tafarina-project/tafarina/issues/472) à [#482](https://github.com/tafarina-project/tafarina/issues/482)), sont traités le 2026-12-05 ([#487](https://github.com/tafarina-project/tafarina/pull/487) à [#496](https://github.com/tafarina-project/tafarina/pull/496)), sauf [#478](https://github.com/tafarina-project/tafarina/issues/478) (libellés NIS 2), qui ne dépend plus de F12, abandonné le 2026-12-05.

**Reste du plan** : le chantier **F14** (fonctionnalités optionnelles : tri assisté des
tickets, CMDB assistée, serveur MCP) est livré et mis en avant le 2026-11-24
([§ F14](#fonctionnalités-optionnelles-f14)), F15 le 2026-12-01 et ses constats restants le
2026-12-05, le référentiel NIS 2 configurable le 2026-12-05 (#507), l'agent d'inventaire (F13
phase 4) et l'organisation (F16) le 2026-12-07 ; la cartographie de la CMDB et résilience (F19) le 2026-12-09, mise en avant le 2026-12-10 ; restent la rédaction assistée (F17, spécifiée le
2026-12-07, code commencé le 2026-12-08 : l'API, le conteneur, l'interface et la mesure ; calibrage mesuré le 2026-12-11, reste la note de relecture du mainteneur), les good first issues restantes
([#502](https://github.com/tafarina-project/tafarina/issues/502) et [#503](https://github.com/tafarina-project/tafarina/issues/503), ouvertes ; [#504](https://github.com/tafarina-project/tafarina/issues/504), fermée le 2026-12-11 par le mainteneur sans pull request liée ; faites : [#478](https://github.com/tafarina-project/tafarina/issues/478), première contribution d'un fork, le 2026-12-09 par [#533](https://github.com/tafarina-project/tafarina/pull/533), puis [#527](https://github.com/tafarina-project/tafarina/issues/527) à [#530](https://github.com/tafarina-project/tafarina/issues/530) le 2026-12-12 par [#596](https://github.com/tafarina-project/tafarina/pull/596), [#579](https://github.com/tafarina-project/tafarina/pull/579) et [#595](https://github.com/tafarina-project/tafarina/pull/595)) ,
l'action de l'exploitant avant mise en production (section 5 : S1 et S2 faits côté code, S3 et
O1 le 2026-10-29) et les tâches de communauté (section 8) ; le lancement (C7) est reporté sans
date (décision du 2026-12-11).

**Organisation** (décision du 2026-12-07) : l'identité (nom, logo) et l'heure de l'organisation
deviennent des réglages de l'Admin ([ADR-0029](decisions/adr-0029-identite-et-heure-de-l-organisation.md),
[ORG-01 à ORG-18](reference/organisation.md), [§ F16](#organisation-f16)). L'étape « Heure »
passe **avant le lancement** : elle corrige les jours comptés en UTC et les échéances affichées la
veille à l'ouest de Greenwich, sans toucher aux captures. Elle est faite le 2026-12-07, côté API
([#523](https://github.com/tafarina-project/tafarina/pull/523)) puis côté interface ([#524](https://github.com/tafarina-project/tafarina/pull/524)) ;
l'identité (étape 1b, [#525](https://github.com/tafarina-project/tafarina/pull/525)) le même jour, sans effet sur les captures : la
pile de démonstration ne règle ni nom ni logo.

**Rédaction assistée** (décision du 2026-12-07) : une quatrième fonctionnalité assistée, à la
demande, qui prépare le brouillon d'un article de connaissance tiré d'un incident résolu ou de
la revue d'un incident majeur ; ses faits sont vérifiés par calcul et son demandeur seul le voit
et le décide ([ADR-0030](decisions/adr-0030-redaction-assistee.md), proposé ;
[RED-01 à RED-14](reference/redaction-assistee.md), [§ F17](#rédaction-assistée-f17)).
Spécifiée le 2026-12-07 après une revue du mainteneur ; son code devait suivre le lancement, il
commence **sans l'attendre** (décision du mainteneur du 2026-12-07 au soir) : l'API (étape 1) le
2026-12-08.

**Cartographie de la CMDB et résilience** (décision du 2026-12-09) : la CMDB, lue aujourd'hui
comme un inventaire, se dessine en trois tiers (métier, applications et données, infrastructure et
composants techniques) ; les
données deviennent des CI ; chaque composant peut porter une fiche de reconstruction, d'où se
calculent l'ordre et la durée de reconstruction d'un service ; une preuve calculée sert NIS 2
(continuité et reprise d'activité) ([ADR-0031](decisions/adr-0031-cartographie-et-resilience.md), proposé ;
[CAR-01 à CAR-21](reference/cartographie-et-resilience.md), [§ F19](#cartographie-de-la-cmdb-et-résilience-f19)).
Proposée par le mainteneur le 2026-12-09, spécifiée le même jour ; le modèle et l'API (étape 1) sont faits le même
jour : type Données, cibles de continuité des services, cartes, dégradation de proche en proche, fiche de
reconstruction et tests de restauration côté API ; puis la carte (étape 2) : React Flow, vue en tableau,
onglets « Cartographie » d'un service et « Reconstruction » d'un CI ; puis la résilience (étape 3) :
simulation d'une panne, cohérence de la continuité, composants critiques, ordre et durée de
reconstruction d'un service, relances des tests de restauration ; puis la preuve NIS 2 calculée, les
indicateurs du reporting et l'outil MCP (étape 4) : les 21 règles sont faites. Captures le même jour ; mise en avant
le 2026-12-10 (README, produit, Soutenir).

**À arbitrer avant de commencer** :

| Chantier | Décision à prendre |
|---|---|
| ~~F7~~ | **Décidé et fait le 2026-10-23** : pièces jointes dans un stockage objet **compatible S3 (Garage)**, courriels par un **SMTP configurable** ; le paramétrage des deux se fait dans la **console d'administration**. [ADR-0020](decisions/adr-0020-pieces-jointes-s3-et-smtp-configurables.md) ; **réglages et essais faits le 2026-10-23** (ADM-60 à ADM-63). Courriels des notifications et préférences par utilisateur faits le 2026-10-23 (SOC-22). Pièces jointes faites le 2026-10-23 (SOC-25 : types bureautiques, texte et images ; nœud Garage dans `docker-compose.yml`) |
| ~~RAG-12 — indexation des pièces jointes~~ | **Décidé le 2026-11-09 (précisé le 2026-11-24) et fait le 2026-11-24** (#280) : texte, PDF à couche texte (PdfPig), Office Open XML et OpenDocument lus sans bibliothèque, 100 000 caractères par fichier, passages rattachés à l'enregistrement ([RAG-12](reference/recherche.md)) |
| ~~F12 — référentiels définis par l'Admin~~ | **Abandonné le 2026-12-05** (décision du mainteneur) : la conformité reste centrée sur NIS 2, rendu configurable — structure importable en CSV ou XLSX, niveaux par exigence réglés par l'Admin, maturité par niveaux ([ADR-0028](decisions/adr-0028-referentiel-nis2-configurable.md), [NIS-26 à NIS-28](reference/processus/conformite-nis2.md#5-règles-de-gestion), lot 3) ; ADR-0025 rejeté, REF-01 à REF-15 retirées. Avant : **spécifié le 2026-11-24** ([REF](reference/processus/evaluations-referentiels-importes.md), 15 règles en lot 3 ; [ADR-0025](decisions/adr-0025-referentiels-de-conformite-importes.md), proposé) : reste à confirmer ses points soumis au mainteneur (import tout ou rien, règle stricte des niveaux, registre commun avec NIS 2 et version figée, CSV seul, plafonds) avant de l'implémenter |
| ~~F13 phase 4 — agent nomade~~ | **Décidé le 2026-12-05** : [ADR-0026](decisions/adr-0026-agent-d-inventaire-nomade.md) accepté, sur le réseau de l'organisation seulement (sur site ou par son VPN) : ni exposition hors du réseau, ni signature de code ; le reste confirmé tel que proposé. Avant : **spécifié le 2026-11-24** ([CFG-58 à CFG-64](reference/processus/gestion-de-la-configuration.md#5-règles-de-gestion), [NIS-25](reference/processus/conformite-nis2.md#5-règles-de-gestion), 8 règles en lot 3 ; [ADR-0026](decisions/adr-0026-agent-d-inventaire-nomade.md), proposé) : reste à confirmer ses points soumis au mainteneur (langage .NET, aucune donnée d'utilisateur, 24 heures par défaut, exposition des seules routes de l'agent ou VPN, attestation de provenance sans certificat payant ni mise à jour automatique, Windows x64 et Linux x64 d'abord) |

**Actions en attente (hors dépôt)** :

- **Recette** : automatisée depuis le 2026-10-26 par le job **Recette** de la CI, sur une pile
  neuve à chaque PR ([architecture § Intégration continue](reference/architecture.md#intégration-continue)).
  L'AMD reste un laboratoire d'essais à la demande (déployé le 2026-10-23 avec main jusqu'à
  #172 ; S3 et SMTP essayés le 2026-10-24), hors du chemin de fusion.
- **WinRM** ([CFG-57](reference/processus/gestion-de-la-configuration.md)) à valider sur un
  Windows réel : aucun au laboratoire. Confié à la communauté le 2026-12-07 par l'issue *help
  wanted* [#531](https://github.com/tafarina-project/tafarina/issues/531), qui donne la
  procédure ([exploitation § Découverte du réseau](reference/exploitation.md#découverte-du-réseau)) à un contributeur disposant
  d'un Windows Server (compte de « Remote Management Users », WinRM en HTTPS sur 5986) ;
  attendu : le scénario de CFG-57 vérifié, rapport de l'actif au sas.
- **Avant la production** : S1 et S2 sont faits côté code (section 5) ; reste à l'exploitant
  de fournir ses secrets et d'activer LDAPS et HTTPS sur son installation.
- **v1.0.0 publiée le 2026-11-24** : tag sur `dd8db6e` (#434), [release](https://github.com/tafarina-project/tafarina/releases/tag/v1.0.0)
  avec ses notes et ses réserves, images `v1.0.0` et `latest` publiques (tirage anonyme
  vérifié), aperçu social du dépôt remplacé par l'image de partage refaite le même jour. Le
  lancement (C7) est reporté sans date (section 8).
- **Captures** : refaites le 2026-12-09 sur la pile de démonstration **locale** (`docker-compose.demo.yml`, données du
  mode démonstration, historique de 30 jours), l'AMD étant alors indisponible : console (02), registre des problèmes
  (03), actions correctives (07), reporting (08, 30 jours), synthèse NIS 2 (18), fiches d'un CI (20, 21), inventaire
  (22), découverte du réseau (25) ; nouvelles : Administration › Organisation (30, sans réglage, comme la pile de
  démonstration), et pour la cartographie (F19) la carte d'un service avec une panne simulée (31), son plan de
  reconstruction (32) et les composants critiques (33). Inchangées : la connexion (01) et la panne probable (27) ;
  l'image de partage n'est pas à refaire.
- **Outillage** : [#497](https://github.com/tafarina-project/tafarina/pull/497) (Garde-fous juge une PR avec le script de sa base) et le
  correctif de [#485](https://github.com/tafarina-project/tafarina/issues/485) ([#499](https://github.com/tafarina-project/tafarina/pull/499)) sont fusionnés le 2026-12-05. Le 2026-12-07, première
  contribution venue d'un fork fusionnée ([#508](https://github.com/tafarina-project/tafarina/pull/508)) : une politique Actions du dépôt
  autorise `pull_request_target` pour `contributions.yml`, bloqué par défaut par GitHub depuis le
  2026-12-05, et Hygiène admet les trailers d'une PR de fork ([#515](https://github.com/tafarina-project/tafarina/pull/515)).
- **Revue du produit de bout en bout** (2026-12-11, décision « le produit d'abord ») : chaque page de l'interface
  ouverte avec les trois rôles de démonstration sur une pile `main` (142 pages, aucune erreur JavaScript). Corrigé le
  même jour : la démonstration, qui ne montrait ni résilience renseignée, ni évaluation NIS 2, ni déclaration
  réglementaire, ni projet ([#570](https://github.com/tafarina-project/tafarina/pull/570)) ; deux constats de la console
  ([#569](https://github.com/tafarina-project/tafarina/pull/569)) ; les messages « Une erreur est survenue (403/404) » d'une
  page réservée ou d'une fonctionnalité coupée ([#571](https://github.com/tafarina-project/tafarina/pull/571), en double clé :
  l'énoncé d'OPT-04 y change). Les captures ont été reprises le 2026-12-28 sur la démonstration, au nom de
  Tafarina ; reste la 28 (CMDB assistée), qui montre l'ancien nom et attend un modèle de langage.
- **Application mobile** : ~~éprouvée contre la v1.1.1~~ le 2026-12-11 : pile de démonstration de la v1.1.1
  (images publiées), client de l'application (`src/api.ts`) exécuté par Node.js pour les trois comptes de
  démonstration, par l'interface comme par le port de l'API ; connexion, restauration de session, liste des
  incidents et mauvais mot de passe conformes, écrans non lancés sur un appareil. La v1.1.1 est nommée
  compatible dans son README ([Tafarina Mobile#11](https://github.com/tafarina-project/tafarina-mobile/pull/11)) ;
  ses deux alertes `minimatch` sont corrigées le même jour ([Tafarina Mobile#12](https://github.com/tafarina-project/tafarina-mobile/pull/12)).
  Elle lit l'organisation depuis le même jour ([Tafarina Mobile#13](https://github.com/tafarina-project/tafarina-mobile/pull/13), issue
  [#8](https://github.com/tafarina-project/tafarina-mobile/issues/8) close) : connexion co-marquée (logo, nom, « with Tafarina », message,
  contact du support), nom court en en-tête, écrans inchangés sans réglage et face à la v1.1.1.
  Elle traite les incidents depuis le 2026-12-12 ([Tafarina Mobile#16](https://github.com/tafarina-project/tafarina-mobile/pull/16), [#17](https://github.com/tafarina-project/tafarina-mobile/pull/17)) : registre paginé avec
  recherche, vues (tous, les miens, majeurs, SLA en risque) et filtre de statut ; fiche et commentaires ; prise en charge, mise en
  attente, reprise, résolution, réouverture, clôture et ajout de commentaire, l'API restant seule juge ; heures au fuseau de
  l'organisation (ORG-11, ORG-13) ; premiers tests unitaires. Jalon « Mobile MVP » de sa feuille de route atteint, hors essais
  sur appareil iOS et Android, qui restent à faire. Le même jour, elle déclare un incident, l'affecte à une personne ou à un groupe
  de l'annuaire (motif exigé vers un autre groupe, INC-17) et modifie les champs d'un incident ouvert ([Tafarina Mobile#18](https://github.com/tafarina-project/tafarina-mobile/pull/18),
  [#19](https://github.com/tafarina-project/tafarina-mobile/pull/19)) ; déclaration, affectation et modification éprouvées sur le laboratoire.
  La suite du même jour ([Tafarina Mobile#20](https://github.com/tafarina-project/tafarina-mobile/pull/20) à [#33](https://github.com/tafarina-project/tafarina-mobile/pull/33)) ajoute les demandes de service (registre, traitement,
  tâches, satisfaction, soumission depuis le catalogue, pour soi ou pour autrui), les problèmes et les changements en lecture,
  les compteurs de l'accueil, l'historique, l'écran du compte et le rôle par périmètre, les liens (parent et enfants, lier,
  délier, rattacher), l'incident majeur (INC-13, INC-15), la modification d'un incident résolu ou clos (SOC-15), le retrait
  de son commentaire, les vues cumulables, le filtre par personne ou par équipe et le tri des registres ; le tri absent de la
  v1.1.1 y est signalé plutôt que simulé. #20 à #25 éprouvées sur le laboratoire, #26 à #33 contre une API simulée tirée du
  code ; aucune sur appareil. **Décision du mainteneur (2026-12-12) : pas d'évolution de l'API pour le mobile** ; les
  notifications push, qui supposent d'enregistrer l'appareil auprès du serveur, ne sont donc pas prévues.
  La suite de la nuit ([Tafarina Mobile#34](https://github.com/tafarina-project/tafarina-mobile/pull/34) à [#47](https://github.com/tafarina-project/tafarina-mobile/pull/47)) aligne la feuille de route du mobile sur cette décision
  (section « Out of Scope ») et ajoute, sur les routes existantes : les notifications que Tafarina garde pour
  l'utilisateur, l'avertissement avant la fin de session, les articles, éléments de configuration et services en
  lecture, la recherche, la requalification d'une demande (REQ-12) et la tâche confiée, les statuts des problèmes
  (gestionnaire) et des changements (heures saisies au fuseau, ORG-13), les cas similaires à relier, les indicateurs
  et les compteurs des problèmes et des changements, la prise en charge depuis le registre, l'écran couvert en
  arrière-plan, le test de connexion et le choix du serveur ; éprouvée contre des API simulées tirées du code, ni
  sur le laboratoire ni sur appareil. Puis ([Tafarina Mobile#48](https://github.com/tafarina-project/tafarina-mobile/pull/48) à [#50](https://github.com/tafarina-project/tafarina-mobile/pull/50)) : filtres gardés d'une session
  à l'autre, tablettes et paysage, thèmes clair et sombre (contraste WCAG AA vérifié par les tests). Enfin
  ([Tafarina Mobile#51](https://github.com/tafarina-project/tafarina-mobile/pull/51) et [#52](https://github.com/tafarina-project/tafarina-mobile/pull/52)) : enregistrements épinglés et récents, relecture des données au retour
  au premier plan. Et encore ([Tafarina Mobile#53](https://github.com/tafarina-project/tafarina-mobile/pull/53) et [#54](https://github.com/tafarina-project/tafarina-mobile/pull/54)) : les listes de la console web (« My work »),
  et les incidents d'une personne ou d'une équipe trouvée dans l'annuaire.
  Depuis, la v1.2.0 est nommée compatible dans son README ([Tafarina Mobile#60](https://github.com/tafarina-project/tafarina-mobile/pull/60),
  2026-12-24 : client de l'application exécuté par Node.js contre la pile de démonstration de la v1.2.0, 111 contrôles,
  aucun en échec, pas d'appareil) et trente-quatre tests d'écran couvrent la déclaration d'un incident, la soumission d'une
  demande de service et la fiche d'un incident ([Tafarina Mobile#62](https://github.com/tafarina-project/tafarina-mobile/pull/62), 2026-12-26) ;
  l'application prend le nom de Tafarina le 2026-12-28 (nom, emblème, identifiants,
  [Tafarina Mobile#64](https://github.com/tafarina-project/tafarina-mobile/pull/64), et l'en-tête `X-Tafarina`,
  [#67](https://github.com/tafarina-project/tafarina-mobile/pull/67)) ; aucune fonction ajoutée ni retirée.

## 1. Bloquants fonctionnels — le processus est inutilisable

Aucun bloquant ouvert : B1 à B3 corrigés et couverts par des tests le 2026-10-06
([journal](archives/journal-2026-10-06.md)).

## 2. Défauts majeurs — correctifs locaux

M1, M2, M4, M5 et M6 corrigés et couverts par des tests le 2026-10-06
([journal](archives/journal-2026-10-06.md)) ; M7 soldé le 2026-10-11 (PRB-24), M3 le
2026-10-12 (groupes AD dans le jeton, SOC-10, PRB-26). M8 attend une décision (section 4).

## 3. Règles métier que l'API ne tient pas

[Règles métier](reference/regles-metier.md) décrit le comportement **voulu** : c'est le
code qui doit s'y conformer.

| # | Écart | Qui |
|---|---|---|
| ~~R4~~ | ~~Réouverture d'un problème sans motif~~ — soldé le 2026-10-13 ([PRB-10](reference/processus/gestion-des-problemes.md#4-cycle-de-vie), motif exigé) | code |
| ~~R6~~ | ~~AD injoignable : 500 sur l'annuaire, « identifiants invalides » au login~~ — soldé le 2026-10-16 : 503 « Annuaire injoignable » à la connexion et à la recherche | code |
| ~~R7~~ | ~~Annuaire : aucun délai de connexion explicite~~ — soldé le 2026-10-16 : `Ldap:TimeoutSeconds` (5 s) sur la connexion et chaque opération ([audit du 2026-10-16](archives/audit-code-2026-10-16.md) § 3) | code |

## 4. Chantiers à arbitrer

| # | Chantier | Décision à prendre |
|---|---|---|
| ~~A1~~ | ~~**Console d'administration** (Admin = console Manager)~~ | Soldé le 2026-10-19 ([ADR-0019](decisions/adr-0019-console-d-administration.md)) : utilisateurs lus dans l'annuaire avec leur dernière connexion, santé, journal d'audit global, doublons détectés et fusionnés, catégories (SOC-27) ; règles [ADM](reference/administration.md) |

## 5. Avant une mise en production

Détail : [sécurité § Points de durcissement](reference/securite.md#points-de-durcissement-avant-production).

| # | Chantier | Qui |
|---|---|---|
| S1 | **Secrets hors du dépôt** (`Jwt:Key`, mots de passe PostgreSQL et LDAP) — part code faite : `POSTGRES_PASSWORD`, `JWT_KEY` et `DISCOVERY_VAULT_KEY` le 2026-11-09 ([#289](https://github.com/tafarina-project/tafarina/issues/289)), `LDAP_BIND_PASSWORD` le 2026-11-24, plus aucun secret d'exemple dans `docker-compose.yml` ([exploitation § Secrets](reference/exploitation.md#secrets)) ; reste à l'exploitant de fournir les siens | action |
| S2 | ~~**LDAPS** et **HTTPS**~~ — fait le 2026-11-09 : LDAPS avec l'autorité de l'annuaire (`Ldap:CaCertificatePath`, [exploitation § LDAPS](reference/exploitation.md#ldaps)) et recette HTTPS (`docker-compose.https.yml`, Caddy, [exploitation § HTTPS](reference/exploitation.md#https)) ; reste à l'exploitant d'activer l'un et l'autre sur son installation | action |
| S3 | ~~**CORS** restreint~~ — fait le 2026-10-29 (`Cors:AllowedOrigins`, vide par défaut, [#122](https://github.com/tafarina-project/tafarina/issues/122)) ; API et Swagger non publiés hors de nginx | code |
| ~~S7~~ | ~~Refus de démarrer hors développement avec les valeurs d'exemple~~ — soldé le 2026-10-16 (`SampleSecrets` ; démonstration : `Security:AllowSampleSecrets`) ([audit du 2026-10-16](archives/audit-code-2026-10-16.md) § 1) | code |
| ~~S8~~ | ~~Audience du jeton JWT~~ — soldé le 2026-10-16 (`Jwt:Audience`, émise et vérifiée) ([audit du 2026-10-16](archives/audit-code-2026-10-16.md) § 2) | code |
| ~~O1~~ | ~~Démarrage : sondes, rattrapage SLA en tâche de fond, migrations pilotables~~ — soldé le 2026-10-29 : sondes `/health/live` et `/health/ready` ([#121](https://github.com/tafarina-project/tafarina/issues/121)) ; rattrapage des échéances SLA en tâche de fond et migrations pilotables (`Database:MigrateOnStartup`, option `--migrate`) faits le 2026-10-21 ([audit du 2026-10-16](archives/audit-code-2026-10-16.md) § 4) | code |

## 6. Qualité

| # | Chantier | Qui |
|---|---|---|
| ~~Q1~~ | ~~**Tests** : socle en place (API : xUnit + Testcontainers ; frontend : Vitest), B1–B3 et M1, M2, M4–M6 couverts ; étendre aux scénarios R1–R6~~ — soldé le 2026-11-21 : les scénarios R1 à R6 de la [revue du 2026-10-06](archives/revue-fonctionnelle-2026-10-06.md) ont leur test — R1 `ValidationRulesTests.PRB_02_valeurs_fermees_du_module_problemes`, R2 et R3 `ValidationRulesTests.PRB_17_18_RACI_a_la_modification_et_date_d_achevement`, R4 `ValidationRulesTests.PRB_11_12_13_14_conditions_du_cycle_de_vie` et `TransitionsTests`, R5 `AuditTests` (réaffectation RACI d'une action comprise, [SOC-20](reference/regles-metier.md#9-traçabilité-commentaires-administration)), R6 `DirectoryUnavailableTests` | code |
| ~~Q2~~ | ~~**CI** : build backend et frontend, `python3 scripts/check-docs.py`~~ — fait le 2026-10-06, étendu depuis : tests de l'API, du conteneur `features` et de l'interface, documentation, images, Recette sur une pile neuve et DCO à chaque PR ([architecture § Intégration continue](reference/architecture.md#intégration-continue)) | code |
| Q4 | Créer les issues GitHub des sections 1 à 7 et les lier ici ; premières **good first issue** ouvertes le 2026-10-19 pour la communauté : [#120](https://github.com/tafarina-project/tafarina/issues/120) à [#126](https://github.com/tafarina-project/tafarina/issues/126), toutes faites ([#126](https://github.com/tafarina-project/tafarina/issues/126) le 2026-11-24) | action |
| ~~Q5~~ | ~~Mesure de la couverture de tests (coverlet) publiée en CI, sans seuil bloquant~~ — fait le 2026-11-03 ([#123](https://github.com/tafarina-project/tafarina/issues/123), [architecture § 9](reference/architecture.md#9-tests))  ; `dotnet format` fait le 2026-12-07 (décision du mainteneur : reformater et imposer) : `.editorconfig` fidèle au style compact du code, code C# reformaté (blancs seulement), contrôle `dotnet format whitespace --folder --verify-no-changes` dans le job API ([architecture § 9](reference/architecture.md#9-tests)) — soldé | code |
| ~~Q6~~ | ~~`.dockerignore` pour `backend` et `frontend`~~ — soldé le 2026-10-26 ([audit du 2026-10-16](archives/audit-code-2026-10-16.md) § 9, [#120](https://github.com/tafarina-project/tafarina/issues/120)) : contexte de construction limité aux sources ([exploitation](reference/exploitation.md)) | code |

## 7. Feuille de route fonctionnelle

Les dix pratiques tiennent leur cycle de vie complet ; toutes ont quitté le stade MVP le
2026-10-16 ([§ Sortie du MVP](#sortie-du-mvp), [cartographie](reference/produit.md#cartographie-des-processus-itil-et-état),
[ADR-0007](decisions/adr-0007-pratiques-itil4-et-socle-commun-des-processus.md)). Les évolutions
restantes sont spécifiées règle par règle dans [`reference/processus/`](reference/processus/readme.md)
(règles 🔜 du lot 3 ; le lot 2 est terminé depuis le 2026-10-21).

| # | Processus | Enrichissement | Règles |
|---|---|---|---|
| ~~F2~~ | Incidents, Problèmes | ~~Service et catégorie tirés du catalogue et d'un référentiel~~ — soldé le 2026-10-19 | [SOC-27](reference/regles-metier.md#9-traçabilité-commentaires-administration), [SLM-10](reference/processus/gestion-des-niveaux-de-service.md) |
| ~~F3~~ | Demandes | ~~Tâches d'exécution créées depuis le modèle~~ — soldé le 2026-10-23 (REQ-24, REQ-25) | [REQ-24, REQ-25](reference/processus/gestion-des-demandes.md) |
| ~~F5~~ | Configuration | ~~Import en masse, attributs par type de CI, exactitude de la CMDB~~ — soldé le 2026-11-04 : import et attributs faits le 2026-10-23, exactitude de la CMDB le 2026-10-23 ([#124](https://github.com/tafarina-project/tafarina/issues/124), CFG-32), CI à vérifier dans la console le 2026-11-03 ([#125](https://github.com/tafarina-project/tafarina/issues/125)) | [CFG-16, CFG-30](reference/processus/gestion-de-la-configuration.md) |
| ~~F7~~ | Tous | ~~Pièces jointes, notifications par courriel~~ — soldé le 2026-10-23 (indexation des pièces jointes à arbitrer : RAG-12) | [SOC-22, SOC-25](reference/regles-metier.md#8-notifications) |
| ~~F8~~ | Connaissances, Incidents | ~~Suggestion d'articles et cas similaires dès la saisie, relier en un clic~~ — soldé le 2026-10-21 | [INC-19](reference/processus/gestion-des-incidents.md), [RAG-09, RAG-11](reference/recherche.md) |
| ~~F11~~ | Incidents, sécurité | **Déclarations réglementaires** des incidents cyber (NIS 2 : alerte précoce 24 h, notification 72 h, rapport final ; RGPD : 72 h) : lot 2 fait le 2026-10-21 (qualification de l'incident, déclarations, échéances, console, notifications, respect des délais)  ; modèle de contenu par régime et indicateurs faits le 2026-10-23 — soldé | [DRG-08, DRG-21, DRG-22](reference/processus/declarations-reglementaires.md) |
| ~~F12~~ | Conformité | **Abandonné le 2026-12-05**, remplacé par le ✅ **référentiel NIS 2 configurable** (fait le même jour, #507) : structure importable en CSV ou XLSX qui remplace le ReCyF embarqué, niveaux par exigence réglés par l'Admin, maturité par niveaux ([ADR-0028](decisions/adr-0028-referentiel-nis2-configurable.md), NIS-26 à NIS-28). Projet initial : ~~**Évaluations sur référentiels définis par l'Admin** (ex. CR-CMM, ISO 27002) : l'Admin importe un référentiel en CSV depuis sa console en choisissant les colonnes (domaine ou pratique, niveau, identifiant, question, preuve attendue) et règle l'échelle (ex. Implémenté = 1, Partiel = 0,5, Non = 0 ; un niveau n'est atteint que si tous ses points de contrôle et ceux des niveaux inférieurs sont implémentés). Le contenu est importé par l'organisation et **jamais versionné** dans le dépôt, même logique que l'[ADR-0012](decisions/adr-0012-referentiel-nis2-structure-versionnee-texte-importe.md) : CR-CMM est sous licence CC BY-NC 4.0, usage interne libre, œuvre dérivée ou revente soumises à l'accord écrit de ses auteurs (vérifié le 2026-10-12). Place : espace Conformité, registre commun « Évaluations » ([ADR-0027](decisions/adr-0027-navigation-en-espaces.md))~~ | [NIS-26 à NIS-28](reference/processus/conformite-nis2.md#5-règles-de-gestion) ; spécifié le 2026-11-24, retiré le 2026-12-05 : [REF](reference/processus/evaluations-referentiels-importes.md), REF-01 à REF-15 ; [ADR-0025](decisions/adr-0025-referentiels-de-conformite-importes.md) |
| F13 | Configuration, Sécurité | **Découverte automatique du SI et CMDB augmentée** (phases 1 et 2, console de staging, Shadow IT et obsolescence faites le 2026-10-19, bannières, constructeur par préfixe MAC, SNMP v3, interfaces, inventaire SSH, hyperviseurs, flux réseau et WinRM le 2026-10-19 ; [agent d'inventaire](reference/agent-d-inventaire.md) et preuves NIS 2 le 2026-12-07 : chantier soldé) : approche hybride (agentless & agent léger), balayage IP / ICMP sweep, fingerprinting, lecture de l'annuaire (AD / LDAP / Entra ID), cartographie des dépendances, protocoles standard (ICMP/ARP, SNMP v2c/v3, WMI/WinRM, SSH, REST), Credentials Vault, zone de staging et réconciliation, détection Shadow IT et alignement NIS 2 (ReCyF) | [Chantier F13](#découverte-automatique-et-cmdb-augmentée-f13) |
| F14 | Incidents, Configuration, socle | ✅ **Fonctionnalités optionnelles**, exécutées hors de l'API (un conteneur commun, le serveur MCP à part), activées par l'Admin : tri assisté des tickets, CMDB assistée (modèle de langage dans le SI ou hébergé), serveur MCP en lecture seule. **Avant la version stable** (décision du 2026-11-23) ; 60 règles faites et mise en avant le 2026-11-24 ([#426](https://github.com/tafarina-project/tafarina/issues/426)) | [Chantier F14](#fonctionnalités-optionnelles-f14) |
| F15 | Toutes les pratiques, socle | ✅ **Contenu des pages** : navigation en espaces, puis saisie protégée et accessibilité de la fiche, console, registre commun et déclaration d'un incident, files de décision, jetons d'accès et corrections rapides, fiche cible, captures. Décidé le 2026-11-30 après une revue de l'interface page par page (94 constats) ; sept étapes livrées du 2026-11-30 au 2026-12-01 ; les constats restants, ouverts en issues ([#472](https://github.com/tafarina-project/tafarina/issues/472) à [#482](https://github.com/tafarina-project/tafarina/issues/482)), traités le 2026-12-05 sauf #478 | [Chantier F15](#contenu-des-pages-f15) |
| F16 | Socle, toutes les pratiques | ✅ **Organisation** : nom, nom court, logo, message de connexion et contact du support réglés par l'Admin, en co-marquage avec Tafarina ; un fuseau de l'organisation pour « aujourd'hui », les retards, le reporting, l'affichage et la saisie des heures, les services sans fuseau, la découverte et le résumé quotidien. Décidé, spécifié et fait le 2026-12-07 (heure, puis identité) ; l'identité réglementaire viendra avec un besoin réel | [Chantier F16](#organisation-f16) |
| F17 | Connaissances, Incidents, Problèmes | 🔜 **Rédaction assistée** : fonctionnalité optionnelle du conteneur `features` ; à la demande, le brouillon d'un article de connaissance tiré d'un incident résolu, ou de la revue d'un incident majeur dans la description du problème relié ; rendu en proposition, visible du seul demandeur, jamais recalculé ; références, dates, heures et nombres vérifiés dans les sources ; mesurée et calibrée comme la CMDB assistée. Décidée et spécifiée le 2026-12-07 ; code commencé le 2026-12-08 (étapes 1 à 3 : l'API, le conteneur, l'interface) | [Chantier F17](#rédaction-assistée-f17) |
| F19 | Configuration, Niveaux de service, Conformité NIS 2 | ✅ **Cartographie de la CMDB et résilience** : carte en trois tiers (Tier 2 Métier, Tier 1 Applications et données, Tier 0 Infrastructure et composants techniques) d'un service, d'un CI ou de la CMDB filtrée, dessinée par React Flow ; type de CI « Données » et relations *Possède*, *Lit*, *Écrit* ; RTO et RPO cibles des services ; dégradation de proche en proche, composants critiques, simulation d'une panne ; fiche de reconstruction par CI, ordre en vagues, durée estimée par le chemin critique, tests de restauration ; preuve NIS 2 calculée. Proposé, spécifié et fait le 2026-12-09 (21 règles) ; mise en avant le 2026-12-10, pilier NIS 2 (README, produit, Soutenir) | [Chantier F19](#cartographie-de-la-cmdb-et-résilience-f19) |
| F20 | Continuité des services, Configuration, Niveaux de service, Incidents, Conformité NIS 2 | 🔜 **Gestion de la continuité des services** : un outil pour piloter la capacité de reconstruction à partir de l'existant. Niveau de préparation par service (0 à 5, calculé) et **indice de capacité de reconstruction** (0 à 100) à la formule affichée, objectif, priorités et simulation, poste de pilotage en direct, relevé hebdomadaire ; exercices de reprise et de crise (programme annuel, formats mesurés ou sur table, tests de restauration enregistrés, constats suivis, retour d'expérience) ; **conduite en direct** d'une reconstruction, en exercice ou après un incident majeur (plan d'exécution, étapes chronométrées, reprise prononcée par le métier, reprise projetée face au RTO, journal, saisie après coup) ; couverture à 12 mois et preuve à confirmer après un changement ; préparation (27 points, dossier hors ligne) ; assistance optionnelle (trois brouillons, un outil MCP) ; preuve de la résilience enrichie. Proposé et spécifié le 2026-12-18 (#735, #736), révisé le même jour (40 règles) | [Chantier F20](#gestion-de-la-continuité-des-services-f20) |
| Mobile | Incidents, puis demandes, problèmes et changements | 🔜 **Application mobile** [Tafarina Mobile](https://github.com/tafarina-project/tafarina-mobile), dépôt à part : incidents (registre, vues, filtres et tri, fiche, déclaration, modification, affectation, statuts, majeur, liens, historique), demandes de service (soumission, traitement, tâches, requalification, satisfaction), statuts des problèmes et des changements, articles, éléments de configuration et services en lecture, notifications, indicateurs, recherche, choix du serveur, filtres gardés, épinglés et récents, listes de la console, personnes et équipes, tablettes, thèmes clair et sombre faits le 2026-12-12 ; restent les essais sur appareil, ce qui demande un module natif (pièces jointes, mode hors ligne, biométrie), l'accessibilité éprouvée, la publication dans les magasins. Client de l'API : une règle de gestion reste dans l'API, jamais dans le mobile, et l'API n'évolue pas pour lui (décision du 2026-12-12 : pas de notifications push) | [Feuille de route du mobile](https://github.com/tafarina-project/tafarina-mobile/blob/main/docs/ROADMAP.md) (en anglais) |

Ces chantiers sont décidés : leurs règles sont écrites et classées en lots (sauf l'application
mobile, dont la feuille de route vit dans son dépôt)
([plan d'implémentation du lot 1](reference/processus/readme.md#plan-dimplémentation-conseillé--lot-1)).

### Découverte automatique et CMDB augmentée (F13)

Ce chantier introduit le moteur de découverte automatique hybride pour alimenter la CMDB,
historiquement hors périmètre. Il s'appuie sur la sobriété (non-intrusivité, limitation de
bande passante), une zone de staging (tampon et réconciliation avant injection en production),
un coffre-fort d'identifiants chiffré (Credentials Vault), la cartographie des dépendances
et l'alignement NIS 2 (détection du Shadow IT et de l'obsolescence selon le ReCyF de l'ANSSI).
Modèle à 3 niveaux et architecture de la découverte : [§ 3.1](reference/processus/gestion-de-la-configuration.md#31-modèle-à-trois-couches) et [§ 4.2](reference/processus/gestion-de-la-configuration.md#42-découverte-et-sas-de-staging) de la pratique Configuration.

#### Principes directeurs

- **Non-intrusivité et sobriété** : scans asynchrones légers, limitation de bande passante (`SemaphoreSlim`, throttling configurable) pour préserver les équipements critiques et le réseau.
- **Approche hybride (Agent / Sans agent)** : priorité à l'agentless (ICMP, SNMP, WMI/WinRM, SSH, LDAP) pour un déploiement immédiat sans friction ; agent léger autonome pour les postes que la découverte sans agent n'interroge pas, sur le réseau de l'organisation seulement (sur site ou par son VPN ; décision du 2026-12-05).
- **Vision « Single Source of Truth » (SSOT)** : réconciliation centralisée rattachant directement les CI découverts aux incidents, problèmes, changements et services ITIL.
- **Traçabilité et conformité NIS 2** : identification du Shadow IT, détection des logiciels/OS obsolètes, et alimentation directe des preuves du Référentiel Cyber France (ReCyF ANSSI).

**Reprise décidée le 2026-10-19** : finir la phase 2 d'abord (bannières SSH et HTTP,
constructeur par préfixe MAC, SNMP v3, `ifTable`) ; SNMP v3 avec la bibliothèque
`Lextm.SharpSnmpLib` (licence MIT, la cryptographie USM n'est pas réécrite) ; base OUI
**importée par l'Admin** depuis le fichier public de l'IEEE, rien de tiers versionné (même
logique que l'[ADR-0012](decisions/adr-0012-referentiel-nis2-structure-versionnee-texte-importe.md)). Phase 2 terminée le 2026-10-19 (CFG-49 à CFG-51).

**Phase 3, décidée le 2026-10-19** : livrée dans l'ordre SSH (inventaire Linux/Unix),
hyperviseurs (Proxmox VE et VMware vCenter, relation « Héberge »), cartographie des flux, puis
WinRM ; API cloud reportées. Clé d'hôte SSH en confiance au premier contact (clé changée
refusée jusqu'à acceptation par l'Admin) ; relations déduites **proposées** au gestionnaire,
jamais créées seules (même logique que le sas, CFG-40). Inventaire SSH fait le 2026-10-19
(CFG-52, CFG-53) ; hyperviseurs et relation « Héberge » proposée le 2026-10-19 (CFG-54, CFG-55) ; flux réseau le 2026-10-19 (CFG-56) ; WinRM le 2026-10-19 (CFG-57), **à valider sur un Windows réel** (aucun Windows au laboratoire) ; phase 3 terminée, API cloud reportées.

#### Plan de mise en œuvre par phases

| Phase | Intitulé | Description technique et livrables | Statut |
|---|---|---|---|
| **Phase 1** | **Socle de données, Credentials Vault & Directory Sync** | • Identification technique (IP, MAC, système), portefeuille applicatif (CFG-43, CFG-48) et actifs matériels (CFG-44) en colonnes dédiées ; CPU, RAM et autres attributs avec CFG-16.<br/>• Coffre d'identifiants chiffré AES-256-GCM, clé hors base (`DiscoveryCredentials` : comptes de service Windows, clés SSH, communautés SNMP).<br/>• Collecteur de l'annuaire, à part de `LdapService`, pour les ordinateurs du domaine (`objectCategory=computer`, recherche paginée).<br/>• Sas de staging (`DiscoveredAssets`) et moteur de réconciliation initiale (règles de matching par n° de série, MAC, FQDN). | ✅ (attributs génériques CFG-16 : lot 3) |
| **Phase 2** | **Découverte réseau & SNMP (Agentless)** | • Ordonnanceur de découverte (`DiscoveryJob` : plages IP / CIDR, fréquence et fenêtre hors heures de bureau).<br/>• Moteur de balayage réseau (Ping ICMP sweep, sondes TCP ciblées) et empreinte passive (OUI MAC, TTL, bannières HTTP/SSH).<br/>• Collecte SNMP v2c/v3 (MIB-II, `sysDescr`, `ifTable` pour commutateurs, routeurs, pare-feu, NAS, imprimantes). | ✅ (bannières, OUI MAC, SNMP v3 et `ifTable` : CFG-49 à CFG-51) |
| **Phase 3** | **Inventaire approfondi & Cartographie des dépendances** | • Connecteurs d'administration authentifiés : SSH (Linux/Unix) et WMI/WinRM (Windows) pour inventaire complet (OS, logiciels installés, services actifs).<br/>• Connecteurs REST pour hyperviseurs et Cloud (VMware, Proxmox, AWS/Azure).<br/>• Cartographie automatique des dépendances (*Dependency Mapping*) : déduction des relations *« Héberge »* (hyperviseur $\rightarrow$ VM) et *« Se connecte à »* / *« Dépend de »* (analyse des flux et ports d'écoute actifs). | ✅ SSH, Proxmox VE, vCenter, « Héberge » et flux proposés, WinRM à valider sur Windows réel (CFG-52 à CFG-57) ; 🔜 cloud |
| **Phase 4** | **Agent nomade, Alignement NIS 2 & Console de Staging** | • Agent léger autonome pour les postes du réseau de l'organisation, sur site ou par son VPN (décision du 2026-12-05 : aucune exposition hors du réseau ; jeton d'enrôlement par périmètre échangé contre une identité d'agent, `POST /api/agent/report`).<br/>• Détection automatique du Shadow IT (actifs réseau non répertoriés) et de l'obsolescence (corrélation EOL) alimentant le module `ComplianceAssessment` (ReCyF Objectifs 4, 5, 6).<br/>• Interface utilisateur React : console de staging, tableau de réconciliation (diff avant/après) et validation par le Gestionnaire de configuration. | ✅ console de staging, Shadow IT, obsolescence, tableau de bord, API de l'agent (CFG-58 à CFG-62, #509), preuves NIS 2 (NIS-25, #510) [exécutable de l'agent](reference/agent-d-inventaire.md) (CFG-63) et distribution des binaires avec chaque release ([CFG-64](reference/processus/gestion-de-la-configuration.md#5-règles-de-gestion)), spécifiés le 2026-11-24 ([ADR-0026](decisions/adr-0026-agent-d-inventaire-nomade.md)) |

**Lot 1** : terminé le 2026-10-13 (étapes 1 à 6, périmètres compris, NIS-18) ; RAG-10
(calibrage de la recherche) le 2026-11-09, plancher 0,47. **Lot 2** : terminé le 2026-10-21 ([déclarations réglementaires](reference/processus/declarations-reglementaires.md)
F11 comprises) ; restent les règles 🔜 du lot 3.

### Fonctionnalités optionnelles (F14)

**Décidé le 2026-11-23** ([ADR-0023](decisions/adr-0023-fonctionnalites-optionnelles-et-modele-de-langage.md),
[ADR-0024](decisions/adr-0024-serveur-mcp-conteneur-separe-lecture-seule.md)) : trois
fonctionnalités optionnelles, **hébergées et exécutées hors de l'API** : le tri assisté, la
CMDB assistée et toute fonctionnalité future dans un **conteneur commun** (`features`), le
serveur MCP dans le sien (`mcp`) ; activées ou coupées par l'Admin ; à livrer **avant la
version stable**, qui attend F14. **Livré le 2026-11-24** : les 60 règles, puis la mise en avant. Le service d'embeddings reste à part : la recherche,
fonction de base, en dépend. Spécification, 60 règles en lot 3 : [fonctionnalités optionnelles](reference/fonctionnalites-optionnelles.md)
(OPT : activation, contrat entre l'API et le conteneur des fonctionnalités, modèle de langage),
[tri assisté des tickets](reference/tri-assiste-des-tickets.md) (TRI),
[CMDB assistée](reference/cmdb-assistee.md) (CMA), [serveur MCP](reference/serveur-mcp.md) (MCP).

#### Organisation du code

L'API garde le socle (activation, propositions, port interne) ; le calcul des
fonctionnalités vit dans deux projets .NET à part, construits chacun en image.

```
backend/
├── Core/
│   ├── Features/                       # registre, activation, garde [RequiresFeature], GET /api/features,
│   │                                   # port interne : jetons de conteneur, fil d'événements (OPT-01 à OPT-13)
│   ├── Proposals/                      # propositions, décision, origine au journal d'audit (OPT-08, OPT-14, OPT-15, OPT-17)
│   ├── Platform/                       # + réglages du modèle de langage, à côté du SMTP (OPT-20, OPT-22, OPT-23)
│   └── Auth/                           # + jetons d'accès personnels (MCP-03, MCP-04)
└── Modules/<Pratique>/Controllers/     # + lectures internes et routes minces de la pratique
                                        #   (relais des suggestions, analyses demandées, convention de nommage)
features/                               # hors de l'API
├── Tafarina.Features/                    # conteneur features, commun aux fonctionnalités présentes et futures
│   ├── Host/                           #   client du port interne, curseur d'événements, une file
│   │                                   #   par fonctionnalité, activation lue dans l'API
│   ├── LanguageModel/                  #   connecteur, pseudonymisation, validation de schéma (OPT-20 à OPT-28)
│   ├── TicketTriage/                   #   tri assisté des tickets (TRI)
│   └── AssistedCmdb/                   #   CMDB assistée (CMA)
└── Tafarina.Mcp/                         # conteneur mcp (MCP), sans jeton propre ni port interne
frontend/src/
├── core/
│   ├── features.js                     # fonctionnalités activées, lues par le registre (OPT-04)
│   ├── pages/admin/                    # + Fonctionnalités optionnelles, Modèle de langage
│   └── components/                     # + encadré commun des propositions
└── modules/
    ├── incident-management/            # + suggestions, bandeau « Panne probable »
    └── service-configuration-management/  # + CMDB assistée, aide au sas
tests/
├── Tafarina.Api.Tests/                   # socle : activée et coupée, port interne, propositions, jetons
└── Tafarina.Features.Tests/              # conteneurs, contre une API simulée et un faux serveur de modèle
```

Compose : profils `fonctionnalites` (conteneur `features`) et `mcp`, un jeton pour le
conteneur `features`, `/mcp` relayé par nginx ; les deux images sont publiées en `edge`
comme les autres. Une fonctionnalité future est un dossier de plus dans
`Tafarina.Features`, sans image ni profil de plus.

#### Étapes

Suivi : [#362](https://github.com/tafarina-project/tafarina/issues/362) et ses sous-issues ; chaque issue d'étape
propose un découpage en PR de 10 fichiers au plus. Une issue **assignée** est bloquée par la
dépendance qu'elle cite, et désassignée à sa fusion. Une PR par étape ou par sous-partie, sa documentation dans la même PR (règles 🔜 → ✅, référence, journal,
note du journal des versions), ses tests **activée et coupée**. Toutes touchent des
chemins sensibles (migrations, `Program.cs`, authentification, compose) : fusion par le
mainteneur. Les étapes 2 et 6 ajoutent un projet et une image à la CI : étiquette
`outillage`, posée par le mainteneur.

| Étape | Contenu | Règles | Statut |
|---|---|---|---|
| 1 ([#363](https://github.com/tafarina-project/tafarina/issues/363)) | Socle : registre, Administration › Fonctionnalités optionnelles, `GET /api/features`, garde des routes, origine au journal d'audit | OPT-01 à OPT-08 | ✅ 2026-11-23 |
| 2 ([#364](https://github.com/tafarina-project/tafarina/issues/364)) | Contrat : port interne, jeton du conteneur, fil d'événements, lectures, propositions et décision ; conteneur `features` (hôte, sans fonctionnalité) | OPT-10 à OPT-17 | ✅ 2026-11-23 (2a à 2c ; conteneur `features` et profil `fonctionnalites` du compose ; OPT-13, lectures internes, avec les étapes 3 et 5) |
| 3 ([#365](https://github.com/tafarina-project/tafarina/issues/365)) | Tri assisté des tickets dans le conteneur `features` : vote, impact, corrélation par règles et par le sens, panne probable, interface, jeu d'essai | TRI-01 à TRI-14 | ✅ 2026-11-23 (3a à 3e, #377 à #391 : lectures internes, vote, impact, corrélation, pannes probables, interface, mesure, réglages, conservation, mode démonstration, calibrage de TRI-12) ; mise en avant le 2026-11-24 ([#426](https://github.com/tafarina-project/tafarina/issues/426)) |
| 4 ([#366](https://github.com/tafarina-project/tafarina/issues/366)) | Modèle de langage : réglages, emplacement, pseudonymisation, validation, essai, trace | OPT-20 à OPT-28 | ✅ 2026-11-24 (4a réglages côté API, 4b connecteur dans le conteneur, 4c essai, trace et page) |
| 5 ([#367](https://github.com/tafarina-project/tafarina/issues/367)) | CMDB assistée dans le conteneur `features` : analyses, propositions, fusion, aide au sas, convention de nommage, jeu d'essai | CMA-01 à CMA-12 | ✅ 2026-11-24 (5a ✅ #399 à #404, analyses, Renommer, Normaliser, Reclasser, convention de nommage, file des propositions et page ; 5b ✅ #406, #407, fusion et doublons ; 5c ✅ #411, #415, relier, criticité, aide au sas ; 5d ✅ #421, #423, mesure, réglages, jeu d'essai mesuré sur qwen2.5:7b) ; mise en avant le même jour ([#426](https://github.com/tafarina-project/tafarina/issues/426)) |
| 6 ([#368](https://github.com/tafarina-project/tafarina/issues/368)) | Conteneur `mcp` : jetons personnels, outils de lecture, limites | MCP-01 à MCP-09 | ✅ 2026-11-24 (6a, #418 et #419 : jetons d'accès personnels, API et pages ; 6b-1 et 6b-2, #422 : conteneur `mcp`, six outils de lecture, marquage, limites, journal ; 6b-3 : image `s-aloha-mcp`, profil `mcp` du compose, `/mcp` dans nginx, CI, Recette) ; mise en avant le même jour ([#426](https://github.com/tafarina-project/tafarina/issues/426)) |

**Mode démonstration** (décidé le 2026-11-23, [ADR-0009](decisions/adr-0009-mode-demonstration-public.md)) :
il démarre le conteneur `features` avec le **seul tri assisté** activé, qui ne demande pas
de modèle de langage ; la CMDB assistée et le serveur MCP y restent coupés. Fait le 2026-11-23
(#365, 3e) : le chargeur active le tri et charge son jeu d'essai, dont une panne probable.

**Mise en avant** (décision du 2026-11-23) : le tri assisté des tickets, la CMDB assistée
et le serveur MCP sont les trois fonctionnalités que Tafarina met en avant dans toutes ses
présentations et pages ; la connexion à l'Active Directory n'y est plus qu'un prérequis
d'intégration en entreprise. README, produit et page Soutenir le disent depuis le
2026-11-23, en annonçant les trois fonctionnalités pour la première version stable. À la
livraison de chacune (étapes 3, 5 et 6) : retirer cette annonce, ajouter son bloc à la page de
connexion (qui ne présente que des fonctionnalités existantes), ses captures en tête de
l'aperçu du README, et refaire l'image de partage du dépôt. **Fait le 2026-11-24**
([#426](https://github.com/tafarina-project/tafarina/issues/426)) pour le README (annonces retirées,
feuille de route allégée), le produit, la page Soutenir et la page de
connexion, dont les quatre blocs sont désormais les trois fonctionnalités assistées et la
console, puis les captures en tête de l'aperçu (saisie et panne probable du tri, propositions de
la CMDB assistée, jetons du serveur MCP, prises sur l'environnement d'essai) et l'image de
partage, téléversée comme aperçu social du dépôt le même jour.

### Contenu des pages (F15)

**Décidé le 2026-11-30.** Après la refonte de la navigation en espaces
([#446](https://github.com/tafarina-project/tafarina/pull/446), [ADR-0027](decisions/adr-0027-navigation-en-espaces.md)), une revue de l'interface page par page a
relevé **94 constats**, dont 15 de gravité haute, 41 moyenne et 38 basse
([audit du 2026-11-30](archives/audit-contenus-2026-11-30.md) ; les numéros ci-dessous y
renvoient). Les constats graves se concentrent sur quatre zones, qui touchent presque toutes
les pages :
- la fiche commune et son formulaire (38, 39, 40, 44, 46) ;
- le registre commun (11, 12) ;
- la console (1, 2) ;
- les files de décision (22, 26).

Cinq pages ont été maquettées, deux variantes au plus chacune. Le mainteneur a retenu la
recommandation : **la variante la plus complète partout**. Pour la fiche, la cible (en-tête
d'action, boutons de transition, colonne de contexte) se livre **après** une première étape qui
protège la saisie et rend la fiche accessible. Les **captures** de `docs/screenshots` se
refont à la fin (étape 7), une fois les pages revues.

#### Étapes

Suivi : [#448](https://github.com/tafarina-project/tafarina/issues/448) et ses sous-issues, une par étape
([#449](https://github.com/tafarina-project/tafarina/issues/449) à [#455](https://github.com/tafarina-project/tafarina/issues/455)).
Dans l'ordre de livraison ; une étape commence quand la précédente est fusionnée, sauf
mention contraire. Estimation d'ensemble : trois à quatre semaines.

| Étape | Contenu | Constats | Estimation | Statut |
|---|---|---|---|---|
| 0 | **Navigation en espaces** : rail, panneau contextuel, palette « Aller à », « + Nouveau », compteurs des files, épinglés et récents ; libellés « Gestion des services IT », « Amélioration continue », « Évaluations », « Conformité » | menu ; 16 et 74 en partie, 85 | — | ✅ 2026-11-30 ([#446](https://github.com/tafarina-project/tafarina/pull/446), [ADR-0027](decisions/adr-0027-navigation-en-espaces.md)) |
| 1 | **Saisie protégée et accessibilité** de la fiche commune. 1a : libellés associés aux champs (`htmlFor`, `aria-required`), pièce jointe au clavier, noms accessibles des boutons de retrait. 1b : la saisie survit aux actions des encadrés, garde avant de quitter une fiche modifiée, encadrés urgents (panne probable, propositions, échéances légales) au-dessus du formulaire. 1c : champs filtrés par statut, règles repliées, onglets comptés, raccourcis de transition qui préremplissent le statut et signalent les champs requis | 39, 40, 42, 43, 44, 45, 46, 47, 49, 55, 57, 64 ; 38 en partie | 2 à 3 jours, 3 PR | ✅ 2026-11-30 (1a [#456](https://github.com/tafarina-project/tafarina/pull/456), 1b [#457](https://github.com/tafarina-project/tafarina/pull/457), 1c [#458](https://github.com/tafarina-project/tafarina/pull/458)) |
| 2 | **Console**. 2a (API) : cinq lignes au plus par liste avec leur total, pannes probables du tri assisté dans « Urgent », propositions de la CMDB assistée dans « Décisions » (fonctionnalités activées), un incident compté une seule fois. 2b (interface) : relances en tableau, une ligne par motif ; console vide qui propose de déclarer, de demander, de chercher ; date calculée au rendu | 1 à 6 | 1 à 2 jours, 2 PR | 2a ✅ 2026-11-30 (listes plafonnées et totaux à la demande, pannes probables, propositions de la CMDB assistée, incident compté une fois) ; 2b ✅ 2026-12-01 (cinq lignes et « Voir les N », relances en tableau, console vide qui propose les gestes de départ) |
| 3 | **Registre commun et déclaration d'un incident**. 3a (API) : registre paginé, total rendu. 3b : lignes en vrais liens, filtres, recherche et page dans l'adresse, squelette de chargement, champs libellés, référence sur une ligne ; vues prédéfinies des incidents (mes incidents, non pris en charge, SLA en risque, majeurs) dans le panneau. 3c : page de déclaration en deux colonnes, le tri assisté en face des champs, « rattacher » proposé avant de créer un doublon | 11 à 17, 51 | 2 à 3 jours, 3 PR | ✅ 2026-12-01 (registre paginé avec son total, filtres et page dans l'adresse, lignes en liens, squelette ; vues des incidents dans le panneau ; déclaration en deux colonnes, « rattacher » à la même panne) |
| 4 | **Files de décision**. 4a : CMDB assistée, la file d'abord (lancement en panneau, historique replié), tout sélectionner, filtres par tâche, périmètre et CI, décisions par lot verrouillées avec progression, mesure en une ligne. 4b : sas de staging, décisions par lot (API et règle nouvelles), vue filtrée et paginée par l'API, proposition de la CMDB assistée dans la liste. 4c : fiche d'un actif, « … et passer au suivant », preuves à côté de la décision | 22 à 24, 26 à 29, 67, 68 | 3 à 4 jours, 3 PR | ✅ 2026-12-01 (CMDB assistée : la file d'abord, filtres, lot verrouillé avec progression ; sas filtré et paginé par l'API avec la proposition assistée, décisions par lot ; actif suivant, preuves à côté de la décision) |
| 5 | **Jetons d'accès et corrections rapides**. 5a : mise en route du serveur MCP en trois étapes (créer, configurer avec un exemple prérempli, vérifier par la dernière utilisation), « Copier » qui confirme, erreurs annoncées. 5b et suivantes : prérequis des fonctionnalités optionnelles en tête de page (78, 79) ; changement de clé SSH ou de certificat dans « Urgent » et en notification (75) ; retour à la page demandée après la connexion et erreur annoncée (83, 84) ; catalogue de demandes en cartes « Demander » (34) ; calendrier des changements navigable, gels posés sur les semaines (32, 33) ; questionnaire « sans réponse » (61) ; composant de message et boîte de confirmation communs (88, 92) ; identifiants de règle retirés des textes affichés (25, 94) | 72 à 74 ; 25, 32 à 34, 61, 75, 78, 79, 83, 84, 88, 92, 94 | 1 jour, puis environ 5 jours | ✅ 2026-12-01 (5a à 5c : mise en route du serveur MCP en trois étapes, message et boîte de confirmation communs, états et prérequis des fonctionnalités optionnelles en tête ; 5d à 5i : clé d'hôte changée en console et notification, retour à la page demandée, catalogue en cartes, calendrier navigable avec les gels, questionnaire qui aide à finir, textes sans identifiant de règle) |
| 6 | **Fiche cible**, pratique par pratique (incident, puis déclaration, demande, changement, les autres ensuite) : en-tête d'action, transitions en boutons nommés dont chacun ouvre une boîte qui ne demande que ses champs, transition forcée de l'Admin dans « Plus », informations en lecture par blocs avec « Modifier » par bloc, colonne de contexte (tri, même panne, cause sous-jacente, cas similaires), ouverture sur l'onglet utile (Lecture, Questionnaire, Tableau) ; déclaration réglementaire avec compte à rebours, frise des étapes légales et « Marquer comme envoyée » avec l'aperçu du contenu figé. La fiche d'un problème rejoint d'abord la fiche commune | 38, 41, 48, 50, 52, 53, 58, 60, 63, 65, 66, 70 | 5 à 8 jours | ✅ 2026-12-01 (toutes les pratiques : étapes en boutons nommés et leurs boîtes, « ⋯ Plus », blocs en lecture, colonne de contexte, onglet utile ; déclaration : temps restant, frise, envoi avec le contenu figé ; problème sur la fiche commune) |
| 7 | **Captures et mise en avant** : `docs/screenshots` (29 captures) et image de partage refaites, aperçu du README. Les captures du tri assisté et de la CMDB assistée demandent les embeddings et un modèle de langage | — | 1 jour | ✅ 2026-12-01 (29 captures et image de partage prises sur l'environnement d'essai à jour de `main`, les trois fonctionnalités assistées activées ; deux défauts vus en route et corrigés : onglets d'une fiche avec colonne de contexte, suggestions du tri sous les cas similaires, [#469](https://github.com/tafarina-project/tafarina/pull/469) ; mise en page des fonctionnalités optionnelles signalée par le mainteneur, [#471](https://github.com/tafarina-project/tafarina/pull/471)) |

**Constats restants**, hors des étapes, revus le 2026-12-01 sur `main` après l'étape 7 et
ouverts en issues :
- **traités le 2026-12-05** : registre des problèmes et actions correctives, 18 à 21
  ([#473](https://github.com/tafarina-project/tafarina/issues/473), PR [#487](https://github.com/tafarina-project/tafarina/pull/487)) ; modèles de changement standard, 36, 37 ([#474](https://github.com/tafarina-project/tafarina/issues/474), [#488](https://github.com/tafarina-project/tafarina/pull/488)) ;
  rangement des fiches, 56, 59, 62, 71 ([#475](https://github.com/tafarina-project/tafarina/issues/475), [#489](https://github.com/tafarina-project/tafarina/pull/489)) ; onglets, 90 ([#477](https://github.com/tafarina-project/tafarina/issues/477), [#490](https://github.com/tafarina-project/tafarina/pull/490)) ;
  chargements, 89 ([#476](https://github.com/tafarina-project/tafarina/issues/476), [#491](https://github.com/tafarina-project/tafarina/pull/491)) ; qualité des fonctionnalités assistées dans le reporting, 10
  ([#472](https://github.com/tafarina-project/tafarina/issues/472), [#492](https://github.com/tafarina-project/tafarina/pull/492), REP-70, TRI-15, CMA-13, décision du 2026-12-05 : restreinte aux périmètres
  gérés) ; inventaire, 30, 31 ([#480](https://github.com/tafarina-project/tafarina/issues/480), [#493](https://github.com/tafarina-project/tafarina/pull/493)) ; reporting, 7 à 9 ([#479](https://github.com/tafarina-project/tafarina/issues/479), [#494](https://github.com/tafarina-project/tafarina/pull/494)) ;
  réglages, 76, 81, 82 ([#481](https://github.com/tafarina-project/tafarina/issues/481), [#495](https://github.com/tafarina-project/tafarina/pull/495)) ; cohérence des statuts, des dates et des styles, 87, 91,
  93 ([#482](https://github.com/tafarina-project/tafarina/issues/482), [#496](https://github.com/tafarina-project/tafarina/pull/496)). Les quatre `good first issue` ont été traitées aussi (décision du
  2026-12-05) ;
- **traités le 2026-12-09** : libellés NIS 2, 6, 62, 77 ([#478](https://github.com/tafarina-project/tafarina/issues/478), fermée le 2026-12-09 par [#533](https://github.com/tafarina-project/tafarina/pull/533)) ; F12 abandonné le 2026-12-05, la page garde le titre « Référentiel NIS 2 » ;
- **réglés par les étapes 5 et 6** : 35 (colonnes de gestion du catalogue réservées aux
  gestionnaires), 54 (fiche du problème en lecture par blocs), 69 et 80 (boîte de confirmation
  commune) ;
- **tranché le 2026-12-01** : 86, la page de connexion présente les trois fonctionnalités assistées
  même coupées : assumé, c'est une page de présentation (mise en avant décidée le 2026-11-23).

#### Règles du chantier

- **Une PR par sous-partie** (1a, 1b…), sa documentation dans la même PR : la référence de
  l'interface (`docs/reference/frontend.md`), les règles de la pratique touchée, le journal,
  une note du journal des versions. Un constat corrigé est cité par son numéro dans la PR et
  le journal.
- **Tests** : chaque comportement nouveau a son test d'interface ; une route nouvelle ou
  modifiée a son test d'API. Accessibilité vérifiée au clavier et au lecteur d'écran sur la page
  touchée : libellés, focus, rôles, contraste de 4,5:1.
- **Pas de page vide**, et une fonctionnalité assistée n'apparaît qu'activée.
- **Les contrats de l'API ne cassent pas leurs clients** : l'application mobile et le serveur
  MCP lisent les registres. La pagination de l'étape 3a garde le corps de la réponse (un
  tableau) et rend le total à part ; à confirmer dans la PR de l'étape.
- **Règles nouvelles** écrites avant le code, dans la même PR : blocs de la console (étape 2,
  [règles métier § 2](reference/regles-metier.md#2-consoles-par-rôle)), décisions par lot du sas
  (étape 4b), alerte de changement de clé (étape 5).
- Pour les agents cloud, les règles de découpage de F14 s'appliquent : 10 fichiers au plus par
  PR, documentation comprise.

### Organisation (F16)

**Décidé le 2026-12-07.** Tafarina n'avait pas de notion d'organisation : son nom écrit en dur
(titre, panneau, page de connexion, objet des courriels), aucun logo, et le temps pris à quatre
sources qui ne s'accordent pas — « aujourd'hui » en UTC côté serveur (une vingtaine d'appels),
l'affichage au fuseau du navigateur (les dates sans heure comprises, donc la veille à l'ouest de
Greenwich), un service sans fuseau en UTC, la découverte par une variable d'environnement. Le
résumé quotidien part 24 heures après le précédent, à une heure qui dérive.

Décisions du mainteneur ([ADR-0029](decisions/adr-0029-identite-et-heure-de-l-organisation.md)) :
co-marquage (le lien « Code source · AGPLv3 » ne se règle pas) ; les heures au fuseau de
l'organisation pour tous les utilisateurs ; un service sans fuseau suit celui de l'organisation ;
sans nom ni logo réglés, rien ne change à l'écran ; l'identité réglementaire (raison sociale,
identifiant légal, catégorie NIS 2 par défaut, contacts RSSI et DPO) plus tard.

#### Étapes

| Étape | Contenu | Règles |
|---|---|---|
| 0 | Spécification (cette décision) | — |
| **1a-1. Heure, côté API** (fait le 2026-12-07, [#523](https://github.com/tafarina-project/tafarina/pull/523)) | Réglage du fuseau, valeur initiale reprise de `Discovery:TimeZone` ; horloge de l'organisation à la place des calculs en UTC ; services sans fuseau ; découverte ; résumé quotidien à heure fixe ; Santé si le fuseau est introuvable | ORG-10, ORG-12, ORG-15, ORG-17, ORG-18 ✅ |
| **1a-2. Heure, côté interface** (fait le 2026-12-07, [#524](https://github.com/tafarina-project/tafarina/pull/524)) | Affichage et saisie des heures au fuseau de l'organisation, dates du calendrier jamais converties ; page Administration › Organisation (carte Heure) ; calendrier par défaut d'un nouveau service ; exports CSV | ORG-11, ORG-13, ORG-14, ORG-16 ✅ |
| **1b. Identité** (fait le 2026-12-07, [#525](https://github.com/tafarina-project/tafarina/pull/525)) | Nom, nom court, logo clair et sombre, message de connexion, contact du support ; panneau, page de connexion, titre de l'onglet, objet et pied des courriels, pages d'erreur ; page Administration › Organisation avec aperçu | ORG-01 à ORG-07 ✅ |
| 2. Identité réglementaire | Avec un besoin réel des évaluations NIS 2 ou des déclarations | à écrire |

#### Règles du chantier

- Une PR par étape, sa documentation dans la même PR, une note du journal des versions : le
  passage d'UTC au fuseau de l'organisation pour les services sans fuseau (ORG-15) s'y annonce.
- Tests à l'ouest et à l'est de Greenwich (Pacific/Tahiti, Pacific/Noumea), côté API par une
  horloge simulée, côté interface par un fuseau du poste différent de celui de l'organisation.
- Vérifié en 1a-1 : l'image de l'API (`aspnet:10.0`, Ubuntu 24.04) porte tzdata ; les échéances SLA
  sont calculées à la création et gardées, donc ORG-15 ne vaut que pour les incidents créés après
  la mise à niveau (le journal des versions le dit).
- Relevé en 1a-2 et corrigé dans la même PR : quatre calculs de jour restaient en UTC côté API
  (relances datées, semaine en cours du tableau de bord, preuve NIS 2 de la découverte, SLA à
  revoir) ; l'échéance d'une demande saisie au jour passait en retard dès son jour à l'ouest de
  Greenwich.
- Relevé en 1b et corrigé dans la même PR : les courriels de notification donnaient encore les
  heures en UTC ; le filtre « référence » du journal d'audit ne trouvait pas un réglage
  (« Organisation », « Messagerie »), la casse comptant.
- Après la fusion de 1b : une capture d'Administration › Organisation (protocole § 2), à la
  demande du mainteneur (faite le 2026-12-09) ; l'application mobile lit le nom, le logo, le message
  et le contact du support depuis le 2026-12-11 ([Tafarina Mobile#13](https://github.com/tafarina-project/tafarina-mobile/pull/13),
  issue [#8](https://github.com/tafarina-project/tafarina-mobile/issues/8) ouverte le 2026-12-07) ; le fuseau attend son premier
  écran qui montre une heure.

### Rédaction assistée (F17)

**Décidé et spécifié le 2026-12-07.** Une part du travail d'un centre de services est du
texte qu'on n'écrit pas : l'article de connaissance après un incident résolu, la revue d'un
incident majeur reconstituée à la main. La rédaction assistée en prépare le brouillon, à la
demande ; une personne le relit, le modifie, l'accepte ou l'écarte, et en reste l'auteur.
Un assistant de discussion intégré à la console a été écarté : la discussion libre passe par le
serveur MCP ([ADR-0030](decisions/adr-0030-redaction-assistee.md), alternatives).

Décisions du mainteneur (2026-12-07) : premier lot **Article** et **Revue d'incident majeur** ;
à la demande seulement, avec une invite calculée sans modèle ; code après le lancement, puis dès à
présent (décision du même soir). Revue de
la spécification le même soir, sept recommandations retenues : brouillon visible et décidé par
son seul demandeur ; jamais recalculé, même quand la fiche change (clôture automatique d'un
incident) ; dates et heures au format imposé `JJ/MM/AAAA HH:mm` pour que le contrôle des faits
se calcule ; notes de travail gardées dans les sources et signalées à la relecture ; limite de
demandes par heure en réglage de l'Admin ; relecture côte à côte dans un cadre à la hauteur de
l'écran ; amendements d'OPT-14, OPT-15 et OPT-28. Et quatre réponses : une demande passe avant
une analyse de fond ; la revue remplit la description du problème si elle est vide, sinon s'y
ajoute sous un intertitre ; la règle des nombres se mesure au calibrage ; brouillons en français.

#### Étapes

| Étape | Contenu | Règles |
|---|---|---|
| 0 | Spécification (cette décision) | — |
| 1. API ✅ (2026-12-08) | Demandes (table, routes, file d'événements), propositions en texte avec leur demandeur (`Proposals.After` élargi, migration), acceptation par création de l'article, lectures internes des sources avec les droits du demandeur (la fiche et ses liens, commentaires, chronologie), réglages, origine « Rédaction assistée » | RED-10 ✅ ; RED-03, RED-04, RED-09, RED-13, RED-14 côté API |
| 2. Conteneur ✅ (2026-12-08) | `AssistedDrafting/` : file prioritaire sur les analyses de fond, sources, consignes versionnées, schémas, contrôle des faits, visibilité, dépôt des propositions | RED-01, RED-03 à RED-07, RED-14 ✅ ; RED-08 côté conteneur |
| 3. Interface ✅ (2026-12-08) | Invite et encadré « Connaissance » de la fiche incident, bouton de la fiche problème, état de la demande, relecture côte à côte, page d'administration | RED-02, RED-08, RED-09, RED-13 ✅ |
| 4. Calibrage et mesure | Mesure et reporting (REP-70) ✅, jeu fictif `demo/donnees/redaction-assistee.json` et script de mesure ✅ (2026-12-08) ; mesure faite sur l'AMD le 2026-12-11 (qwen2.5:7b : article 96 % conformes et 90 % couvrant les faits, revue 100 % et 100 %), les deux tâches restent proposées par défaut ; reste la note de relecture du mainteneur sur 10 brouillons | RED-11 ✅ ; RED-12 (la mesure) |
| 5. Mise en avant ✅ (décidée le 2026-12-08) | Décision du mainteneur : **pas de mise en avant** de la rédaction assistée ; elle ne rejoint pas le tri assisté, la CMDB assistée et le serveur MCP en tête des présentations (README, produit, soutenir) | — |

#### Règles du chantier

- Une PR par étape, sa documentation dans la même PR, une note du journal des versions. Prévu
  après le lancement (après le 2027-01-26), le code commence dès le 2026-12-08 (décision du
  mainteneur du 2026-12-07 au soir).
- Le modèle employé au calibrage (qwen2.5:7b dans le SI) doit écrire un français lisible : la
  mesure le dira ; une tâche sous 70 % est coupée par défaut.
- Aucun texte ne sort de Tafarina dans ce lot (ni courriel, ni copie vers une messagerie) ; la
  relance et la synthèse d'un fil forment un second lot, à décider.
- La pile de démonstration ne règle pas de nom d'organisation pour les captures de décembre ;
  une capture dédiée à Administration › Organisation suit l'étape 1b.

### Cartographie de la CMDB et résilience (F19)

**Proposé par le mainteneur et spécifié le 2026-12-09.** La CMDB porte déjà les relations, la vue
d'impact transitive et les services supportés, mais elle se lit fiche par fiche. F19 la dessine
pour la **résilience** de l'organisation : voir ce dont un service dépend, ce qu'une panne
touche, ce qui est critique, et **préparer dès maintenant la reconstruction**, avec une preuve
calculée pour NIS 2. Rien n'y emploie de modèle de langage : tout se calcule à partir de la CMDB
([ADR-0031](decisions/adr-0031-cartographie-et-resilience.md), [référence](reference/cartographie-et-resilience.md)).

Décisions du mainteneur (2026-12-09), sur la revue de la proposition :
- la carte garde les **trois tiers** de la proposition (Tier 2 Métier, Tier 1 Applications et
  données, Tier 0 Infrastructure et composants techniques), sans les changer ; le modèle à trois
  couches de la CMDB reste tel quel ;
- le Tier 2 (métier) est le **catalogue des services**, enrichi d'un RTO et d'un RPO cibles, sans
  nouvel objet « processus métier » ;
- les **données** deviennent un type de CI, avec les relations *Possède*, *Lit* et *Écrit* ;
- le dessin passe par **React Flow** (`@xyflow/react`), sur des pages chargées à part, aux
  couleurs du thème, avec une vue en tableau ; la pile TypeScript, Tailwind et Shadcn/UI de la
  proposition n'est pas retenue (ADR-0004, ADR-0005) ;
- les trois volets (carte, analyse d'impact, reconstruction) sont spécifiés d'un coup, et la
  fiche de reconstruction entre dès le modèle ;
- l'analyse d'impact métier et les exercices de reprise restent hors du chantier : une pratique
  à part, la gestion de la continuité des services, pourra suivre ;
- spécification le 2026-12-09, code aussitôt ; la proposition déposée le même jour (#544) est
  retirée du dépôt par la PR de spécification, cette section et la référence la remplacent.

#### Étapes

| Étape | Contenu | Règles |
|---|---|---|
| 0 | Spécification (cette décision) | — |
| 1. Modèle et API ✅ (2026-12-09) | Type Données et ses relations, RTO et RPO cibles des services, fiche de reconstruction et tests de restauration (migration) ; cartes d'un service, d'un CI et de la CMDB, périmètres appliqués ; dégradation de proche en proche | CAR-01 à CAR-09 ✅ ; CAR-15, CAR-17 côté API |
| 2. Interface de la carte ✅ (2026-12-09) | Pages de cartographie par React Flow, chargées à part ; vue en tableau ; onglets « Cartographie » et « Reconstruction » des fiches ; saisie des données de continuité | CAR-10, CAR-11, CAR-15 ✅ ; CAR-17 côté interface |
| 3. Résilience ✅ (2026-12-09) | Simulation d'une panne, cohérence de la continuité, composants critiques ; ordre de reconstruction en vagues, durée estimée et chemin critique, export ; relances des tests de restauration | CAR-12 à CAR-14, CAR-16 à CAR-18 ✅ |
| 4. NIS 2 et pilotage ✅ (2026-12-09) | Preuve calculée de la résilience, indicateurs du reporting de la configuration, outil MCP `service_map` | CAR-19 à CAR-21 ✅ |
| 5. Captures et mise en avant ✅ (2026-12-09, 2026-12-10) | Captures de la carte, de son plan de reconstruction et de la page Résilience (31 à 33, pile de démonstration locale, #550). **Mise en avant décidée le 2026-12-09, faite le 2026-12-10** : la cartographie et la résilience, pilier de Tafarina pour NIS 2, rejoignent les fonctionnalités en tête des présentations (README : accroche, section, aperçu, feuille de route ; produit ; Soutenir). La page de connexion, l'image de partage et la description du dépôt restent celles des fonctionnalités assistées : à décider | — |

#### Règles du chantier

- Une PR par étape, sa documentation dans la même PR, une note du journal des versions.
- La PR de l'étape 2 ajoute `@xyflow/react` : le contrôle « Dépendances ajoutées » la signale, la
  PR renvoie à l'ADR-0031 ; le reste de l'interface ne charge pas la bibliothèque.
- Les calculs (couches, chemins, vagues, durées, incohérences) se testent dans les tests de
  l'API, sur des graphes construits pour l'occasion, cycles et périmètres compris.
- La redondance (*k* membres sur *n*) n'est pas modélisée : toute dépendance est nécessaire ; à
  rouvrir avec un besoin réel.

#### Suite décidée

Décision du mainteneur du 2026-12-09 : après F19, deux compléments, à spécifier le moment venu.
- **Suivi des exercices** : les exercices de reprise et de crise de l'organisation, leur
  programme et leurs résultats (thématique NIS 2 « Exercices, tests et entraînements »).
- **Pilotage de la capacité de reconstruction** de l'organisation : vue d'ensemble et évolution
  dans le temps.

Les deux sont spécifiés ensemble le 2026-12-18, dans le chantier [F20](#gestion-de-la-continuité-des-services-f20) (#735).

### Gestion de la continuité des services (F20)

**Proposé et spécifié le 2026-12-18**, sur la suite décidée après F19, puis **révisé le même
jour**. La cartographie prépare la reconstruction sur le papier. F20 en fait un outil de pilotage :
une pratique, la **gestion de la continuité des services**, qui dit où l'organisation en est (un
niveau par service, un indice), quoi faire d'abord, qui éprouve la reconstruction par des
exercices, la **conduit en direct**, en exercice comme après un incident majeur, et en garde la
preuve. Tout se calcule à partir de ce que Tafarina sait déjà ; l'assistance, optionnelle, ne
rédige que des brouillons
([ADR-0032](decisions/adr-0032-gestion-de-la-continuite-des-services.md),
[référence](reference/processus/gestion-de-la-continuite-des-services.md)).

Décisions du mainteneur (2026-12-18), sur les six questions de la proposition (#735) :
- **une pratique à part**, préfixe `SCM`, au gabarit des pratiques, et non un volet de
  Configuration › Résilience (D1) ;
- **l'exercice enregistre le test de restauration** de chaque CI qu'il remet en marche (CAR-17),
  réussi ou échoué (D2) ;
- **couverture à 12 mois glissants** : chaque service En service avec un RTO cible exercé, et un
  exercice de crise par périmètre, avec relances (D3) ;
- **les constats vont au registre d'amélioration continue**, source « Exercice », ou à un problème
  ou un changement relié (D4) ;
- **pas de nouvelle preuve NIS 2** : la preuve calculée de la résilience (CAR-19) s'enrichit, avec
  ses thématiques ; la gestion de crise (thématique 14) reste sans preuve calculée (D5) ;
- **le pilotage de la capacité de reconstruction est spécifié avec les exercices**, et non après
  (D6).

Objectif et décisions du mainteneur du même jour, après la première spécification (#736) :
- **l'objectif** : offrir aux organisations qui emploient Tafarina un outil pour piloter leur
  capacité de reconstruction, à partir des fonctionnalités déjà disponibles, sur des pratiques de
  référence (un indice, entre autres) ;
- **en direct** : un poste de pilotage toujours à jour **et** la conduite d'une reconstruction, en
  exercice comme lors d'un incident réel ;
- **assisté ou non** : tout fonctionne sans modèle de langage, l'assistance s'y ajoute.

Choix de la révision arrêtés par le mainteneur (2026-12-18) :
- l'indice se nomme « **indice de capacité de reconstruction** », pour ne pas se confondre avec
  l'Indice de Résilience Numérique de l'aDRI, qui mesure autre chose ;
- ses poids sont fixes : 3, 2 et 1 selon la criticité du service ;
- les seuils sont **réglables par l'Admin**, aux valeurs proposées par défaut : durée à revoir
  au-delà de 25 % d'écart, dossier hors ligne relancé après 90 jours, retour d'expérience attendu
  sous 30 jours (SCM-27) ;
- 27 points de préparation, tirés du guide de l'ANSSI *Préparer la remédiation* ; Tafarina n'en
  embarque que la structure (référence, thème, intitulé), comme pour le référentiel NIS 2
  (ADR-0012) ;
- une opération se voit de tout son périmètre : pas de diffusion restreinte ;
- **l'ANSSI et les sources sont citées**, avec leurs droits, dans le document public de la pratique
  (§ 11) et partout où les points de préparation s'affichent ;
- **l'exercice sur table** couvre l'année d'un service ordinaire ; un service critique exige une
  épreuve, à un format mesuré ; la criticité visée se règle, Élevée par défaut (SCM-21) ;
- **la reprise d'un service** se prononce par qui a autorité sur lui : son responsable ou un
  gestionnaire de son périmètre ; les quatre yeux sont un réglage de l'Admin, non par défaut
  (SCM-14) ;
- **l'état de préparation** se tient une fois pour l'organisation, un périmètre pouvant tenir le
  sien ; quatre points sensibles ne se prouvent que par une mention réservée aux gestionnaires
  (SCM-40, SCM-41).

Décision du mainteneur du 2026-12-21, sur l'étape 1b ([#759](https://github.com/tafarina-project/tafarina/pull/759),
option A) : l'énoncé de SCM-35 gagne les précisions de l'objectif. L'indice visé va de 1 à 100 ; l'échéance
tombe au plus tôt le jour même, à l'heure de l'organisation ; un nouvel objectif remplace le précédent, et un
objectif peut se retirer. Il est « atteint » quand l'indice vaut au moins l'objectif, « en retard » quand
l'échéance passe sans qu'il le soit. L'ensemble des périmètres n'a pas d'objectif.

#### Étapes

Le pilotage vient d'abord : les niveaux 0 à 4 ne dépendent que de la cartographie déjà en place.
L'indice a donc une valeur dès la première étape, avant tout exercice.

| Étape | Contenu | Règles |
|---|---|---|
| 0 | Spécification (2026-12-18), révisée le même jour | — |
| 1. Pilotage sur l'existant | Niveau de préparation des services (0 à 4) et ce qui leur manque ; indice et objectif ; poste de pilotage, relu toutes les 60 secondes ; tableau par service ; priorités et simulation ; relevé hebdomadaire et évolution (migration). En six PR (décision du mainteneur du 2026-12-19) : **1a** niveaux et indice, API (SCM-34 niveaux 0 à 4, SCM-35 sans l'objectif) ✅ 2026-12-19 ; **1b** objectif (table, migration additive, `PUT` et `DELETE …/target`, écart dans la lecture) ✅ 2026-12-21 ; **1c** tableau par service et export CSV, API (SCM-31 ; le tableau dans l'interface vient avec 1e) ✅ 2026-12-21 ; **1d** priorités, gain et simulation, API (SCM-36 ; l'affichage vient avec 1e) ✅ 2026-12-21 ; **1e** poste de pilotage, relu toutes les 60 secondes (SCM-30, SCM-26, pour ce qui est calculé à ce stade ; SCM-36 faite) ✅ 2026-12-21 ; **1f** relevé hebdomadaire et évolution (SCM-32), en deux PR : **1f-1** table, migration additive, tâche périodique et `GET …/history` ✅ 2026-12-21 ; **1f-2** vue de l'évolution au poste de pilotage ✅ 2026-12-21 ; puis les opérations en cours au poste de pilotage, API et page (SCM-30 en partie, SCM-25) ✅ 2026-12-28 ; puis les preuves au poste de pilotage, API et page (SCM-30 en partie, SCM-37) ✅ 2026-12-29 ; puis les périmètres exercés en crise au poste de pilotage, API et page (SCM-30 en partie, SCM-21) ✅ 2026-12-29 ; puis les constats sans suite et les suites en retard au poste de pilotage, API et page (SCM-30 en partie, SCM-07) ✅ 2026-12-29 ; puis le déclaré de la dernière évaluation NIS 2 validée, en deux PR pour tenir dans dix fichiers : l'API (SCM-30 en partie, NIS-10) ✅ 2026-12-29, puis la page, qui solde SCM-30 ✅ 2026-12-30 | SCM-30 à SCM-32, SCM-34 à SCM-36 ; SCM-26 côté pilotage |
| 2. Exercices : modèle et API | Exercices, participants, services visés, plan d'exécution et étapes, constats, cycle de vie, réalisation sans conduite, tests de restauration enregistrés (migration). En quatre PR : **2a** exercice sur le socle, services visés, participants, préparation, annulation, suppression (SCM-01, SCM-09 ; SCM-02 à SCM-04 en partie ; migration) ✅ 2026-12-21 ; **2b** plan d'exécution et étapes (SCM-12, champ de SCM-03 ; migration) ✅ 2026-12-21 ; **2c** réalisation sans conduite et tests de restauration (SCM-05, SCM-06 ; migration) ✅ 2026-12-21 ; **2d** constats, suites et clôture (SCM-07, SCM-08 ; migration) ✅ 2026-12-21 | SCM-01 à SCM-09, SCM-12 |
| 3. Exercices : interface | Entrée Continuité de l'espace Pratiques : registre, fiche, programme annuel, rapport d'exercice ; constats et amélioration proposée (source « Exercice »). En quatre PR : **3a** registre et fiche sur le socle, services visés, participants ✅ 2026-12-21 ; **3b** onglets de la fiche : plan d'exécution, réalisation, constats et clôture ✅ 2026-12-21 ; **3c** programme annuel, API et page (SCM-10) ✅ 2026-12-21 ; **3d** rapport d'exercice et export du registre (SCM-11, pour ce qui existe avant la conduite) ✅ 2026-12-21 ; puis la courbe de rétablissement au rapport (SCM-11 faite) ✅ 2026-12-26 | SCM-10, SCM-11 |
| 4. Conduite en direct | Départ, étapes, reprise des services, journal, fin, saisie après coup ; tableau de conduite, reprise projetée, courbe de rétablissement, relecture toutes les 15 secondes ; activation réelle depuis un incident majeur. En quatre PR : **4a** départ, étapes en direct, dépendance découverte, journal, API (SCM-13, SCM-15 ; migration) ✅ 2026-12-21 ; **4b** reprise des services, fin de l'opération, saisie après coup, API (SCM-18 ; SCM-14 et SCM-17 hors réglages de l'étape 5 ; migration) ✅ 2026-12-21 ; **4c** tableau de conduite et activation réelle, API (SCM-16, SCM-25 ; SCM-02 et SCM-04 soldées ; migration) ✅ 2026-12-21 ; **4d** conduite dans l'interface, relue toutes les 15 secondes (SCM-26) ✅ 2026-12-21 | SCM-13 à SCM-18, SCM-25, SCM-26 |
| 5. Échéances, preuves et NIS 2 | Écarts mesurés ; couverture à 12 mois ; échéances d'un exercice ; notifications ; niveau 5 et preuve à confirmer ; seuils réglables ; indicateurs du reporting ; preuve de la résilience enrichie. En quatre PR : **5a** réglages de l'Admin, reprise à quatre yeux, durées à revoir, écarts sur l'exercice (SCM-27, SCM-14, SCM-17 ; SCM-20 en partie ; migration) ✅ 2026-12-21 ; **5b** niveau 5 et preuve à confirmer, écarts sur la fiche du service (SCM-34, SCM-20, SCM-31 ; SCM-37 hors console ; migration) ✅ 2026-12-21 ; **5c** en deux PR : **5c-1** couverture à 12 mois, échéances, listes de la console (SCM-21, SCM-22 ; SCM-37 dans la console) ✅ 2026-12-21 ; **5c-2** notifications (SCM-23 ; SCM-37 achevée) ✅ 2026-12-21 ; **5d** indicateurs du reporting et preuve de la résilience enrichie (SCM-33, SCM-24, en partie : leur volet préparation vient avec l'étape 6) ✅ 2026-12-21 | SCM-20 à SCM-24, SCM-27, SCM-33, SCM-37 |
| 6. Préparation | Points de préparation (structure et attribution à l'ANSSI), état par périmètre et revue, dossier de reconstruction hors ligne. En quatre PR : **6a** référentiel des points, API et réglage de l'Admin (SCM-40 ; migration) ✅ 2026-12-21 ; **6b** état de préparation, API (SCM-41 en partie ; migration) ✅ 2026-12-21 ; **6c** page de préparation, console, poste de pilotage (SCM-41 faite) ✅ 2026-12-21 ; **6d** dossier hors ligne, et le volet préparation des indicateurs et de la preuve NIS 2 (SCM-42 ; SCM-33, SCM-24 ; migration) ✅ 2026-12-21 | SCM-40 à SCM-42 |
| 7. Assistance | Trois tâches de la rédaction assistée (scénario d'exercice, point de situation, retour d'expérience), leur calibrage ; outil `reconstruction_capacity` du serveur MCP. En cinq PR : **7a** API des trois tâches — demande, sources, acceptation par les routes de la pratique (SCM-50 et SCM-51 en partie) ✅ 2026-12-22 ; **7b** conteneur : consignes, schémas, faits vérifiés ✅ 2026-12-22 ; **7c** interface : demande, relecture, acceptation (SCM-50 faite) ✅ 2026-12-22 ; **7d** jeu fictif et mesure du calibrage, prêts ✅ 2026-12-22 (la mesure sur un modèle reste à faire) ; **7e** outil `reconstruction_capacity` (SCM-52) ✅ 2026-12-22 | SCM-50 à SCM-52 |
| 8. Captures ✅ (2026-12-22) | Poste de pilotage (34), conduite d'une opération (35), programme annuel (36), sur la pile de démonstration locale, avec le code de la branche. Mise en avant décidée et faite le même jour : les trois captures à l'aperçu du README (avec la capture 33, Résilience) et dans un bloc « Continuité des services » de la page d'accueil du site | — |
| 9. Correctifs de relecture ✅ (2026-12-22) | Huit défauts relevés en relisant les pages dans un navigateur : fiche d'un exercice clos ou annulé sans « Modifier », libellé du champ de l'intervenant, heures de la correction de T0 à l'heure de l'organisation, titres et premières cellules du rapport d'exercice ; reprises mesurées sans conduite comptées aux indicateurs, présence de chaque participant exigée à la réalisation, avec ou sans conduite, et corrigée ensuite par le seul Admin (décisions du mainteneur du 2026-12-22), réglages en lecture seule hors Admin ; participation du programme annuel comptée comme au reporting, présents sur désignés (décision du mainteneur du 2026-12-22) | SCM-04, SCM-10, SCM-27, SCM-33 |

#### Règles du chantier

- Une PR par étape, sa documentation dans la même PR, une note du journal des versions ; une étape trop grosse pour une
  PR de dix fichiers au plus se découpe en sous-étapes, une PR chacune (étape 1 : 1a à 1f, décision du mainteneur du
  2026-12-19).
- Les calculs (niveaux, indice, gains, écarts, reprise projetée, couverture, relances, relevés) se
  testent dans les tests de l'API, sur des cartes construites pour l'occasion, dates et heures de
  l'organisation comprises ; le relevé hebdomadaire se teste sans attendre un lundi, et la conduite
  avec une horloge injectée.
- Aucune dépendance nouvelle n'est prévue : « en direct » se fait par relecture périodique, et les
  courbes reprennent celles du reporting.
- Les trois tâches assistées ne s'activent qu'une fois calibrées, comme RED-12.
- La gestion stratégique d'une crise, l'investigation et l'analyse d'impact métier restent hors du
  chantier ; décrire les sauvegardes dans la CMDB et restreindre la diffusion d'une opération sont
  des suites possibles, à décider.

### Sortie du MVP

**Toutes les pratiques sont sorties du MVP le 2026-10-16.** Une pratique perdait la mention
**(MVP)** quand les prérequis communs étaient en place — lot 1, commentaires (SOC-24) et
notifications (SOC-21), tous faits le 2026-10-13 — et que toutes ses règles de sortie
(cœur de métier du lot 2) étaient à ✅ :

| Date | Pratiques | Réserves acceptées |
|---|---|---|
| — | Problèmes (pratique de référence, jamais en MVP ; dernières règles PRB-10, PRB-25, PRB-27 le 2026-10-13) | |
| 2026-10-13 | Connaissances, Configuration, Conformité NIS 2 | RAG-10 en attente ; pièces jointes de NIS-08 avec SOC-25 |
| 2026-10-14 | Niveaux de service, Amélioration continue, Incidents, Demandes | SLM-21 et tâches (REQ-24, REQ-25) au lot 3 ; modèle de demande facultatif ; cible de conformité d'un SLA facultative |
| 2026-10-16 | Changements, Projets | CI concernés d'un modèle standard à venir |

Le détail règle par règle est dans les journaux du
[2026-10-13](archives/journal-2026-10-13.md), du [2026-10-14](archives/journal-2026-10-14.md)
et du [2026-10-16](archives/journal-2026-10-16.md).

## 8. Communauté et financement

Accueil des contributeurs et financement du projet ; canaux et contreparties publics :
[Soutenir Tafarina](soutenir.md).

| # | Chantier | Qui |
|---|---|---|
| ~~C2~~ | ~~Code de conduite, `.github/FUNDING.yml`~~ — faits le 2026-10-23 (Contributor Covenant 2.1, signalement privé par « Report content » de GitHub : activer **Settings › Moderation options › Reported content** du dépôt) | code + action |
| ~~C5~~ | ~~Tableau GitHub Projects public alimenté par ce plan~~ — fait le 2026-10-23 : [Tafarina — feuille de route](https://github.com/users/chrraj7/projects/3) (issues ouvertes et chantiers restants) | action |
| ~~C6~~ | ~~Activer GitHub Sponsors~~ (profil public, objectif « 5 monthly sponsors ») ; **niveaux** décidés le 2026-10-23 — Soutien 5 $, Bronze 25 $, Argent 100 $, Or 500 $ par mois ([Soutenir](soutenir.md)) — créés sur la page Sponsors le 2026-10-23 — soldé ([ADR-0011](decisions/adr-0011-financement-sponsoring-et-services.md)) | action |
| C7 | Lancement **à la version stable** (décision du 2026-10-23), **reporté sans date** (décision du 2026-12-11 : « on attendra le temps qu'il faut », le produit d'abord ; il était prévu en janvier 2027 sur la v1.1.0, décision du 2026-12-05) : LinuxFr, Reddit, AlternativeTo, Framalibre (textes à refaire sur la version qui sortira) ; aperçu social du dépôt : image de partage refaite et téléversée le 2026-11-24 avec les trois fonctionnalités assistées ([protocole § 2](protocole-documentation.md#2-mettre-à-jour-la-référence)) ; awesome-selfhosted **4 mois après la première version stable** (première version de plus de 4 mois exigée ; les préversions retirées ne comptent plus) | action |
| C8 | Démo en ligne réinitialisée chaque nuit | décision |
| C9 | `GOVERNANCE.md` dès le deuxième contributeur régulier | décision |
