<div align="center">

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/marque/tafarina-embleme-inverse.svg" />
  <img src="docs/assets/marque/tafarina-embleme.svg" width="72" alt="Tafarina" />
</picture>

# Tafarina

La plateforme ITIL libre : **de la CMDB à la reconstruction du SI**.

**Sauriez-vous reconstruire votre SI ? Tafarina vous le dit en un chiffre, et vous aide à le prouver.**

Au cœur de Tafarina, la CMDB : elle se tient à jour avec vous, se dessine du métier à<br/>
l'infrastructure, et dit en combien de temps chaque service se reconstruit.

**Continuité et reconstruction du SI** · **CMDB assistée** · **Tri assisté des tickets** · **NIS 2** intégré · **11 pratiques ITIL** reliées entre elles · **Serveur MCP** · **on-prem** et libre

[![CI](https://github.com/tafarina-project/tafarina/actions/workflows/ci.yml/badge.svg)](https://github.com/tafarina-project/tafarina/actions/workflows/ci.yml)
![.NET 11](https://img.shields.io/badge/.NET-11-512BD4?logo=dotnet&logoColor=white)
![React 19](https://img.shields.io/badge/React-19-61DAFB?logo=react&logoColor=black)
![PostgreSQL 16](https://img.shields.io/badge/PostgreSQL-16-4169E1?logo=postgresql&logoColor=white)
![Docker Compose](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker&logoColor=white)
[![Licence AGPLv3](https://img.shields.io/badge/Licence-AGPLv3-A42E2B)](LICENSE)
[![Étoiles](https://img.shields.io/github/stars/tafarina-project/tafarina?style=flat&logo=github&label=%C3%A9toiles)](https://github.com/tafarina-project/tafarina/stargazers)

**[Essayer en 5 minutes](#essayer-en-5-minutes)** · [Continuité et reconstruction](#-continuité-et-reconstruction-du-si) · [Fonctionnalités assistées](#-fonctionnalités-assistées) · [Fonctionnalités](#fonctionnalités) · [Mobile](#-application-mobile) · [Aperçu](#aperçu) · [Feuille de route](#feuille-de-route) · [Contribuer](#contribuer-et-soutenir)

<br/>

<img src="docs/screenshots/35-conduite-d-une-operation.png" alt="Conduite d'une opération de reprise : étapes faites, service en risque, reprise projetée face au RTO cible" width="900" />

</div>

---

## Pourquoi Tafarina

**🧭 Continuité et reconstruction du SI**
Chaque service a sa carte, du métier à l'infrastructure, son ordre de reconstruction et une
durée estimée, comparée à son RTO. Un niveau de préparation par service et un indice de 0 à
100 disent où vous en êtes et ce qui manque pour progresser. Les exercices de reprise et de
crise se planifient sur l'année et se conduisent en direct, étape par étape, comme une
reconstruction réelle après un incident majeur. Tout se calcule à partir de la CMDB, sans
modèle de langage.

▶ **[Essayer en 5 minutes](#essayer-en-5-minutes)** : la démonstration s'ouvre sur un indice, un
exercice clos et un exercice prêt à démarrer.

**🧹 Une CMDB qui se tient à jour**
La découverte interroge le réseau, l'annuaire, les serveurs et les hyperviseurs ; un agent
couvre les postes. Ce qu'elle trouve attend dans un sas, rapproché des éléments connus. Un
modèle de langage, dans votre SI ou hébergé selon votre choix, propose de renommer,
normaliser, fusionner les doublons et relier les éléments. Un gestionnaire décide chaque
proposition, avant et après côte à côte.

**🔀 Un support qui trie et qui relie**
Pendant la saisie d'un incident, Tafarina suggère sa catégorie, son service, son groupe et son
impact, d'après les incidents déjà résolus, et dit pourquoi. Plusieurs incidents sur la même
panne : la panne probable est signalée. Un incident ouvre un problème, un problème appelle un
changement, une erreur connue devient un article. Chacun arrive sur ce qui l'attend, classé
par criticité.

**🛡️ NIS 2 au même endroit**
L'évaluation au référentiel de l'ANSSI se note, se compare d'une année à l'autre et relie ses
écarts à des actions. Un incident de sécurité ouvre ses déclarations, aux échéances légales
calculées et rappelées. L'état de la découverte et celui de la résilience se joignent en
preuve, figés à leur date.

**🏠 Chez vous, libre, ouvert à vos assistants**
On-prem, en une commande, sous AGPLv3 : vos données restent dans votre SI, sans licence par
utilisateur. La connexion passe par votre Active Directory, les droits suivent vos périmètres.
Par le serveur MCP, l'assistant de chacun interroge Tafarina en lecture seule, avec ses droits.

## Pour qui

- Les **DSI** — PME, ETI, collectivités, établissements publics — qui veulent des
  pratiques ITIL sans outil propriétaire, et une aide concrète pour trier les tickets
  et tenir la CMDB.
- Les **entités soumises à NIS 2**, qui évaluent leur conformité, cartographient leur SI et
  préparent la reconstruction de leurs services au même endroit que leurs incidents et leurs
  changements.
- Les **équipes support et exploitation**, les **gestionnaires de processus** et les
  **chefs de projet** de la DSI : un rôle applicatif chacun, tiré des groupes AD.

## 🧭 Continuité et reconstruction du SI

La CMDB ne se lit plus seulement comme un inventaire : elle se **dessine**, du métier à
l'infrastructure, dit dans quel ordre **reconstruire** chaque service, et l'organisation
**éprouve** cette capacité par des exercices. Tout se calcule à partir de la CMDB, sans modèle
de langage ([cartographie et résilience](docs/reference/cartographie-et-resilience.md),
[gestion de la continuité des services](docs/reference/processus/gestion-de-la-continuite-des-services.md)).

- **Carte en trois tiers** — Tier 2 Métier (les services), Tier 1 Applications et données,
  Tier 0 Infrastructure et composants techniques : la carte d'un service, d'un CI ou de toute
  la CMDB, dans les périmètres de chacun ; une panne simulée montre ce qu'elle touche, jusqu'aux
  services.
- **Plan de reconstruction** — une fiche par composant (durée, site de secours, procédure,
  automatisation), l'ordre de reconstruction d'un service en vagues et sa durée estimée par le
  chemin critique, comparée à son RTO ; RTO et RPO cibles, écarts signalés ; tests de
  restauration suivis et relancés au bout de 12 mois.
- **Capacité de reconstruction** — un niveau de préparation par service, de 0 à 5, et un
  indice de 0 à 100 à la formule affichée ; ce qui manque à chaque service pour le niveau
  suivant, le gain d'indice attendu, une simulation ; un objectif et l'évolution dans le temps.
- **Exercices de reprise et de crise** — un programme annuel, un plan d'exécution dressé depuis
  la carte, des constats qui ont tous leur suite, dont une amélioration au registre ; un rapport
  imprimable.
- **Conduite en direct** — les étapes lancées et terminées une à une, la reprise de chaque
  service prononcée par qui en a l'autorité, la reprise projetée face au RTO, un journal
  horodaté ; la même conduite s'ouvre depuis un incident majeur, en activation réelle.
- **Préparation et dossier hors ligne** — les points à préparer à froid, tenus et prouvés ; le
  plan de chaque service et ses procédures à garder hors du système d'information, pour le jour
  où Tafarina lui-même ne répond plus.
- **Preuve NIS 2** — l'état de la résilience, calculé et figé à sa date, se joint aux
  exigences de cartographie, de continuité et reprise d'activité, d'exercices et de tests ;
  indicateurs au reporting, carte et capacité lisibles depuis le serveur MCP.

Tafarina conduit la reconstruction, pas la crise : l'analyse d'impact sur l'activité et la
cellule de crise restent hors de son périmètre, et les sauvegardes ne sont pas décrites dans la
CMDB.
Pour qui porte la sécurité ou la continuité : [Résilience et NIS 2](docs/reference/resilience-et-nis2.md),
le règlement d'exécution (UE) 2024/2690 exigence par exigence.

## ✨ Fonctionnalités assistées

Activées ou coupées par l'Admin, elles tournent hors de l'API, dans un conteneur à part :
une panne de l'une d'elles n'atteint jamais le reste. Elles **proposent** ; une personne
décide, et le journal d'audit garde l'origine de chaque modification. Chacune est décrite
règle par règle, avec ce qu'elle demande pour tourner
([fonctionnalités optionnelles](docs/reference/fonctionnalites-optionnelles.md)) ; le
**mode démonstration** active d'office le tri assisté.

- **[Tri assisté des tickets](docs/reference/tri-assiste-des-tickets.md)** — catégorie,
  service, groupe et impact suggérés à la saisie par vote des incidents résolus les plus
  proches, avec leurs motifs ; incidents ouverts rapprochés par leur service, leur CI ou
  leur sens ; **panne probable** signalée aux gestionnaires, rattachement à un parent et
  incident majeur proposés. Sans modèle de langage : il s'appuie sur la recherche hybride.
- **[CMDB assistée](docs/reference/cmdb-assistee.md)** — un modèle de langage, dans le SI
  ou hébergé au choix de l'organisation, propose de renommer selon votre convention,
  normaliser systèmes et constructeurs, reclasser, fusionner les doublons, relier les CI et
  aider au rapprochement du sas de découverte ; chaque proposition est décidée par un
  gestionnaire, avant et après côte à côte ; données pseudonymisées.
- **[Serveur MCP](docs/reference/serveur-mcp.md)** — les assistants de vos utilisateurs
  interrogent Tafarina en **lecture seule** (recherche, fiches, cas similaires, « Mon
  travail », impact d'un CI, suggestions du tri), avec les droits de chacun, par des jetons
  personnels révocables ; rien ne s'y écrit.

## Fonctionnalités

### 🛟 Support aux utilisateurs

- **[Incidents](docs/reference/processus/gestion-des-incidents.md)** — priorité P1–P4 par
  impact × urgence, incident majeur piloté par un gestionnaire, échéances de prise en charge
  et de résolution en heures de service, SLA en risque signalé, mise en attente motivée,
  réouverture encadrée, problème lié en un clic.
- **[Demandes](docs/reference/processus/gestion-des-demandes.md)** — catalogue de demandes
  et modèles pré-approuvés, bénéficiaire, approbation, échéance et groupe d'exécution,
  demandes en retard en relance, annulation par le demandeur.
- **[Connaissances](docs/reference/processus/gestion-des-connaissances.md)** — articles en
  Markdown, soumission puis publication validée, revue périodique, articles d'erreur connue
  créés depuis les problèmes, compteur d'utilisation.

### 🔧 Maîtrise du SI

- **[Problèmes](docs/reference/processus/gestion-des-problemes.md)** — trois analyses de
  cause racine intégrées (**5 Pourquoi**, **Ishikawa 6M**, **arbre des défaillances**),
  erreurs connues et contournements, actions correctives avec échéance et matrice **RACI**
  sur des personnes ou des groupes AD, gestionnaire du problème, problèmes récurrents détectés, changement du correctif créé en un clic.
- **[Changements](docs/reference/processus/habilitation-des-changements.md)** — Standard,
  Normal, Urgent ; modèles standard pré-autorisés, autorité selon le risque et **CAB**,
  séparation des tâches, périodes de **gel**, plans de mise en œuvre et de retour arrière,
  calendrier et conflits, revue post-implémentation.
- **[Configuration (CMDB)](docs/reference/processus/gestion-de-la-configuration.md)** —
  éléments de configuration par type et environnement, relations et **impact** en amont et
  en aval, rattachement aux services, vérification périodique, retrait encadré ;
  **portefeuille applicatif** et **actifs matériels** avec inventaire et fins de support ;
  **découverte automatique** (balayage IP et bannières, SNMP v2c et v3, Active Directory,
  inventaire SSH des serveurs Linux et WinRM des serveurs Windows, hyperviseurs Proxmox VE et
  vCenter) avec sas de staging, rapprochement des CI, détection du Shadow IT, coffre
  d'identifiants chiffré, et relations « Héberge » et « Se connecte à » proposées au
  gestionnaire ; **[agent d'inventaire](docs/reference/agent-d-inventaire.md)** pour les
  postes Windows et Linux que la découverte sans agent n'interroge pas (service en Rust de
  3,3 Mo, HTTPS sortant, aucune donnée d'utilisateur), publié par son propre dépôt,
  [tafarina-agents](https://github.com/tafarina-project/tafarina-agents), dont chaque
  version porte les archives, leurs sommes SHA-256 et une attestation de provenance.

### 📈 Qualité de service et pilotage

- **[Niveaux de service](docs/reference/processus/gestion-des-niveaux-de-service.md)** —
  catalogue des services, SLA en heures de service (délais de prise en charge et de
  résolution P1–P4), **respect mesuré** et alerte sous la cible, expiration et revues.
- **[Amélioration continue](docs/reference/processus/amelioration-continue.md)** — registre
  priorisé, modèle ITIL en 7 étapes, mesures de départ et cible, propositions automatiques
  sur problèmes récurrents et SLA sous la cible.
- **[Reporting](docs/reference/reporting.md)** — **score de santé** des services, MTTR, MTTD,
  résolution au premier contact, respect des SLA, problèmes, changements, projets,
  conformité ; filtres par période, service et périmètre, exports CSV et PDF.
- **[Projets](docs/reference/processus/gestion-de-projet.md)** — Scrum, Kanban, Cycle en V,
  PRINCE2 ou hybride : la méthode active backlog, sprints et burndown, tableau, phases,
  jalons, livrables, risques, tolérances, prévision de la date de fin.

### 🛡️ Sécurité et conformité

- **[Conformité NIS 2](docs/reference/processus/conformite-nis2.md)** — évaluation au
  Référentiel Cyber France de l'ANSSI : questionnaire noté, scores et maturité, écarts reliés
  à des actions d'amélioration, preuves liées aux enregistrements, états de la découverte et
  de la résilience joints en preuve, comparaison entre deux évaluations, export CSV pour l'auditeur, revue
  annuelle ; référentiel configurable (structure importée en CSV ou XLSX, niveaux par
  exigence, maturité par niveaux).
- **[Déclarations réglementaires](docs/reference/processus/declarations-reglementaires.md)** —
  un incident de sécurité qualifié par un gestionnaire ouvre ses déclarations NIS 2 (ANSSI :
  alerte précoce 24 h, notification 72 h, rapport final) et RGPD (CNIL : 72 h) ; échéances
  légales calculées et rappelées, contenu figé à chaque envoi, respect des délais au reporting.
- **[Périmètres](docs/reference/perimetres.md)** — droits et visibilité par direction, site
  ou entité ; utilisateurs et groupes AD affectés depuis l'écran d'administration.
- **Traçabilité** — journal d'audit sur chaque fiche : qui a changé quoi, quand, avec
  l'ancienne et la nouvelle valeur ; transitions forcées motivées.
- **[Administration](docs/reference/administration.md)** — utilisateurs et rôles lus dans
  l'annuaire avec leur dernière connexion, santé de la plateforme, journal d'audit global
  et export, nettoyage des doublons ; catégories d'incident et de problème tenues par les
  gestionnaires.
- **[Organisation](docs/reference/organisation.md)** — nom, logo, message de connexion et
  contact du support réglés par l'Admin, en co-marquage avec Tafarina ; un **fuseau de
  référence** pour toutes les heures affichées et saisies, « aujourd'hui », les retards, le
  reporting, les SLA et le résumé quotidien, pour une équipe répartie sur plusieurs fuseaux.

## 📱 Application mobile

**[Tafarina Mobile](https://github.com/tafarina-project/tafarina-mobile)** emporte Tafarina sur iOS et Android : une application
Expo (React Native, TypeScript), libre sous AGPLv3, dans son propre dépôt, documentée en
anglais. Elle se connecte à votre instance avec le compte Active Directory, garde la session
dans le stockage sécurisé du téléphone et traite les incidents (registre avec recherche, vues,
filtres et tri, fiche, commentaires, déclaration, modification, affectation, changements de statut,
incident majeur, liens, historique) et les demandes de service (soumission depuis le catalogue, pour soi
ou pour autrui, approbation, traitement, tâches, requalification, satisfaction) ; elle fait avancer les
problèmes et les changements, lit les articles, les éléments de configuration et les services, et donne les
notifications, les indicateurs, les listes de la console, la recherche et les enregistrements épinglés, en thème clair ou sombre, sur
téléphone comme sur tablette.
L'API de Tafarina reste seule juge des sessions, des droits et des règles, et le mobile s'en
tient à l'API existante. Mode hors ligne et essais sur appareil sont à [sa feuille de route](https://github.com/tafarina-project/tafarina-mobile/blob/main/docs/ROADMAP.md).

## Aperçu

<table>
  <tr>
    <td width="50%"><img src="docs/screenshots/35-conduite-d-une-operation.png" alt="Conduite d'une opération de reprise" /><br/><b>Conduite d'une opération</b> — les étapes du plan en direct, le service en risque, sa reprise projetée face au RTO cible</td>
    <td width="50%"><img src="docs/screenshots/34-capacite-de-reconstruction.png" alt="Capacité de reconstruction" /><br/><b>Capacité de reconstruction</b> — un indice de 0 à 100, son objectif, et le niveau de préparation de chaque service, calculés sur la cartographie</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/36-programme-annuel.png" alt="Programme annuel des exercices" /><br/><b>Programme des exercices</b> — reprises et crises de l'année, réalisation, participation, services jamais exercés</td>
    <td><img src="docs/screenshots/37-preparation.png" alt="Points de préparation" /><br/><b>Préparation</b> — ce qui se prépare à froid : chaque point tenu, son responsable, sa preuve et sa prochaine revue</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/38-dossier-hors-ligne.png" alt="Dossier de reconstruction hors ligne" /><br/><b>Dossier hors ligne</b> — le plan de chaque service et ses procédures, à garder hors du système d'information</td>
    <td><img src="docs/screenshots/32-plan-de-reconstruction.png" alt="Plan de reconstruction d'un service" /><br/><b>Plan de reconstruction</b> — les vagues, la durée estimée par le chemin critique, comparée au RTO cible</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/31-cartographie-service.png" alt="Carte d'un service en trois tiers" /><br/><b>Cartographie</b> — un service en trois tiers, la panne de sa baie de stockage simulée, les écarts de continuité au-dessus</td>
    <td><img src="docs/screenshots/33-resilience.png" alt="Composants critiques" /><br/><b>Résilience</b> — les composants dont la perte touche un service critique, et ce qui manque à leur reconstruction</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/26-tri-assiste-saisie.png" alt="Suggestions du tri assisté à la saisie" /><br/><b>Tri assisté à la saisie</b> — catégorie, service et impact suggérés avec leurs motifs, en face des champs ; les cas déjà résolus à côté</td>
    <td><img src="docs/screenshots/27-tri-assiste-panne-probable.png" alt="Panne probable" /><br/><b>Panne probable</b> — incidents ouverts rapprochés par leur sens ; rattachement et incident majeur proposés</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/28-cmdb-assistee.png" alt="CMDB assistée" /><br/><b>CMDB assistée</b> — noms remis à la convention, types corrigés : un gestionnaire décide chaque proposition</td>
    <td><img src="docs/screenshots/29-serveur-mcp-jetons.png" alt="Jetons d'accès du serveur MCP" /><br/><b>Serveur MCP</b> — un jeton personnel et l'adresse à donner à son assistant, en lecture seule</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/09-incidents.png" alt="Registre des incidents" /><br/><b>Registre des incidents</b> — priorité, service, état du SLA</td>
    <td><img src="docs/screenshots/12-configuration-relations.png" alt="CI et relations" /><br/><b>Configuration</b> — éléments de configuration et leurs dépendances</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/20-configuration-application.png" alt="Fiche d'une application" /><br/><b>Portefeuille applicatif</b> — code, direction, propriétaires, criticité, RTO / RPO, RGPD et NIS 2</td>
    <td><img src="docs/screenshots/21-configuration-equipement.png" alt="Fiche d'un équipement" /><br/><b>Actif matériel</b> — identification technique, constructeur, série, garantie et fin de support</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/22-configuration-inventaire.png" alt="Inventaire" /><br/><b>Inventaire</b> — applications et actifs matériels, fins de support, export</td>
    <td><img src="docs/screenshots/23-sas-de-staging.png" alt="Sas de staging" /><br/><b>Sas de staging</b> — les équipements découverts attendent une décision avant la CMDB</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/24-sas-actif.png" alt="Actif découvert" /><br/><b>Rapprochement</b> — ce que la découverte a vu, comparé au CI proposé</td>
    <td><img src="docs/screenshots/25-decouverte-reseau.png" alt="Découverte du réseau" /><br/><b>Découverte du réseau</b> — tâches de scan, identifiants, fins de support</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/03-problemes.png" alt="Registre des problèmes" /><br/><b>Registre des problèmes</b> — statut, priorité P1–P4 calculée</td>
    <td><img src="docs/screenshots/04-probleme-informations.png" alt="Fiche problème" /><br/><b>Fiche problème</b> — impact × urgence, contournement, cause racine</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/05-analyse-5-pourquoi.png" alt="Analyse 5 Pourquoi" /><br/><b>Analyse de cause racine</b> — 5 Pourquoi, Ishikawa, FTA</td>
    <td><img src="docs/screenshots/06-actions-raci.png" alt="Actions RACI" /><br/><b>Actions correctives</b> — échéance et matrice RACI</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/08-reporting.png" alt="Reporting" /><br/><b>Reporting</b> — tableau de bord à onglets : santé, incidents, problèmes, changements et projets, conformité</td>
    <td><img src="docs/screenshots/10-incident-majeur.png" alt="Incident majeur" /><br/><b>Incident majeur</b> — priorité P1–P4, état du SLA, échéance de résolution</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/11-calendrier-changements.png" alt="Calendrier des changements" /><br/><b>Changements</b> — autorisation et calendrier des mises en production</td>
    <td><img src="docs/screenshots/13-niveaux-de-service.png" alt="Accords de niveau de service" /><br/><b>Niveaux de service</b> — SLA par service, disponibilité, revues</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/14-connaissances.png" alt="Base de connaissances" /><br/><b>Connaissances</b> — solutions, procédures, erreurs connues</td>
    <td><img src="docs/screenshots/15-amelioration-continue.png" alt="Amélioration continue" /><br/><b>Amélioration continue</b> — registre et modèle ITIL en 7 étapes</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/17-projet-scrum.png" alt="Projet Scrum" /><br/><b>Projets</b> — Scrum, cycle en V, PRINCE2 : backlog, sprints, tableau</td>
    <td><img src="docs/screenshots/18-conformite-nis2.png" alt="Conformité NIS 2" /><br/><b>Conformité NIS 2</b> — évaluation, score, maturité et écarts par objectif</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/19-notifications.png" alt="Notifications" /><br/><b>Notifications</b> — demandes en retard, actions en retard, SLA dépassés, incidents P1</td>
    <td><img src="docs/screenshots/01-connexion.png" alt="Connexion" /><br/><b>Connexion</b> — les fonctionnalités assistées en tête, le compte de l'entreprise (Active Directory)</td>
  </tr>
</table>

## Essayer en 5 minutes

Pas besoin d'Active Directory : le **mode démonstration** démarre son propre annuaire et
charge des données d'exemple fictives : continuité des services (un indice, un exercice clos, un
exercice prêt à démarrer, la préparation, le dossier hors ligne), cartographie et résilience,
auto-évaluation NIS 2 et déclaration réglementaire. Seul Docker est requis. Le **tri assisté des
tickets** y est activé, avec des incidents qui forment une panne probable ; la CMDB assistée,
qui demande un modèle de langage, et le serveur MCP y restent coupés, prêts à être activés
par l'Admin.

```bash
git clone https://github.com/tafarina-project/tafarina.git && cd tafarina
docker compose -f docker-compose.yml -f docker-compose.demo.yml up -d
```

Les images de la dernière version (`latest`) sont téléchargées ; `--build` construit depuis
les sources, pour suivre `main` ([images publiées](docs/reference/exploitation.md)).

Ouvrez **http://localhost** et connectez-vous avec l'un des comptes de démonstration :

| Compte | Mot de passe | Rôle |
|---|---|---|
| `demo.admin` | `Demo-Admin-2026` | Administrateur |
| `demo.manager` | `Demo-Manager-2026` | Gestionnaire |
| `demo.user` | `Demo-User-2026` | Utilisateur |

**Intégration à l'entreprise (Active Directory)** : renseignez l'annuaire dans `docker-compose.yml` (variables
`Ldap__*` du service `api`), fournissez les secrets hors du dépôt (`POSTGRES_PASSWORD`, `JWT_KEY`,
`DISCOVERY_VAULT_KEY`, `LDAP_BIND_PASSWORD` : [exploitation § Secrets](docs/reference/exploitation.md#secrets)), puis
`docker compose --env-file <fichier> up -d --build`. Les utilisateurs doivent
appartenir à l'un des groupes `GRP-TAFARINA-ADMINS`, `GRP-TAFARINA-MANAGERS` ou
`GRP-TAFARINA-USERS` (noms configurables). Détails : [guide d'exploitation](docs/reference/exploitation.md).

> [!IMPORTANT]
> Mode démonstration et configuration fournie servent à l'évaluation : mots de passe
> publics, ni LDAPS ni HTTPS. Avant une mise en production, suivez
> [la liste de durcissement](docs/reference/securite.md#points-de-durcissement-avant-production).

## Feuille de route

Toutes les règles spécifiées sont faites, chacune avec ses scénarios d'acceptation
([pratiques ITIL](docs/reference/processus/readme.md)), sauf le calibrage de la rédaction
assistée, en cours. Les prochains chantiers :

- ✍️ **[Rédaction assistée](docs/reference/redaction-assistee.md)** : à la demande, le brouillon
  d'un article de connaissance tiré d'un incident résolu ou de la revue d'un incident majeur ;
  ses faits sont vérifiés par calcul, et une personne le relit, le décide et en reste l'auteur.
  L'API, le conteneur, l'interface et la mesure sont faits ; reste le calibrage sur un modèle du
  SI, avant de l'activer.
- 🧭 **Suite de la continuité** : les brouillons assistés d'un exercice (scénario, point de
  situation, retour d'expérience) sont faits et attendent le même calibrage ; à décider avec un
  besoin réel, la description des sauvegardes dans la CMDB et l'analyse d'impact sur l'activité.
- 📱 **[Application mobile](https://github.com/tafarina-project/tafarina-mobile)** : incidents, demandes, problèmes et changements déjà
  traités en mobilité ; à venir, pièces jointes, mode hors ligne, essais sur iOS et Android.

Le détail et l'ordre : [plan d'action](docs/plan-action.md#7-feuille-de-route-fonctionnelle).
Une organisation peut **sponsoriser** un chantier pour l'accélérer : le résultat est publié
pour tous ([Soutenir Tafarina](docs/soutenir.md)).

## Sous le capot

| | |
|---|---|
| **Frontend** | React 19 + Vite, CSS natif à jetons, servi par nginx |
| **API** | ASP.NET Core 11 + Entity Framework Core, Swagger sur `/swagger` en développement |
| **Données** | PostgreSQL 16 ; migrations EF appliquées au démarrage |
| **Recherche** | Plein texte PostgreSQL + embeddings `bge-m3` dans un service séparé, facultatif |
| **Fonctionnalités assistées** | Conteneur `features` hors de l'API (tri assisté, CMDB assistée), conteneur `mcp` ; modèle de langage au format `/v1/chat/completions`, dans le SI ou hébergé |
| **Identité** | Active Directory (LDAP) → JWT, rôles Admin / Manager / User |
| **Tests** | xUnit + Testcontainers (API), Vitest + Testing Library (frontend) |
| **Mobile** | [Tafarina Mobile](https://github.com/tafarina-project/tafarina-mobile) : Expo SDK 58, React Native, TypeScript ; jeton de session dans SecureStore |

Socle commun dans `backend/Core` et `frontend/src/core`, un module par processus dans
`Modules/` et `modules/`. Détail : [architecture](docs/reference/architecture.md).

```bash
TESTCONTAINERS_RYUK_DISABLED=true dotnet test tests/Tafarina.Api.Tests   # API, Docker requis
cd frontend && npm test                                                # interface
```

## Contribuer et soutenir

Tafarina est un projet ouvert : code, documentation, retours d'usage, tout compte.

- 📐 **Une spécification prête à coder.** Chaque pratique a son document : rôles, données,
  cycle de vie, règles numérotées, scénarios d'acceptation. Les règles 🔜 restantes (le
  [tableau de synthèse](docs/reference/processus/readme.md#les-pratiques) les compte) attendent leur
  implémentation ; chacune est une pull request bien délimitée, citée par son
  identifiant (`INC-15`, `REQ-24`…). Commencer par le
  [mode d'emploi](docs/reference/processus/readme.md#mode-demploi-pour-implémenter-une-règle).
- 🧩 **Première contribution ?** Les issues
  [`good first issue`](https://github.com/tafarina-project/tafarina/issues?q=is%3Aissue+is%3Aopen+label%3A%22good+first+issue%22)
  sont prêtes à prendre : contexte, fichiers concernés, critère de fin. Plus large :
  [`help wanted`](https://github.com/tafarina-project/tafarina/issues?q=is%3Aissue+is%3Aopen+label%3A%22help+wanted%22).
- 🧪 **Un terrain sûr.** Le mode démonstration démarre sans Active Directory ; tests d'API
  sur une vraie base PostgreSQL (Testcontainers), tests d'interface, CI à chaque pull request.
- 📱 **Plutôt mobile ?** Le client iOS et Android a son dépôt, [tafarina-mobile](https://github.com/tafarina-project/tafarina-mobile), en
  anglais, avec sa feuille de route et les mêmes règles de contribution.
- 📝 Le [guide de contribution](CONTRIBUTING.md) explique comment proposer une
  modification. Chaque commit est signé (`git commit -s`, *Developer Certificate of Origin*).
- ⭐ **Le projet vous parle ?** Une [étoile sur GitHub](https://github.com/tafarina-project/tafarina/stargazers)
  aide d'autres équipes à le découvrir : c'est le soutien le plus simple, et il compte.
- 💛 **Votre organisation utilise Tafarina ?** Le soutien financier fait avancer la feuille
  de route plus vite : voir [Soutenir Tafarina](docs/soutenir.md).

## 💛 Sponsors

Tafarina est un logiciel libre sous **AGPLv3**, sans version propriétaire ni fonctionnalité réservée. Les organisations et développeurs qui soutiennent le projet sur [GitHub Sponsors](https://github.com/sponsors/chrraj7) accélèrent la feuille de route au bénéfice de tous (voir [Soutenir Tafarina](docs/soutenir.md)).

### Sponsors Or
<!-- Emplacement réservé aux sponsors du palier Or (500 $/mois) : logo en tête -->
*Votre logo ici — [Devenir sponsor Or](https://github.com/sponsors/chrraj7)*

### Sponsors Argent & Bronze
<!-- Emplacement réservé aux sponsors des paliers Argent (100 $/mois) et Bronze (25 $/mois) -->
*Votre organisation ici — [Soutenir Tafarina sur GitHub Sponsors](https://github.com/sponsors/chrraj7)*

## Documentation

| | |
|---|---|
| 🧭 [Produit](docs/reference/produit.md) | Vision, publics, pratiques couvertes |
| 📐 [Règles métier](docs/reference/regles-metier.md) | Rôles, console, cycle de vie et transitions, priorité, historique |
| 🗂️ [Pratiques ITIL](docs/reference/processus/readme.md) | Une spécification par pratique : règles numérotées ✅ / 🔜, scénarios d'acceptation |
| 🏗️ [Architecture](docs/reference/architecture.md) | Containers, socle et modules, API, tests |
| ⚙️ [Exploitation](docs/reference/exploitation.md) | Installation, Active Directory, mise à jour |
| 🛡️ [Sécurité](docs/reference/securite.md) | Modèle d'autorisation, durcissement |
| 🔎 [Recherche](docs/reference/recherche.md) | Recherche hybride, cas similaires, service d'embeddings |
| 📊 [Reporting](docs/reference/reporting.md) | Tableau de bord : score de santé, indicateurs par onglet, filtres, exports |
| 🧭 [Périmètres](docs/reference/perimetres.md) | Droits scopés par direction, site ou entité (droits, visibilité, écran d'administration) |
| 📱 [Application mobile](https://github.com/tafarina-project/tafarina-mobile) | Client iOS et Android : installation, architecture, feuille de route (en anglais) |
| 📦 [Journal des versions](CHANGELOG.md) | Nouveautés et consignes de mise à jour de chaque version |
| 🤝 [Contribuer](CONTRIBUTING.md) | Issues, pull requests, contrôles avant envoi |
| 🚨 [Signaler une faille](SECURITY.md) | En privé, jamais dans une issue publique |
| 📚 [Tout le reste](docs/readme.md) | Base de données, frontend, décisions, plan d'action |
| 🌐 [Site de Tafarina](https://tafarina-project.github.io/tafarina/) | Le produit en images et sa documentation d'usage, à parcourir et à chercher en ligne |

▶ **[Essayer en 5 minutes](#essayer-en-5-minutes)** : seul Docker est requis.

## Licence

Tafarina est un logiciel libre, distribué sous
[GNU Affero General Public License v3](LICENSE) ou toute version ultérieure.

Vous pouvez l'utiliser, le modifier et le redistribuer librement. Si vous mettez une
**version modifiée** à disposition d'utilisateurs à travers le réseau, vous devez leur
donner accès à son code source : l'interface affiche pour cela un lien « Code source »,
configurable ([détails](docs/reference/exploitation.md#licence-et-code-source)).

Copyright © 2026 Leipa.
