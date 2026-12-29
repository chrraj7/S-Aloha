# 🗂️ Pratiques ITIL — référentiel fonctionnel

> Un document par pratique ITIL, sur le même gabarit. Socle commun (rôles, console,
> conventions, règles `SOC`) : [règles métier](../regles-metier.md). Ce référentiel sert
> de **spécification** à qui implémente, contributeur ou agent de code : chaque règle a un
> identifiant, un statut (✅ implémentée / 🔜 à implémenter), un lot et ses scénarios
> d'acceptation.

<sub>[← Règles métier](../regles-metier.md) · [← Documentation](../../readme.md)</sub>

## Les pratiques

| Pratique | Préfixe | ✅ | 🔜 lot 1 | 🔜 lot 2 | 🔜 lot 3 |
|---|---|---|---|---|---|
| [Socle commun](../regles-metier.md) | SOC | 27 | 0 | 0 | 0 |
| [Administration](../administration.md) | ADM | 20 | 0 | 0 | 0 |
| [Navigation](../frontend.md#règles-de-la-navigation) | NAV | 9 | 0 | 0 | 0 |
| [Gestion des problèmes](gestion-des-problemes.md) | PRB | 30 | 0 | 0 | 0 |
| [Gestion des incidents](gestion-des-incidents.md) | INC | 32 | 0 | 0 | 0 |
| [Gestion des demandes de service](gestion-des-demandes.md) | REQ | 22 | 0 | 0 | 0 |
| [Habilitation des changements](habilitation-des-changements.md) | CHG | 27 | 0 | 0 | 0 |
| [Gestion de la configuration](gestion-de-la-configuration.md) | CFG | 46 | 0 | 0 | 0 |
| [Gestion des niveaux de service](gestion-des-niveaux-de-service.md) | SLM | 17 | 0 | 0 | 0 |
| [Gestion des connaissances](gestion-des-connaissances.md) | KB | 16 | 0 | 0 | 0 |
| [Amélioration continue](amelioration-continue.md) | CSI | 16 | 0 | 0 | 0 |
| [Conformité NIS 2](conformite-nis2.md) | NIS | 27 | 0 | 0 | 0 |
| [Évaluations sur référentiels importés](evaluations-referentiels-importes.md) (abandonné, 15 règles retirées) | REF | 0 | 0 | 0 | 0 |
| [Déclarations réglementaires](declarations-reglementaires.md) | DRG | 12 | 0 | 0 | 0 |
| [Gestion de projet](gestion-de-projet.md) | PRJ | 24 | 0 | 0 | 0 |
| [Périmètres](../perimetres.md) | PER | 13 | 0 | 0 | 0 |
| [Recherche](../recherche.md) | RAG | 13 | 0 | 0 | 0 |
| [Reporting](../reporting.md) | REP | 44 | 0 | 0 | 0 |
| [Fonctionnalités optionnelles](../fonctionnalites-optionnelles.md) | OPT | 25 | 0 | 0 | 0 |
| [Tri assisté des tickets](../tri-assiste-des-tickets.md) | TRI | 15 | 0 | 0 | 0 |
| [CMDB assistée](../cmdb-assistee.md) | CMA | 13 | 0 | 0 | 0 |
| [Serveur MCP](../serveur-mcp.md) | MCP | 9 | 0 | 0 | 0 |
| [Organisation](../organisation.md) | ORG | 16 | 0 | 0 | 0 |
| [Rédaction assistée](../redaction-assistee.md) | RED | 13 | 0 | 0 | 1 |
| [Cartographie et résilience](../cartographie-et-resilience.md) | CAR | 21 | 0 | 0 | 0 |
| [Gestion de la continuité des services](gestion-de-la-continuite-des-services.md) | SCM | 38 | 0 | 0 | 2 |
| **Total** | | **545** | **0** | **0** | **3** |

<!-- site:hors -->
*Comptes au 2026-12-14 (main `02f0d93`), sur les tableaux de règles (hors indicateurs du § 8
des pratiques ; les règles REP du [reporting](../reporting.md) qui les affichent sont comptées).
Les règles de la console d'administration (ADM, 20) et de la navigation en espaces (NAV, 9,
[ADR-0027](../../decisions/adr-0027-navigation-en-espaces.md)) y sont comptées depuis le 2026-12-05 ; elles
étaient déjà toutes faites. REP-70, TRI-15 et CMA-13 (la qualité des fonctionnalités assistées
dans le reporting des gestionnaires) sont écrites et faites le même jour.
Une règle faite en partie compte ✅ (7 règles, la part restante est décrite dans son statut).
Dernière règle de lot 1, RAG-10 (calibrage de la recherche), faite le 2026-11-09 ; RAG-12
(pièces jointes, lot 3) l'est le 2026-11-24. Les 60 règles des fonctionnalités optionnelles (OPT, TRI, CMA,
MCP, chantier F14) ont été spécifiées le 2026-11-23, toutes en lot 3, à livrer avant la
version stable ; OPT-01 à OPT-08 (étape 1, #363) OPT-10 à OPT-17 (#364, parties 2a à 2c ; OPT-13 avec les lectures du tri, #365) et TRI-01 à TRI-14 (#365, parties 3a à 3e, calibrage compris) sont faites le même jour ;
OPT-20 à OPT-28 (étape 4, #366), CMA-01 à CMA-12 (étape 5, #367), MCP-03 et MCP-04
(#368, partie 6a), puis MCP-01, MCP-02 et MCP-05 à MCP-09 (#368, partie 6b) le 2026-11-24 :
les 60 règles sont faites. Les 15 règles des évaluations sur référentiels importés (REF,
chantier F12) sont spécifiées le 2026-11-24, toutes en lot 3, comme les 8 de l'agent d'inventaire et des
preuves NIS 2 de la découverte (CFG-58 à CFG-64, NIS-25 ; F13 phase 4). Le 2026-12-05, F12 est
abandonné (ses 15 règles retirées, [ADR-0025](../../decisions/adr-0025-referentiels-de-conformite-importes.md)
rejeté) au profit du référentiel NIS 2 configurable, NIS-26 à NIS-28 en lot 3
([ADR-0028](../../decisions/adr-0028-referentiel-nis2-configurable.md)), faites le même jour (#507) ; l'agent est confirmé, sur le réseau
de l'organisation seulement ([ADR-0034](../../decisions/adr-0034-agent-d-inventaire-en-rust.md)), et son API (CFG-58 à CFG-62) faite le
même jour (#509) ; NIS-25, l'exécutable de l'agent (CFG-63) et sa distribution (CFG-64) sont faits le 2026-12-07 : toutes les règles spécifiées sont faites. Le même jour, les 16 règles de
l'[organisation](../organisation.md) (ORG, identité et heure réglées par l'Admin,
[ADR-0029](../../decisions/adr-0029-identite-et-heure-de-l-organisation.md), proposé) sont spécifiées, toutes en lot 3 ; ORG-10, ORG-12,
ORG-15, ORG-17 et ORG-18 (l'heure de l'organisation côté API, étape 1a-1) sont faites le même jour, puis ORG-11, ORG-13,
ORG-14 et ORG-16 (côté interface, étape 1a-2), et les sept règles de l'identité (ORG-01 à ORG-07, étape 1b) : toutes les
règles spécifiées sont faites. Le même soir, les 14 règles de la [rédaction assistée](../redaction-assistee.md) (RED,
[ADR-0030](../../decisions/adr-0030-redaction-assistee.md), proposé, chantier F17) sont spécifiées, toutes en lot 3 ; leur
code commence le 2026-12-08 sans attendre le lancement (décision du mainteneur du 2026-12-07) : RED-10 est faite avec l'API
(étape 1), puis RED-01, RED-03 à RED-07 et RED-14 avec le conteneur (étape 2) ; puis RED-02, RED-08, RED-09 et RED-13
avec l'interface (étape 3), et RED-11 avec la mesure (étape 4) ; reste RED-12, le calibrage sur un modèle du SI. Le
2026-12-09, les 21 règles de la [cartographie de la CMDB et résilience](../cartographie-et-resilience.md) (CAR,
[ADR-0031](../../decisions/adr-0031-cartographie-et-resilience.md), proposé, chantier F19) sont spécifiées, toutes en lot 3 ; le même
jour, la carte garde les trois tiers de la proposition, et l'étape 1 (modèle et API) fait CAR-01 à CAR-09, puis l'étape 2 (la carte par React Flow, la vue en
tableau, l'onglet « Reconstruction ») CAR-10, CAR-11 et CAR-15, et l'étape 3 (la résilience) CAR-12 à CAR-14
et CAR-16 à CAR-18, puis l'étape 4 (la preuve NIS 2, les indicateurs, l'outil MCP) CAR-19 à CAR-21 : les 21 règles
sont faites. Le 2026-12-11, PRJ-35 (le portefeuille des projets, `/projects/portfolio`) est ajoutée et faite
(#577), comptée depuis le 2026-12-14. Le 2026-12-18, les 20 règles de la
[gestion de la continuité des services](gestion-de-la-continuite-des-services.md) (SCM, exercices de reprise et de crise,
pilotage de la capacité de reconstruction ; [ADR-0032](../../decisions/adr-0032-gestion-de-la-continuite-des-services.md), proposé, chantier F20) sont
spécifiées, toutes en lot 3 ; révisée le même jour après une passe en profondeur (niveau de préparation par service et
indice, conduite en direct d'un exercice ou d'une activation réelle, preuve à confirmer, préparation, assistance
optionnelle, seuils réglables), la pratique compte 40 règles. Le 2026-12-19, SCM-34 (niveaux 0 à 4) et SCM-35 (sans l'objectif) sont faites (étape 1a de F20). Le 2026-12-21, l'objectif de SCM-35 (étape 1b) et SCM-36, priorités et simulation, API puis poste de pilotage (étapes 1d et 1e), sont faits, ainsi que SCM-32, le relevé hebdomadaire et l'évolution (étape 1f) : l'étape 1 de F20 est finie. Le même jour, SCM-01 (registre et fiche des exercices) et SCM-09 (annulation) sont faites (étape 2a), puis SCM-03 (services visés et champ) et SCM-12 (plan d'exécution) (étape 2b), enfin SCM-05 (réalisation sans conduite) et SCM-06 (tests de restauration) (étape 2c), SCM-07 (constats et suites) et SCM-08 (clôture) (étape 2d) : l'étape 2 de F20 est finie. SCM-10, le programme annuel, est faite le même jour (étape 3c), puis SCM-13 (départ et étapes) et SCM-15 (journal) (étape 4a) et SCM-18 (saisie après coup) (étape 4b), enfin SCM-16 (activation réelle) et SCM-25 (tableau de conduite), et avec elles SCM-02 et SCM-04 (étape 4c), et SCM-26, la relecture en direct (étape 4d) : l'étape 4 de F20 est finie. SCM-27 (réglages), et avec eux SCM-14 (quatre yeux) et SCM-17 (durées à revoir), sont faites le même jour (étape 5a), puis SCM-20 (écarts) et SCM-31 (tableau par service), avec le niveau 5 de SCM-34 (étape 5b), enfin SCM-21 (couverture à 12 mois) et SCM-22 (échéances d'un exercice), dans la console (étape 5c-1), et SCM-23 (notifications), qui achève SCM-37 (étape 5c-2). SCM-33 (indicateurs) et SCM-24 (preuve NIS 2) sont faites en partie (étape 5d) : leur volet préparation attend l'étape 6. SCM-40, les points de préparation, est faite (étape 6a), puis SCM-41, l'état de préparation (étapes 6b et 6c), enfin SCM-42, le dossier hors ligne, qui achève SCM-33 et SCM-24 (étape 6d) : l'étape 6 de F20 est finie.*
<!-- /site:hors -->

## Interface et navigation

La navigation de l'application (menus, sous-entrées, pages réservées aux gestionnaires,
onglets des fiches, boutons de transition) dérive de ce référentiel :
[frontend § Navigation cible](../frontend.md#navigation-cible), dont les règles NAV
([§ Règles de la navigation](../frontend.md#règles-de-la-navigation)). Une règle implémentée qui
ajoute une page ou un onglet met cette section à jour dans la même PR.

<!-- site:hors -->

## Mode d'emploi pour implémenter une règle

1. **Lire** le [socle](../regles-metier.md) (§ 3 : conventions) puis le document de la
   pratique visée.
2. **Choisir** des règles 🔜 du lot le plus bas, de préférence une étape entière du plan
   ci-dessous.
3. **Implémenter** chaque règle avec ses **tests** : un test d'API par règle (cas nominal et
   refus), en reprenant les scénarios du § 10 du document ; un test d'interface si la règle
   est visible. Le message d'erreur d'un refus (400) dit pourquoi, en français.
4. **Mettre à jour la documentation dans la même PR** : marque 🔜 → ✅, colonne « Lot »
   vidée, tableau des transitions (§ 4) et données (§ 3) alignés sur le code ;
   [base de données](../base-de-donnees.md) si le schéma change (migration EF) ;
   [architecture](../architecture.md) si une route est ajoutée.
5. **Citer les identifiants** dans le titre de la PR et les messages de commit
   (« Implémente INC-06 et INC-08 »).
6. **Ne jamais** modifier un comportement ✅ sans avoir d'abord modifié sa règle ; une
   règle qui se révèle mauvaise s'amende dans la PR, avec sa justification.

## Plan d'implémentation conseillé — lot 1

Ordre pensé pour ne construire chaque mécanisme qu'une fois.

### Étape 1 — Mécanisme de transitions (socle)

Un tableau de transitions par pratique dans le code (`RecordController` et module
Problèmes), refus 400 explicite, transition forcée par un Admin avec motif.
**Fait le 2026-10-10**, sauf la transition forcée, reportée à l'étape 2 (elle s'appuie sur
le journal d'audit pour tracer le motif).

| Règle | Objet |
|---|---|
| [SOC-05](../regles-metier.md#5-règles-communes-aux-processus) | Mécanisme commun des transitions contraintes |
| [PRB-10](gestion-des-problemes.md), [INC-09](gestion-des-incidents.md), [REQ-08](gestion-des-demandes.md), [CHG-11](habilitation-des-changements.md), [CFG-10](gestion-de-la-configuration.md), [SLM-12](gestion-des-niveaux-de-service.md), [KB-18](gestion-des-connaissances.md), [CSI-11](amelioration-continue.md) | Tableau des transitions de chaque pratique (§ 4) |

### Étape 2 — Journal d'audit

| Règle | Objet |
|---|---|
| [SOC-20](../regles-metier.md#9-traçabilité-commentaires-administration) | Journal des créations, modifications, transitions, suppressions et liens ; onglet « Historique » |

Prérequis des motifs (réouverture, rejet, abandon) et des transitions forcées.
**Fait le 2026-10-10**, avec la transition forcée par un Admin (SOC-05).

### Étape 3 — Validations et champs obligatoires

**Fait le 2026-10-10.**

| Règle | Objet |
|---|---|
| [SOC-02](../regles-metier.md#5-règles-communes-aux-processus), [PRB-02](gestion-des-problemes.md) | Valeurs fermées dans le module Problèmes ([#28](https://github.com/tafarina-project/tafarina/issues/28)) |
| [PRB-17](gestion-des-problemes.md), [PRB-18](gestion-des-problemes.md) | RACI à la modification ([#23](https://github.com/tafarina-project/tafarina/issues/23)), date d'achèvement ([#24](https://github.com/tafarina-project/tafarina/issues/24)) |
| [PRB-11](gestion-des-problemes.md), [PRB-12](gestion-des-problemes.md), [PRB-13](gestion-des-problemes.md), [PRB-14](gestion-des-problemes.md) | Erreur connue, résolution, code de clôture, `ResolvedAt` |
| [INC-06](gestion-des-incidents.md), [INC-08](gestion-des-incidents.md) | Prise en charge, code de résolution |
| [CHG-12](habilitation-des-changements.md), [CHG-13](habilitation-des-changements.md) | Plans exigés à l'évaluation, fin planifiée |
| [CFG-11](gestion-de-la-configuration.md), [CFG-17](gestion-de-la-configuration.md) | Propriétaire obligatoire, unicité du nom |
| [SLM-03](gestion-des-niveaux-de-service.md), [SLM-11](gestion-des-niveaux-de-service.md) | SLA en vigueur cohérent, propriétaire de service |
| [CSI-14](amelioration-continue.md), [CSI-16](amelioration-continue.md) | Validation mesurable, étape 6 avant réalisation |
| [REQ-06](gestion-des-demandes.md), [CHG-17](habilitation-des-changements.md), [CSI-13](amelioration-continue.md) | Motif obligatoire au rejet et à l'abandon |

### Étape 4 — Droits et statuts

**Fait le 2026-10-11.**

| Règle | Objet |
|---|---|
| [INC-11](gestion-des-incidents.md) | Réouverture encadrée, compteur |
| [INC-13](gestion-des-incidents.md) | Incident majeur déclaré par un Manager |
| [REQ-09](gestion-des-demandes.md) | Statut Annulée, annulation par le demandeur |
| [CFG-12](gestion-de-la-configuration.md), [CFG-13](gestion-de-la-configuration.md), [CFG-14](gestion-de-la-configuration.md) | Retrait d'un CI : Manager, sans enregistrement ouvert ; CI retiré non reliable |
| [PRB-24](gestion-des-problemes.md) | Modifier une action : R, A ou Manager — résout M7 |

### Étape 5 — Groupes AD

**Fait le 2026-10-12.**

| Règle | Objet |
|---|---|
| [SOC-10](../regles-metier.md#5-règles-communes-aux-processus), [PRB-26](gestion-des-problemes.md) | Groupes de l'utilisateur dans le jeton ; « Mon travail » et actions des groupes |

### Étape 6 — Périmètres

Droits scopés par périmètre (direction, site, entité) : affectations d'utilisateurs et de
groupes AD, périmètre porté par chaque enregistrement, décisions de gestionnaire limitées au
périmètre, entrée Administration › Périmètres. Suppose l'étape 5 (groupes dans le jeton).

| Règle | Objet |
|---|---|
| [PER-01 à PER-12](../perimetres.md) | Modèle, administration, droits et visibilité par périmètre, reprise des données |

Décisions D1 à D4 acceptées le 2026-10-10 : [ADR-0014](../../decisions/adr-0014-perimetres-droits-scopes.md).
Livraison en plusieurs PR : **modèle, reprise et API d'administration** (fait le 2026-10-12 :
PER-01, PER-02, PER-10 à PER-12), **droits et visibilité des enregistrements** (PER-03 à
PER-07, 2026-10-12), **liens, console, reporting et recherche** (PER-08, PER-09,
2026-10-13) et **écran d'administration** (2026-10-13). **Étape 6 terminée le 2026-10-13.**

### Et après le lot 1

Étapes 4 à 6 terminées (2026-10-11 à 2026-10-13), NIS-18 aussi (2026-10-13) ; le lot 1 est
terminé ; [RAG-10](../recherche.md) (calibrage de la recherche) l'a été le 2026-11-09, plancher
0,47. Le cœur du lot 2 a suivi :
toutes les pratiques ont quitté le stade MVP le 2026-10-16
([plan d'action](../../plan-action.md#sortie-du-mvp)). Le **lot 2 est terminé** le 2026-10-21,
[déclarations réglementaires](declarations-reglementaires.md) comprises ; restent les règles 🔜
du lot 3 du tableau ci-dessus.

### Hors étapes

| Règle | Objet |
|---|---|
| [KB-10](gestion-des-connaissances.md) | Rendu Markdown des articles ([#25](https://github.com/tafarina-project/tafarina/issues/25)) |

## Gabarit d'un document de pratique

Un nouveau document (nouvelle pratique) reprend ce plan, dans cet ordre :

```markdown
# <icône> <Nom de la pratique>

> Pratique ITIL *<nom anglais>*. Code : `backend/Modules/<Module>`,
> `frontend/src/modules/<module>`. Préfixe des règles : **XXX**. Socle et conventions :
> [règles métier](../regles-metier.md).

## 1. Objectif et périmètre      objectif ITIL, définition, hors périmètre
## 2. Rôles et droits            rôles ITIL ↔ rôles applicatifs ; matrice action × rôle, avec statut
## 3. Données                    champ | type | obligatoire | valeurs / règle | statut
## 4. Cycle de vie               diagramme Mermaid ; tableau De → Vers | Qui | Conditions | Effets | Statut
## 5. Règles de gestion          ID | Règle | Statut | Lot
## 6. Délais, calculs et alertes ID | Règle | Statut | Lot (notifications comprises)
## 7. Liens avec les autres pratiques
## 8. Console et indicateurs     blocs de console ; indicateur | calcul | statut
## 9. API                        route | policy | rôle
## 10. Scénarios d'acceptation   Étant donné / quand / alors, un par règle clé, cite l'ID
```

<!-- /site:hors -->
