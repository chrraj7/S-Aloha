# 🛟 Gestion de la continuité des services

> Donner à l'organisation le moyen de **piloter sa capacité de reconstruction** : savoir à tout
> moment où elle en est, la préparer, l'éprouver par des exercices, **conduire une reconstruction
> en direct**, en exercice comme lors d'un incident réel, et en tirer les leçons. Tout se calcule à
> partir de ce que S-Aloha sait déjà ; l'assistance, optionnelle, ne fait que préparer des textes.
> Pratique ITIL *Service continuity management*, bâtie sur la
> [cartographie et résilience](../cartographie-et-resilience.md). Préfixe des règles : **SCM**.
> Socle commun et conventions (✅ / 🔜, lots) : [règles métier](../regles-metier.md). Décision :
> [ADR-0032](../../decisions/adr-0032-gestion-de-la-continuite-des-services.md).
> <!-- site:hors -->Spécifiée le 2026-12-18 (chantier F20, #735) et révisée le même jour après une passe en profondeur : 40 règles en lot 3. Faites le 2026-12-19 (étape 1a) : SCM-34 pour les niveaux 0 à 4 et SCM-35 sans l'objectif, par `GET /api/continuity/capacity` ; le 2026-12-21 (étape 1b) : l'objectif de SCM-35, par `PUT` et `DELETE /api/continuity/capacity/target` ; le même jour (étape 1c), l'API du tableau par service et son export CSV (SCM-31, en partie), par `GET /api/continuity/capacity/services`, puis (étape 1d) l'API des priorités et de la simulation (SCM-36, en partie), par `POST /api/continuity/capacity/simulation`, puis (étape 1f-1) le relevé hebdomadaire et l'API de l'évolution (SCM-32, en partie), par `GET /api/continuity/capacity/history`, enfin (étape 1e) le poste de pilotage dans l'interface, Pilotage › Capacité de reconstruction (`/continuity/capacity`), relu toutes les 60 secondes, et (étape 1f-2) la vue de l'évolution : SCM-32, SCM-35 et SCM-36 sont faites, SCM-26, SCM-30 et SCM-31 en partie. L'étape 1, le pilotage sur l'existant, est finie. Étape 2a, le même jour : le registre et la fiche des exercices par `/api/continuity-exercises`, leurs services visés et leurs participants, la préparation et l'annulation (SCM-01 et SCM-09 faites ; SCM-02, SCM-03 et SCM-04 en partie), puis (étape 2b) le plan d'exécution d'une Reprise mesurée, par `…/plan` et `…/steps` (SCM-03 et SCM-12 faites), et (étape 2c) la réalisation sans conduite, par `POST …/realization`, avec les tests de restauration qu'elle enregistre (SCM-05 et SCM-06 faites), enfin (étape 2d) les constats, leurs suites et la clôture, par `…/findings` et `POST …/closure` (SCM-07 et SCM-08 faites). L'étape 2, le modèle et l'API des exercices, est finie. Étape 3a, le même jour : l'entrée Pratiques › Continuité de l'interface, avec le registre et la fiche des exercices, puis (étape 3b) les onglets de la fiche : plan d'exécution, réalisation, constats et clôture, (étape 3c) le programme annuel, API et page (SCM-10 faite), et (étape 3d) le rapport d'exercice imprimable et l'export du registre (SCM-11, en partie). L'étape 3, l'interface des exercices, est finie. Étape 4a, le même jour : la conduite en direct côté API, départ, étapes et journal (SCM-13 et SCM-15 faites), puis (étape 4b) la reprise des services, la fin de l'opération et la saisie après coup (SCM-18 faite ; SCM-14 et SCM-17 en partie), et (étape 4c) le tableau de conduite et l'activation réelle depuis un incident majeur (SCM-16 et SCM-25 faites ; avec elles SCM-02 et SCM-04), enfin (étape 4d) la conduite dans l'interface, relue toutes les 15 secondes (SCM-26 faite). L'étape 4, la conduite en direct, est finie. Étape 5a, le même jour : les réglages de l'Admin, la reprise à quatre yeux, les durées à revoir et les écarts mesurés (SCM-14, SCM-17 et SCM-27 faites ; SCM-20 en partie), puis (étape 5b) le niveau 5 par la dernière épreuve et la preuve à confirmer (SCM-20, SCM-31 et SCM-34 faites ; SCM-37 en partie), puis (étape 5c-1) la continuité dans la console : couverture à 12 mois et échéances d'un exercice (SCM-21 et SCM-22 faites ; Mon travail et Relances de SCM-37), puis (étape 5c-2) les notifications (SCM-23 faite, et avec elle SCM-37). Ordre d'implémentation : les étapes du [§ F20 du plan d'action](../../plan-action.md#gestion-de-la-continuité-des-services-f20), le pilotage d'abord (SCM-30 à SCM-32, SCM-34 à SCM-36), qui ne dépend que de la cartographie en place.<!-- /site:hors -->

<sub>[← Règles métier](../regles-metier.md) · [Toutes les pratiques](readme.md) · [Cartographie et résilience](../cartographie-et-resilience.md)</sub>

## 1. Objectif et périmètre

La cartographie dit ce dont un service dépend, dans quel ordre le reconstruire et en combien de
temps, **sur le papier**. Cette pratique en fait un outil de pilotage. Elle répond à cinq
questions :

| Question | Réponse de la pratique | Règles |
|---|---|---|
| Où en sommes-nous ? | Un **niveau de préparation** par service, de 0 à 5, un **indice** de 0 à 100, un poste de pilotage toujours à jour | SCM-30, SCM-34, SCM-35 |
| Que faire d'abord ? | Ce qui manque à chaque service pour gagner un niveau, classé par criticité, et le gain d'indice attendu | SCM-31, SCM-36 |
| Est-ce vrai ? | Des **exercices** de reprise et de crise, mesurés contre les cibles ; un programme annuel | SCM-01 à SCM-11 |
| Que se passe-t-il maintenant ? | La **conduite en direct** d'une reconstruction, en exercice ou après un incident majeur : étapes chronométrées, reprise projetée face au RTO, journal | SCM-12 à SCM-18, SCM-25 |
| Qu'avons-nous appris et prouvé ? | Constats suivis, durées révisées, évolution dans le temps, preuve pour NIS 2 | SCM-07, SCM-17, SCM-24, SCM-32 |

Ce qui existe déjà, et que la pratique réutilise sans le refaire :

| Existant | Règle |
|---|---|
| RTO et RPO cibles des services, carte d'un service | [CAR-04, CAR-05](../cartographie-et-resilience.md#31-modèle-et-carte) |
| Incohérences de continuité, composants critiques | [CAR-13, CAR-14](../cartographie-et-resilience.md#32-résilience) |
| Fiche de reconstruction, ordre en vagues, tests de restauration par CI, durée estimée | [CAR-15 à CAR-18](../cartographie-et-resilience.md#33-reconstruction) |
| Preuve calculée de la résilience, indicateurs de la résilience | [CAR-19, CAR-20](../cartographie-et-resilience.md#34-nis-2-et-pilotage) |
| Incident majeur, piloté par un gestionnaire | [INC-12, INC-13](gestion-des-incidents.md#5-règles-de-gestion) |
| Changement Normal ou Urgent relié aux CI qu'il touche | [CHG-16](habilitation-des-changements.md#5-règles-de-gestion) |
| Articles de connaissance publiés, revus chaque année | [KB-01, KB-17](gestion-des-connaissances.md#5-règles-de-gestion) |
| Registre d'amélioration continue, source et origine d'une amélioration | [CSI-01, CSI-10](amelioration-continue.md#5-règles-de-gestion) |
| Score de santé à la formule affichée ; scores d'une évaluation NIS 2 par thématique | [REP-01](../reporting.md#3-synthèse-globale), [NIS-10](conformite-nis2.md#6-délais-calculs-et-alertes) |
| Brouillons assistés aux faits vérifiés ; outils en lecture seule pour l'assistant de chacun | [RED-07](../redaction-assistee.md#3-règles), [MCP-05](../serveur-mcp.md#2-règles) |
| Pièces jointes, journal d'audit, notifications | [SOC-25, SOC-20](../regles-metier.md#9-traçabilité-commentaires-administration), [SOC-21](../regles-metier.md#8-notifications) |

### Pratiques de référence

Chaque choix s'appuie sur un texte publié. Les sources sont citées, avec leurs droits, au
[§ 11](#11-sources-et-attributions) ; les passages retenus sont dans
l'[ADR-0032](../../decisions/adr-0032-gestion-de-la-continuite-des-services.md).

| Référence | Ce que la pratique en retient | Règles |
|---|---|---|
| Règlement d'exécution (UE) 2024/2690, annexe, points 4.1 à 4.3 ; guide technique de l'ENISA (juin 2025) | Un ordre de reprise et des objectifs de reprise ; des plans testés au moins une fois l'an, et après un incident ou un changement significatif ; les leçons reportées dans les plans ; un **journal d'activation et d'exécution** (décisions, étapes, temps de reprise final) ; des plans accessibles pendant une panne | SCM-10, SCM-11, SCM-15, SCM-17, SCM-21, SCM-37, SCM-42 |
| ANSSI, « Cyberattaques et remédiation » : *Piloter la remédiation* (2023), *Préparer la remédiation* (2026) | La reconstruction se pilote comme un projet : un pilote, un suivi d'actions tenu à jour, un point de situation court pour les décideurs, une reprise validée avec le métier, des conditions de sortie ; des points à préparer à froid ; un kit gardé hors du système d'information | SCM-13 à SCM-17, SCM-40 à SCM-42, SCM-50 |
| ISO 22301:2019, § 8.5 et 9.1 ; ISO/IEC 27031:2025 | Un programme d'exercices qui valide dans le temps les solutions de continuité ; un rapport après chaque exercice ; des objectifs mesurés | SCM-08, SCM-10, SCM-33 |
| NIST SP 800-184 (2016), § 3 et 4 ; NIST SP 800-84 | Les mesures de reprise sont un **sous-produit** de l'action, jamais une saisie de plus ; un exercice sur table se discute, un exercice fonctionnel s'exécute ; comparer des organisations entre elles trompe | SCM-05, SCM-13, SCM-33, SCM-35 |
| NIST CSF 2.0, fonction *Recover* (RC.RP, RC.CO) | Actions de reprise choisies, priorisées et exécutées ; actifs restaurés vérifiés ; fin de reprise prononcée sur des critères ; avancement communiqué | SCM-12, SCM-14, SCM-17 |
| Glossaire de continuité du *Disaster Recovery Journal* | La capacité **démontrée**, en exercice ou en situation réelle (RTC, RPC), se compare à l'objectif (RTO, RPO) | SCM-14, SCM-20, SCM-34 |
| Carnegie Mellon University pour la CISA, *Cyber Resilience Review* (2020) | Des niveaux de maturité **cumulatifs** : un niveau n'est atteint que si les précédents le sont | SCM-34 |
| Argonne National Laboratory, *Resilience Measurement Index* (2013) | Un indice de 0 à 100, somme pondérée de composants lisibles ; une mesure **relative**, qui sert à prioriser et à simuler l'effet d'une mesure | SCM-35, SCM-36 |

L'[Indice de Résilience Numérique](https://digitalresilienceinitiative.org/) (IRN, aDRI, 2026) est
un voisin, pas un modèle : il évalue les dépendances numériques d'une organisation, par un tiers
agréé. L'indice de S-Aloha ne le calcule pas et n'en reprend ni le nom ni la grille ; ses mesures
documentent ce que le pilier « Résilience opérationnelle » de l'IRN examine (continuité d'activité,
gestion des incidents, plans de reprise).

### Limites

- **S-Aloha vit dans le système d'information.** Si celui-ci est à terre ou compromis, la conduite
  en direct n'est ni possible ni sûre : l'ANSSI rappelle que les informations d'un incident se
  gardent hors d'atteinte de l'attaquant, souvent sur papier. La pratique le prévoit : un dossier
  de reconstruction tenu **hors ligne** (SCM-42), une feuille de conduite imprimable (SCM-12) et la
  saisie après coup (SCM-18). La conduite en direct sert les exercices, et les incidents qui
  laissent S-Aloha debout et digne de confiance.
- **L'indice est une mesure relative.** Un indice élevé ne garantit pas qu'un sinistre restera sans
  conséquence ; il dit que la reconstruction est préparée, testée et éprouvée. Il se lit dans le
  temps, au sein de l'organisation, et ne compare pas deux organisations entre elles.
- **Les sauvegardes ne sont pas décrites** dans la CMDB (emplacement, copie hors ligne, fréquence) :
  la pratique en mesure les effets, par les tests de restauration et la perte de données
  constatée. Les décrire est une suite possible.
- La redondance n'est pas modélisée : toute dépendance est nécessaire
  ([ADR-0031](../../decisions/adr-0031-cartographie-et-resilience.md)).

**Hors périmètre** :
- la **gestion stratégique d'une crise** (cellule de crise, communication de crise) et
  l'investigation d'une attaque : la pratique conduit la reconstruction, pas la crise ;
- l'**analyse d'impact métier** (impacts dans le temps, par service) : à décider avec un besoin réel ;
- la planification automatique des exercices ;
- tout calcul confié à un **modèle de langage** : niveaux, indice, projections et relances se
  calculent ; l'assistance ne rédige que des brouillons (SCM-50).

## 2. Rôles et droits

| Rôle | Rôle applicatif | Responsabilités |
|---|---|---|
| Responsable de la continuité (RPCA) | Manager | Tient le programme, suit l'indice et les priorités, fixe l'objectif |
| Organisateur, pilote d'une opération | Manager | Prépare l'exercice, conduit l'opération, rédige le retour d'expérience, clôt |
| Intervenant | User | Traite les étapes qui lui sont confiées |
| Participant | User | Prend part à l'exercice, ajoute des constats et des entrées au journal |
| Responsable d'un service | User ou Manager | Prononce la reprise de son service ; voit quand il doit être exercé ([SLM-01](gestion-des-niveaux-de-service.md)) |

| Action | User | Manager | Admin | Statut |
|---|---|---|---|---|
| Consulter le registre, le programme, un exercice ou une activation réelle, et sa conduite | ✔ | ✔ | ✔ | ✅ SCM-01, SCM-10, SCM-25 (2026-12-21) : registre, fiche, programme, tableau de conduite |
| Ajouter un constat ou une entrée au journal d'un exercice dont on est participant | ✔ | ✔ | ✔ | ✅ SCM-04, SCM-15 (2026-12-21) : constats, journal |
| Traiter une étape dont on est l'intervenant | ✔ | ✔ | ✔ | ✅ SCM-13 (2026-12-21) |
| Prononcer la reprise d'un service dont on est le responsable, ou dont on gère le périmètre | ✔ | ✔ | ✔ | ✅ SCM-14 (2026-12-21) |
| Créer, préparer, démarrer, terminer, saisir les mesures, clore, annuler ; ouvrir une activation réelle | ✘ | ✔ | ✔ | ✅ SCM-02, SCM-16 (2026-12-21) |
| Supprimer un exercice | ✘ | ✘ | ✔ | ✅ SCM-02 (2026-12-21) |
| Poste de pilotage, priorités, simulation, objectif | ✘ | ✔ (périmètres gérés) | ✔ | ✅ SCM-30 (2026-12-21), pour ce qu'il montre déjà |
| Tenir l'état de préparation (celui de l'organisation, ou celui d'un périmètre qui tient le sien), produire le dossier hors ligne | ✘ | ✔ (périmètres gérés) | ✔ | 🔜 SCM-41, SCM-42 |
| Régler les points de préparation, les seuils et les autres réglages de la pratique | ✘ | ✘ | ✔ | ✅ SCM-27 (2026-12-21) ; 🔜 SCM-40 |

Un exercice appartient à un **périmètre** et se voit de qui voit ce périmètre ; les services du
catalogue, référentiel partagé, sont visibles de tous ([PER-05](../perimetres.md)). Les **services
d'un périmètre** sont ceux qui lui sont rattachés ou que supporte l'un de ses CI, comme pour la
preuve de la résilience ([CAR-19](../cartographie-et-resilience.md#34-nis-2-et-pilotage)).

## 3. Données

Exercice (`ContinuityExercises`, `EXE-AAAA-NNNN`) ; champs communs :
[socle](../regles-metier.md#5-règles-communes-aux-processus). Une activation réelle est un
exercice au format du même nom : même registre, même fiche.

| Champ | Type | Oblig. | Valeurs / règle | Statut |
|---|---|---|---|---|
| `Type` | texte 20 | ✔ | **Reprise** (un ou plusieurs services remis en marche) ou **Crise** (l'organisation mise en situation : décision, communication, coordination) | ✅ |
| `Format` | texte 20 | ✔ | Voir ci-dessous ; Activation réelle réservée à SCM-16 | ✅ |
| `ScenarioKind` | texte 60 | ✔ | Rançongiciel ou destruction logique ; Perte d'un site ; Panne matérielle majeure ; Défaillance d'un fournisseur ou d'un opérateur ; Perte de l'annuaire ou des moyens d'administration ; Erreur humaine ou corruption de données ; Autre | ✅ ; 🔜 SCM-10 |
| `Title` | texte 200 | ✔ | | ✅ |
| `PerimeterId` | lien | ✔ | Périmètre de l'exercice ([PER](../perimetres.md)) | ✅ |
| `PlannedOn` | date du calendrier | ✔ (exercice) | Date prévue ([ORG-11](../organisation.md#2-règles)) ; absente d'une activation réelle | ✅ |
| `OrganizerId` | utilisateur | ✔ | Un gestionnaire du périmètre de l'exercice ; par défaut, le créateur. C'est le responsable du socle (`OwnerId`), toujours un utilisateur | ✅ |
| `Scenario`, `Objectives` | texte | à la préparation | Situation simulée (la description du socle) ; ce que l'exercice doit montrer | ✅ |
| `IncidentId` | lien | activation réelle | Incident majeur d'origine | ✅ SCM-16 (2026-12-21) |
| `StartedAt`, `EndedAt` | date UTC | à la conduite | Instant de départ (T0) et de fin de l'opération | ✅ SCM-13, SCM-17 (2026-12-21) |
| Participants (`ExerciseParticipants`) | liens | à la préparation | Utilisateurs ou groupes, au moins un pour un exercice ; présence notée à la réalisation | ✅ SCM-04 (2026-12-21), présence comprise |
| Services visés (`ExerciseServices`) | liens | Reprise | Services En service ; par service : instant de **remise en état** (calculé), instant et auteur de la **reprise**, complète ou partielle, ou « non repris » et son motif ; **temps de reprise mesuré** et **perte de données constatée** (heures, une décimale) | ✅ SCM-03 (2026-12-21) : les services visés ; temps de reprise mesuré et perte de données saisis à la réalisation sans conduite (SCM-05) ou à la reprise prononcée (SCM-14, 2026-12-21) |
| Étapes (`ExerciseSteps`) | liste | Reprise mesurée | Une par CI du plan, ou action libre : vague, durée prévue, procédure et site de secours recopiés de la fiche, intervenant, statut (À faire, En cours, Faite, En échec, Sans objet, Non réalisée), instants de début et de fin, tentatives, « ajoutée en cours d'opération » | ✅ SCM-12 (2026-12-21) : vague, durée prévue, procédure, site de secours, intervenant, statuts À faire et Sans objet avec son motif, services servis et prérequis ; instants de début et de fin, tentatives, « ajoutée en cours d'opération », « avant ses prérequis » (SCM-13, 2026-12-21) |
| Journal (`ExerciseLogEntries`) | liste | | Instant, auteur, nature (Décision, Fait marquant, Difficulté, Point de situation), texte (2 000) | ✅ SCM-15 (2026-12-21) |
| `PerformedOn`, `DurationHours` | date du calendrier, heures | à la réalisation | Date de réalisation, jamais dans le futur ([ORG-12](../organisation.md#2-règles)) ; durée, une décimale | ✅ SCM-05 (2026-12-21) ; 🔜 SCM-17 |
| `Result` | texte 20 | à la réalisation | Atteint, Partiellement atteint, Non atteint (au regard des objectifs) | ✅ |
| Constats (`ExerciseFindings`) | liste | | Texte (500), gravité (Mineur, Majeur), suite : une amélioration, un problème ou un changement relié, ou **accepté** avec un motif | ✅ SCM-07 (2026-12-21) |
| `Feedback` | texte | à la clôture | Retour d'expérience : ce qui a marché, ce qui a manqué, ce qui change | ✅ SCM-08 (2026-12-21) |
| `CancellationReason` | texte | si annulé | | ✅ |

| Format | Ce qui se passe | Mesuré |
|---|---|---|
| Sur table | Le plan se déroule en salle, à la discussion ; rien n'est exécuté | Non |
| Simulation | Le plan s'exécute hors production : environnement d'essai, site de secours isolé, restauration à blanc | Oui |
| Grandeur réelle | Le service est réellement basculé ou reconstruit | Oui |
| Activation réelle | Une vraie interruption, après un incident majeur (SCM-16) | Oui |

Une **épreuve** est une Reprise réalisée à un format mesuré. Elle seule démontre un temps de
reprise.

Autres données :

| Objet | Contenu | Statut |
|---|---|---|
| Relevé de la capacité (`ReconstructionCapacitySnapshots`) | Chaque semaine, une ligne par service En service : lundi de la semaine, service (identifiant, référence et titre copiés, sans clé étrangère), niveau, criticité, périmètre, périmètres dont l'indice le compte, RTO cible, durée estimée ; version de la formule de l'indice. Ne se modifie pas. Le dernier temps de reprise mesuré s'y ajoutera avec les exercices | ✅ SCM-32 (2026-12-21) |
| Objectif (`ReconstructionCapacityTargets`) | Par périmètre, un seul : indice visé (1 à 100) et échéance ; qui l'a fixé et quand. Part avec le périmètre | ✅ SCM-35 |
| Points de préparation (`PreparationPoints`) et leur état par périmètre (`PreparationStates`) | Référence, thème, intitulé, description, origine (guide de l'ANSSI ou organisation), sensible, actif ; état, responsable, preuve, date de revue | 🔜 SCM-40, SCM-41 |
| Réglages (`ContinuitySettings`) | Trois seuils, criticité à partir de laquelle une épreuve est exigée, quatre yeux sur la reprise, périmètres qui tiennent leur propre préparation | ✅ SCM-27 (2026-12-21) ; 🔜 périmètres qui tiennent leur préparation, SCM-41 |
| Dossiers hors ligne produits (`OfflineKitExports`) | Périmètre, date, auteur ; jamais le fichier | 🔜 SCM-42 |

Pièces jointes de l'exercice : compte rendu, chronologie, supports
([SOC-25](../regles-metier.md#9-traçabilité-commentaires-administration)).

## 4. Cycle de vie

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Planifie : Manager
    Planifie --> Prepare : scénario, objectifs, participants, plan
    Prepare --> EnCours : démarrer
    EnCours --> Realise : fin de l'opération
    Prepare --> Realise : sans conduite
    Realise --> Clos : retour d'expérience, constats suivis
    Planifie --> Annule : motif
    Prepare --> Annule : motif
    [*] --> EnCours : activation réelle
    Planifie : Planifié
    Prepare : Préparé
    EnCours : En cours
    Realise : Réalisé
    Annule : Annulé
```

| De → Vers | Qui | Conditions (400 sinon) | Effets |
|---|---|---|---|
| — → Planifié | Manager | Type, format (hors Activation réelle), nature du scénario, titre, périmètre, date prévue ; une Reprise vise au moins un service (SCM-03) | Inscrit au programme de l'année de sa date prévue (SCM-10) |
| Planifié → Préparé | Organisateur ou gestionnaire du périmètre | Scénario, objectifs, au moins un participant ; Reprise mesurée : plan d'exécution dressé (SCM-12) | Participants notifiés (SCM-23) |
| Préparé → En cours | Organisateur ou gestionnaire du périmètre | « Démarrer » (SCM-13) | T0 fixé, plan figé |
| En cours → Réalisé | Organisateur ou gestionnaire du périmètre | Fin de l'opération (SCM-17) | Mesures et écarts (SCM-20) ; tests de restauration (SCM-06) ; durées à revoir |
| Préparé → Réalisé | Organisateur ou gestionnaire du périmètre | Réalisation sans conduite (SCM-05) | Les mêmes |
| Réalisé → Clos | Organisateur ou gestionnaire du périmètre | Retour d'expérience ; chaque constat a une suite, ou est accepté s'il est Mineur (SCM-08) | Exercice figé |
| Planifié, Préparé → Annulé | Organisateur ou gestionnaire du périmètre | Motif | Reste au registre, compté comme annulé au programme (SCM-09) |
| — → En cours | Gestionnaire du périmètre de l'incident | Activation réelle depuis un incident majeur (SCM-16) | Reliée à l'incident |

Faites le 2026-12-21 : la création (Planifié), Planifié → Préparé (plan d'exécution compris, pour une Reprise mesurée ; hors notification des participants) et l'annulation. Préparé → Réalisé, sans conduite, se fait par `POST …/realization` (SCM-05). « En cours », « Réalisé » et « Clos » ne se posent pas en modifiant la fiche : chacun a sa propre action ; Réalisé → Clos se fait par `POST …/closure` (SCM-08) ; Préparé → En cours par `POST …/start` (SCM-13) ; En cours → Réalisé par `POST …/finish` (SCM-17).

Une opération En cours ne s'annule pas : elle se termine, au besoin avec le résultat « Non
atteint ». Clos et Annulé sont des statuts finaux : un exercice à refaire est un nouvel exercice.

## 5. Règles de gestion

### 5.1. Exercices et activations réelles

| ID | Règle | Statut | Lot |
|---|---|---|---|
| SCM-01 | **Registre** des exercices et des activations réelles (filtres : type, format, nature du scénario, statut, année, service visé, périmètre) et **fiche** ; un exercice appartient à un périmètre, visible de qui le voit ([PER-05](../perimetres.md)) | ✅ (2026-12-21) : `GET /api/continuity-exercises`, ses filtres, et la fiche ; dans l'interface, Pratiques › Continuité (registre filtré par statut, type, périmètre et recherche) | 3 |
| SCM-02 | Créer, préparer, démarrer, terminer, clore et annuler : un **Manager**, organisateur de l'exercice ou gestionnaire de son périmètre ; supprimer : Admin ; transitions selon le § 4 ([SOC-05](../regles-metier.md#5-règles-communes-aux-processus)) | ✅ (2026-12-21) : créer (gestionnaire du périmètre), préparer, démarrer, terminer, réaliser sans conduite, clore et annuler (gestionnaire, ou organisateur de l'exercice), supprimer (Admin), ouvrir une activation réelle (gestionnaire du périmètre de l'incident) ; l'organisateur désigné doit être gestionnaire du périmètre | 3 |
| SCM-03 | **Services visés et champ** : une Reprise vise au moins un service du catalogue En service ; une Crise peut n'en viser aucun. Le champ d'une Reprise mesurée est son plan d'exécution (SCM-12) : les CI des cartes des services visés. Un CI étranger à ces cartes ne s'y ajoute qu'en cours d'opération, comme dépendance découverte (SCM-13). Un CI d'un périmètre que l'on ne voit pas y figure sans être décrit ([CAR-08](../cartographie-et-resilience.md#31-modèle-et-carte)) ; son étape se traite par qui le voit | ✅ (2026-12-21) : services visés, et champ d'une Reprise mesurée par son plan d'exécution ; le CI d'un périmètre que l'on ne voit pas y figure sous « CI d'un autre périmètre ». La dépendance découverte en cours d'opération relève de SCM-13 | 3 |
| SCM-04 | **Participants** : des utilisateurs ou des groupes ; leur présence se note à la réalisation. Tant que l'exercice n'est pas Clos, un participant ajoute des constats et des entrées au journal. Les **mesures** (instants, temps de reprise, perte de données, issue des étapes) ne s'écrivent que par l'organisateur ou un gestionnaire du périmètre, par l'intervenant d'une étape pour la sienne, et par qui a autorité sur un service pour sa reprise (SCM-14). Tout se fige à la clôture | ✅ (2026-12-21) : participants et présences ; constats et journal par les participants, l'organisateur et les gestionnaires, tant que l'exercice n'est pas Clos ; mesures réservées à qui mène l'exercice, à l'intervenant d'une étape pour la sienne et à qui a autorité sur un service pour sa reprise ; gel à la clôture | 3 |
| SCM-05 | **Réalisation sans conduite** (Préparé → Réalisé) : date de réalisation, ni dans le futur ([ORG-12](../organisation.md#2-règles)) ni avant la création de l'exercice, durée positive, résultat. À un format mesuré s'ajoutent, pour chaque service visé, le temps de reprise mesuré et la perte de données constatée, et pour chaque étape du plan son issue (Faite, En échec, Sans objet). Un exercice **Sur table** ne porte aucune mesure : elles sont refusées (400), puisque rien n'y est exécuté | ✅ (2026-12-21) : `POST /api/continuity-exercises/{id}/realization` ; une étape déjà écartée du champ le reste sans avoir à le redire ; la règle « Sur table » vaut pour tout exercice qui n'est pas une Reprise à un format mesuré, une Crise comprise | 3 |
| SCM-06 | **Tests de restauration** : la réalisation d'une Reprise mesurée, conduite ou non, enregistre pour chaque étape Faite ou En échec un test de restauration du CI ([CAR-17](../cartographie-et-resilience.md#33-reconstruction)), Réussi ou Échoué, daté de la fin de l'étape ou, à défaut, de la réalisation, avec la référence de l'exercice en commentaire et un lien vers lui. Le test n'est enregistré que si l'organisateur, ou celui qui a terminé l'étape, a le droit d'en enregistrer un sur ce CI (CAR-17) ; sinon l'exercice le signale « test non enregistré ». Ces tests comptent comme les autres : un test réussi complète la fiche de reconstruction (CAR-15) et lève la relance à 12 mois. Supprimer l'exercice ne les supprime pas. Un exercice Sur table n'en enregistre aucun | ✅ (2026-12-21) : test daté de la réalisation ou, après une conduite, de la fin de l'étape, « Exercice EXE-… » en commentaire, lien de l'exercice vers le CI ; `testRecorded` à faux sur l'étape dit « test non enregistré ». Après une conduite, le droit est celui de l'organisateur ou de qui a terminé l'étape | 3 |
| SCM-07 | **Constats et suites** : chaque constat reçoit une suite. « Proposer une amélioration » crée une amélioration Proposée au registre d'amélioration continue, source « **Exercice** », l'exercice relié comme origine ([CSI-10](amelioration-continue.md#5-règles-de-gestion)), à valider par un gestionnaire. Un problème ou un changement existant peut aussi être relié. Un constat Mineur peut être **accepté**, avec un motif | ✅ (2026-12-21) : `POST …/findings/{findingId}/improvement` (priorité Élevée pour un constat Majeur, Moyenne sinon ; les gestionnaires du périmètre en sont notifiés) ; `PUT …/findings/{findingId}` relie un problème, un changement ou une amélioration existants par leur référence, ou accepte un constat Mineur | 3 |
| SCM-08 | **Clôture** : le retour d'expérience est exigé, et chaque constat a sa suite ; un constat **Majeur** ne s'accepte pas, il exige une amélioration, un problème ou un changement. Une activation réelle se clôt de même | ✅ (2026-12-21) : `POST /api/continuity-exercises/{id}/closure` ; le refus cite le constat sans suite, ou le constat Majeur accepté (un constat accepté puis requalifié Majeur) | 3 |
| SCM-09 | **Annulation** : un exercice Planifié ou Préparé s'annule avec un motif ; il reste au registre et compte au programme comme annulé | ✅ (2026-12-21) : un exercice annulé ne se modifie plus | 3 |
| SCM-10 | **Programme annuel**, par périmètre, visible de qui voit le périmètre : exercices de l'année (par date prévue) prévus, réalisés, annulés et en retard (date prévue passée, ni réalisé ni annulé), taux de réalisation ; services En service avec un RTO cible, avec la date et le format de leur dernière Reprise ; périmètres, avec la date de leur dernière Crise ; natures de scénario jouées depuis 36 mois, et celles qui ne l'ont jamais été ; taux de participation. Les activations réelles y figurent à part, sans compter au taux de réalisation. Export CSV | ✅ (2026-12-21) : `GET /api/continuity-exercises/programme` et la page Pratiques › Continuité › Programme annuel. La dernière Reprise d'un service compte d'où qu'elle vienne ; l'exercice n'est nommé que si on le voit. Le taux de participation porte sur les présences notées des exercices réalisés de l'année | 3 |
| SCM-11 | **Rapport d'exercice**, imprimable : scénario, objectifs, participants et présences, plan d'exécution et issue de chaque étape, temps de reprise mesuré par service et écarts (SCM-20), qui a prononcé chaque reprise et à quel titre, temps de validation (SCM-14), courbe de rétablissement (SCM-25), journal (SCM-15), constats et suites, retour d'expérience. C'est le journal d'activation et d'exécution qu'attend un auditeur : décisions prises, étapes suivies, temps de reprise final. Le registre s'exporte en CSV ([SOC-19](../regles-metier.md#7-reporting)) | 🔜 en partie : faits le 2026-12-21, le rapport imprimable (`/continuity/exercises/{id}/report` : scénario, objectifs, participants et présences, services visés avec leur temps de reprise mesuré et l'écart au RTO cible, qui a prononcé chaque reprise et à quel titre, temps de validation, plan d'exécution et issue de chaque étape, journal, constats et suites, retour d'expérience) et l'export du registre (`GET /api/continuity-exercises/export`) ; restent la courbe de rétablissement dans le rapport et les écarts de SCM-20 (étape 5) | 3 |

### 5.2. Conduite en direct

Une Reprise à un format mesuré se **conduit** : son plan devient une liste d'étapes que les
intervenants font avancer, et S-Aloha chronomètre. Les mesures sortent de la conduite elle-même ;
personne ne les ressaisit. Une Crise ou un exercice Sur table se conduit sans plan : un départ, un
journal, une fin.

| ID | Règle | Statut | Lot |
|---|---|---|---|
| SCM-12 | **Plan d'exécution** d'une Reprise mesurée, dressé à la préparation depuis les cartes des services visés ([CAR-05](../cartographie-et-resilience.md#31-modèle-et-carte)) : une **étape** par CI, chaque CI une fois même s'il sert plusieurs services ; les étapes rangées en **vagues** par le calcul de l'ordre de reconstruction ([CAR-16](../cartographie-et-resilience.md#33-reconstruction)) appliqué à l'ensemble de ces cartes, les CI d'un cycle de dépendances partageant une vague, signalée. Dans une vague, les étapes se classent par criticité du service le plus critique qu'elles servent, puis par RTO cible le plus court. Chaque étape recopie de la fiche de reconstruction (CAR-15) la durée prévue, la procédure et le site de secours. L'organisateur désigne un intervenant par étape, en écarte du champ (Sans objet, avec un motif) et ajoute des actions libres. Le plan se dresse et se redresse tant que l'exercice n'est pas démarré ; il est **figé au démarrage**. Il s'imprime et s'exporte en CSV : c'est la feuille de conduite | ✅ (2026-12-21) : `POST …/plan` dresse et redresse le plan (une étape gardée conserve son intervenant et sa mise hors champ, les actions libres restent) ; il se redresse de lui-même quand les services visés changent, et disparaît si le format n'est plus mesuré ; une Reprise mesurée ne se prépare pas sans lui ; il ne se retouche plus une fois l'exercice démarré ; feuille de conduite par `GET …/plan?format=csv` | 3 |
| SCM-13 | **Démarrage et étapes** : « Démarrer » passe l'exercice En cours et fixe l'instant de départ, T0. Une étape passe de À faire à En cours, puis à Faite ou En échec ; S-Aloha note l'instant de chaque passage. Une étape En échec se reprend : nouvelle tentative, comptée. Agissent sur une étape son intervenant, l'organisateur et les gestionnaires du périmètre de l'exercice. Une étape lancée avant que ses prérequis soient Faits est acceptée et signalée ; une étape En échec est signalée sur celles qui en dépendent. Une étape ajoutée en cours d'opération pour un CI absent du plan est une **dépendance découverte**, comptée. Chaque geste est une requête à part : deux intervenants ne s'écrasent pas | ✅ (2026-12-21) : `POST …/start`, `POST …/steps/{stepId}/start`, `…/finish`, `…/fail`, `POST …/steps` en cours d'opération. Le premier lancement et la dernière fin de l'étape sont gardés, les tentatives comptées. Le plan figé, seul l'intervenant d'une étape se désigne encore | 3 |
| SCM-14 | **Reprise d'un service**, à un format mesuré : le service est prononcé **repris**, à un instant donné, par qui a **autorité sur lui** : son responsable ([SLM-01](gestion-des-niveaux-de-service.md)), en personne ou par son groupe, ou un gestionnaire du périmètre du service ([PER-06](../perimetres.md)) ; un Admin le peut toujours. L'organisateur ne la prononce que s'il est l'un d'eux ; tout autre compte : 403. C'est la validation par le métier : l'équipe technique ne la prononce pas seule. Si l'Admin l'a réglé (SCM-27), la reprise se prononce à **quatre yeux** : jamais par l'organisateur de l'exercice lui-même. Temps de reprise mesuré = instant de reprise − T0, en heures, une décimale ; la perte de données constatée se saisit en même temps. S-Aloha note de lui-même l'instant de **remise en état** du service, la fin de la dernière étape de sa carte : l'écart avec la reprise prononcée est le **temps de validation**. La reprise est **complète** si toutes les étapes de la carte du service sont Faites ou Sans objet ; sinon elle est **partielle**, acceptée avec un commentaire qui nomme ce qui reste, et ne vaut pas preuve (SCM-34). Un service qu'on renonce à reprendre est marqué **non repris**, avec un motif, par l'organisateur ou par qui a autorité sur lui | ✅ (2026-12-21) : `POST …/services/{serviceId}/recovery` — autorité (responsable du service, gestionnaire de son périmètre, Admin ; 403 sinon), titre auquel la reprise est prononcée, temps de reprise mesuré, perte de données, remise en état et temps de validation, reprise complète ou partielle, « non repris » avec son motif ; qui a autorité sur un service le prononce même sans voir l'exercice. À quatre yeux, l'organisateur reçoit 403 ; il peut encore dire le service non repris | 3 |
| SCM-15 | **Journal de l'opération** : des entrées horodatées et signées, de nature Décision, Fait marquant, Difficulté ou Point de situation, écrites par l'organisateur, les participants et les gestionnaires du périmètre. S-Aloha y inscrit de lui-même le départ, chaque étape En échec ou lancée avant ses prérequis, chaque reprise de service et la fin. Une entrée ne se modifie ni ne se retire : une correction est une nouvelle entrée. Le journal entre dans le rapport (SCM-11) | ✅ (2026-12-21) : `GET` et `POST …/log` ; S-Aloha y inscrit de lui-même le départ, chaque étape En échec ou lancée avant ses prérequis, chaque reprise de service, chaque service non repris, la correction de T0 et la fin | 3 |
| SCM-16 | **Activation réelle** : devant un incident majeur ([INC-12](gestion-des-incidents.md#5-règles-de-gestion)), un gestionnaire du périmètre de l'incident ouvre depuis sa fiche une activation réelle : une Reprise au format du même nom, reliée à l'incident, dans son périmètre, **En cours d'emblée**. Elle vise au moins un service, par défaut celui de l'incident. T0 est le début de l'interruption : par défaut la création de l'incident, corrigeable avec un motif tracé. Son plan se dresse comme en SCM-12 et se complète en cours d'opération (services ajoutés, étapes ajoutées). Une seule activation En cours par incident (409). Elle ne figure pas au programme et suit ensuite le cycle commun : Réalisée, puis Close avec son retour d'expérience | ✅ (2026-12-21) : `POST /api/incidents/{id}/activation`. Le plan se dresse à l'ouverture ; les services s'ajoutent en modifiant la fiche, le plan se redressant sans perdre une étape déjà traitée ni une dépendance découverte ; une activation garde son format. Les gestionnaires du périmètre en sont notifiés. Terminée, l'incident peut en ouvrir une autre | 3 |
| SCM-17 | **Fin de l'opération** (En cours → Réalisé) : prononcée par l'organisateur ou un gestionnaire quand aucune étape n'est En cours et, à un format mesuré, que chaque service visé est repris ou non repris (400 sinon) ; les étapes restées À faire passent « Non réalisée ». La fin fixe la date de réalisation et la durée (fin − T0), calcule les écarts (SCM-20) et enregistre les tests de restauration (SCM-06) ; le résultat se saisit alors. Pour chaque étape Faite dont la durée réelle s'écarte de la durée prévue de plus que le seuil réglé (25 % par défaut, SCM-27), la fiche de reconstruction du CI affiche la durée mesurée, **à revoir** : qui peut modifier le CI la retient d'un geste, ou l'écarte ; la liste reste visible sur l'exercice | ✅ (2026-12-21) : `POST …/finish` — conditions, étapes « Non réalisée », date de réalisation et durée, résultat, tests de restauration datés de la fin de chaque étape, durée réelle de chaque étape Faite. Au-delà du seuil, elle est « À revoir » : la fiche de reconstruction du CI l'affiche, `POST …/steps/{stepId}/duration-review` la retient comme durée de reconstruction du CI ou l'écarte, par qui peut modifier le CI ; elle reste lisible sur le plan de l'exercice | 3 |
| SCM-18 | **Hors ligne et après coup** : la capacité à reconstruire ne dépend pas de S-Aloha. La feuille de conduite s'imprime avant l'opération (SCM-12). Les instants (T0, étapes) et les entrées du journal se saisissent ou se corrigent après coup par l'organisateur ou un gestionnaire du périmètre de l'exercice, et la reprise d'un service par qui peut la prononcer (SCM-14), entre T0 et l'instant présent, tant que l'exercice n'est pas Clos ; un instant saisi après coup est marqué tel et tracé ([SOC-20](../regles-metier.md#9-traçabilité-commentaires-administration)). Une opération menée sur le papier se reporte ainsi en entier | ✅ (2026-12-21) : `PUT …/start` corrige T0 avec un motif inscrit au journal, et recalcule temps de reprise et durée ; `PUT …/steps/{stepId}/times` saisit les instants et l'issue d'une étape ; `recoveredAt` date une reprise et `at` une entrée du journal ; chaque instant saisi après coup est marqué (`enteredAfterwards`). Un instant antérieur à T0 ou futur est refusé | 3 |

### 5.3. Pilotage de la capacité de reconstruction

Le **niveau de préparation** d'un service En service se calcule, sans rien saisir. Les niveaux sont
cumulatifs : un niveau n'est atteint que si les précédents le sont.

| Niveau | Nom | Condition, en plus des précédentes |
|---|---|---|
| 0 | Non cartographié | Aucun CI sur la carte du service |
| 1 | Cartographié | Au moins un CI sur sa carte ([CAR-05](../cartographie-et-resilience.md#31-modèle-et-carte)) |
| 2 | Cadré | RTO et RPO cibles fixés (CAR-04) |
| 3 | Préparé | Ordre de reconstruction calculable, sans cycle (CAR-16) ; une durée et une procédure pour chaque CI de la carte ; durée estimée dans le RTO cible ([CAR-18](../cartographie-et-resilience.md#33-reconstruction)) |
| 4 | Testé | Un test de restauration réussi de moins de 12 mois pour chaque CI de la carte (CAR-17) |
| 5 | Éprouvé | Une épreuve de moins de 12 mois dont la reprise du service est complète (SCM-14), dans le RTO cible, avec une perte de données constatée dans le RPO cible |

L'**indice de capacité de reconstruction** agrège ces niveaux. Sa formule s'affiche sous sa valeur,
comme celle du score de santé ([REP-01](../reporting.md#3-synthèse-globale)).

| ID | Règle | Statut | Lot |
|---|---|---|---|
| SCM-30 | **Poste de pilotage** (Pilotage › Capacité de reconstruction ; gestionnaires : leurs périmètres ; Admin : tous, et par périmètre), calculé à chaque affichage : l'indice, son objectif et sa tendance (SCM-35) ; la répartition des services par niveau et par criticité (SCM-34) ; les **opérations en cours**, exercices et activations réelles, avec leur avancement et leur reprise projetée (SCM-25) ; les priorités (SCM-36) ; les preuves : services éprouvés depuis 12 mois, temps de reprise tenus, preuves à confirmer (SCM-37) ; l'organisation : taux de préparation (SCM-41), âge du dossier hors ligne (SCM-42), périmètres exercés en crise depuis 12 mois, constats sans suite et suites en retard ; enfin, à côté du calculé, le **déclaré** : les scores des thématiques de continuité, de crise et d'exercices de la dernière évaluation NIS 2 validée du périmètre ([NIS-10](conformite-nis2.md#6-délais-calculs-et-alertes)) | 🔜 en partie : la page faite le 2026-12-21 (Pilotage › Capacité de reconstruction, gestionnaires et Admin, choix du périmètre) avec l'indice et son objectif, la répartition par niveau et par criticité, les priorités et la simulation, puis la tendance, par l'évolution sur 12 mois (SCM-32) ; restent les opérations en cours, les preuves, l'organisation et le déclaré, avec leurs étapes | 3 |
| SCM-31 | **Par service** : un tableau des services En service avec leur criticité, leur niveau, **ce qui leur manque** pour le niveau suivant (les CI nommés : sans durée, sans procédure, à tester ; l'épreuve absente, trop ancienne ou hors cible), le RTO cible, la durée estimée, le dernier temps de reprise mesuré et sa date, les écarts ; filtres par périmètre, criticité et niveau ; export CSV | ✅ (2026-12-21) : `GET /api/continuity/capacity/services` et son export CSV ; au poste de pilotage, le tableau, ses filtres et, pour chaque service, sa dernière épreuve, le temps de reprise mesuré et ses écarts | 3 |
| SCM-32 | **Relevé hebdomadaire et évolution** : chaque lundi (heure de l'organisation, [ORG-12](../organisation.md#2-règles)), une tâche périodique fige, pour chaque service En service, son niveau et ses mesures (`ReconstructionCapacitySnapshots`), avec la version de la formule. La vue montre sur 12 mois l'indice face à son objectif, la répartition par niveau, et l'histoire de chaque service ; elle donne l'écart avec le relevé d'il y a trois mois. L'indice d'une semaine passée se recalcule depuis les relevés. Le passé d'avant le premier relevé ne se reconstitue pas. Les relevés sont conservés et ne se modifient pas | ✅ (2026-12-21). La tâche passe chaque heure et fige la semaine en cours dès qu'elle ne l'est pas : le lundi, ou au premier passage suivant si l'API était arrêtée ; une semaine relevée ne se relève plus. `GET /api/continuity/capacity/history` rend l'indice de chaque semaine, recalculé depuis ses lignes, la répartition par niveau, le niveau de chaque service semaine après semaine, l'objectif et l'écart avec le relevé d'au moins trois mois plus tôt. Au poste de pilotage, « Évolution sur 12 mois » : la courbe de l'indice face à son objectif, l'écart avec le relevé d'il y a trois mois, la répartition par niveau au premier relevé, à celui d'il y a trois mois et au dernier, et les niveaux successifs de chaque service | 3 |
| SCM-33 | **Indicateurs** (reporting des gestionnaires, périmètres gérés), ceux du § 8, et leur export | 🔜 | 3 |
| SCM-34 | **Niveau de préparation** d'un service En service, de 0 à 5, selon le tableau ci-dessus, calculé à la demande. Un CI d'un autre périmètre compte comme les autres (CAR-08). Une carte tronquée (CAR-05) plafonne le service au niveau 2, et le dit. La **dernière** épreuve fait foi : une épreuve plus récente hors cible ramène le service sous le niveau 5 | ✅ (2026-12-21) : niveaux 0 à 5, avec ce qui manque pour le suivant (`GET /api/continuity/capacity`, `GET /api/services/{id}/continuity-proof`). Une épreuve est la dernière Reprise réalisée du service à un format mesuré ; réalisée sans conduite, sa reprise est complète si aucune étape de sa carte n'est En échec. À 12 mois jour pour jour, elle est trop ancienne | 3 |
| SCM-35 | **Indice de capacité de reconstruction**, de 0 à 100, d'un périmètre ou de l'ensemble : 100 × Σ (poids × niveau) / (5 × Σ poids), sur les services En service du champ, poids 3 pour une criticité Élevée, 2 pour Moyenne, 1 pour Faible ; arrondi à l'entier ; « sans objet » sans service. La formule s'affiche sous l'indice, avec le niveau moyen pondéré, Σ (poids × niveau) / Σ poids, l'indice des seuls services de criticité Élevée et la répartition par niveau. Un gestionnaire fixe pour un périmètre un **objectif** : un indice, de 1 à 100, et une échéance, aujourd'hui au plus tôt ; un nouvel objectif remplace le précédent, et il se retire. Le poste de pilotage en montre l'écart, l'indice du moment moins l'indice visé : l'objectif est **atteint** quand l'indice le vaut au moins, **en retard** quand l'échéance est passée sans qu'il le soit. L'objectif est celui d'un périmètre : l'ensemble n'en a pas. L'indice ne compare pas deux organisations, et ne garantit rien : il se lit dans le temps | ✅ indice, formule, niveau moyen pondéré, indice des services Élevée, répartition par niveau et par criticité (2026-12-19 : `GET /api/continuity/capacity`), objectif et son écart (2026-12-21 : `PUT` et `DELETE /api/continuity/capacity/target`), affichage au poste de pilotage, où le gestionnaire fixe, modifie ou retire l'objectif de son périmètre (2026-12-21) | 3 |
| SCM-36 | **Priorités et simulation** : les services classés par criticité, puis du niveau le plus bas au plus haut, puis par RTO cible le plus court, chacun avec ce qui lui manque (SCM-31) et le **gain d'indice** de son prochain niveau, soit 100 × poids / (5 × Σ poids). Une **simulation** montre l'indice qu'on obtiendrait en portant un ou plusieurs services à un niveau choisi, et l'écart à l'objectif ; rien n'est enregistré | ✅ (2026-12-21) : ordre et `nextLevelGain` de chaque service dans `GET /api/continuity/capacity` et `…/services`, simulation par `POST /api/continuity/capacity/simulation` ; au poste de pilotage, le tableau des priorités avec le gain de chaque service, et un niveau simulé par service | 3 |
| SCM-37 | **Preuve à confirmer** : un service éprouvé depuis moins de 12 mois est signalé quand, depuis cette épreuve, un changement Normal ou Urgent a été mis en œuvre sur un CI de sa carte ([CHG-16](habilitation-des-changements.md#5-règles-de-gestion)), ou qu'un incident majeur l'a touché. Il garde son niveau ; il remonte à son responsable (Mon travail) et aux gestionnaires du périmètre du service (Relances), avec les changements et incidents en cause. Le signal tombe à l'épreuve suivante, ou quand un gestionnaire atteste « preuve maintenue », avec un motif tracé ; un nouvel événement le relance | ✅ (2026-12-21) : le signal (`toConfirm` et ses causes dans `GET /api/services/{id}/continuity-proof`, `proofToConfirm` au poste de pilotage), l'attestation « preuve maintenue » par `POST /api/services/{id}/proof-confirmation`, et l'encadré Continuité de la fiche du service ; un événement compte s'il suit la fin de l'opération ou, sans conduite, le début du jour de réalisation ; Mon travail du responsable et Relances des gestionnaires, avec les références des changements et incidents en cause (étape 5c-1) ; la notification du responsable (étape 5c-2, SCM-23) | 3 |

### 5.4. Préparation

Reconstruire demande plus que des fiches techniques : savoir joindre les bonnes personnes sans la
messagerie, retrouver un média d'installation, ouvrir un compte de secours. Ces points se préparent
à froid.

Les 27 points embarqués reprennent, une à une, les sous-parties du guide de l'ANSSI qui portent des
actions d'anticipation :

| N° | Guide | Thème | Intitulé | Sensible | Ce que S-Aloha en sait déjà |
|---|---|---|---|---|---|
| 1 | II.c | La situation | Pilotage | — | Criticité des services ([SLM-01](gestion-des-niveaux-de-service.md)) |
| 2 | II.d | La situation | Moyens de supervision | — | — |
| 3 | III.a | Les plans | Plans de continuité et de reprise d'activité | — | RTO et RPO cibles ([CAR-04](../cartographie-et-resilience.md#31-modèle-et-carte)) ; exercices et retours d'expérience (SCM-08) |
| 4 | III.b | Les plans | Plans de restauration de données | — | Fiches de reconstruction, ordre en vagues, tests de restauration ([CAR-15 à CAR-17](../cartographie-et-resilience.md#33-reconstruction)) |
| 5 | III.c | Les plans | Kits de continuité | — | Dossier de reconstruction hors ligne (SCM-42) |
| 6 | IV.a | Communication | Posture de discrétion | Oui | — |
| 7 | IV.b | Communication | La communication avec l'écosystème de l'organisation | — | — |
| 8 | V.a | La connaissance du SI et des actifs métier | Cartographies métiers | — | Portefeuille applicatif et ses propriétaires ([CFG-43](gestion-de-la-configuration.md#5-règles-de-gestion)) ; carte d'un service (CAR-05) |
| 9 | V.b | La connaissance du SI et des actifs métier | Cartographies techniques | — | CMDB, découverte du réseau, cartographie ([CAR-07](../cartographie-et-resilience.md#31-modèle-et-carte)) |
| 10 | V.c | La connaissance du SI et des actifs métier | Localisation | — | Emplacement des actifs matériels (CMDB) |
| 11 | V.d | La connaissance du SI et des actifs métier | Interconnexions et accès partenaires | — | — |
| 12 | VI.a | Les moyens de coordination dans la crise | Moyens de communication | — | — |
| 13 | VI.b | Les moyens de coordination dans la crise | Moyens de chiffrement | Oui | — |
| 14 | VI.c | Les moyens de coordination dans la crise | Accès Internet | — | — |
| 15 | VI.d | Les moyens de coordination dans la crise | Carnet d'adresses des intervenants de crise | — | — |
| 16 | VII.a | Les parties prenantes externes à l'organisation | Assurance | — | — |
| 17 | VII.b | Les parties prenantes externes à l'organisation | Prestataires | — | — |
| 18 | VII.c | Les parties prenantes externes à l'organisation | Contacts externes | — | [Déclarations réglementaires](declarations-reglementaires.md) |
| 19 | VIII.a | Les moyens d'accès | Accès physiques | — | — |
| 20 | VIII.b | Les moyens d'accès | Accès logiques | Oui | — |
| 21 | VIII.c | Les moyens d'accès | Cas des identifiants « bris de glace » | Oui | — |
| 22 | IX.a | Les indispensables techniques | Médias d'installation | — | — |
| 23 | IX.b | Les indispensables techniques | Licences | — | — |
| 24 | IX.c | Les indispensables techniques | Matériel informatique | — | — |
| 25 | X.a | La dimension humaine | Identification des acteurs | — | Responsables des services, propriétaires des CI |
| 26 | X.b | La dimension humaine | Préparation des ressources humaines | — | Programme d'exercices (SCM-10) |
| 27 | X.c | La dimension humaine | Logistique des personnes | — | — |

Source des références, des thèmes et des intitulés : **ANSSI**, *Préparer la remédiation*,
collection « Cyberattaques et remédiation », version 1.0, janvier 2026, sous Licence Ouverte /
Open Licence 2.0 (Etalab) : <https://cyber.gouv.fr/piloter-la-remediation-dun-incident-cyber>. Le
détail de ce qu'il faut préparer se lit dans le guide : S-Aloha n'en reprend pas le texte. Les deux
dernières colonnes sont de S-Aloha. Cette reprise n'a aucun caractère officiel et n'engage pas
l'ANSSI.

| ID | Règle | Statut | Lot |
|---|---|---|---|
| SCM-40 | **Points de préparation** : un référentiel tenu par l'Admin (Réglages › Paramétrage › Continuité) : référence, thème, intitulé, description, origine, sensible ou non, actif ou non. S-Aloha embarque la **structure** des 27 points du tableau ci-dessous : leur référence dans le guide de l'ANSSI *Préparer la remédiation*, leur thème et leur intitulé, **sans le texte du guide**, comme pour le référentiel NIS 2 ([ADR-0012](../../decisions/adr-0012-referentiel-nis2-structure-versionnee-texte-importe.md)). Chaque point renvoie au guide, où se lit le détail de ce qu'il faut préparer ; l'organisation rédige ses propres descriptions. Quatre points sont **sensibles** par défaut : la posture de discrétion, les moyens de chiffrement, les accès logiques et les identifiants « bris de glace » ; leur preuve ne se publie pas (SCM-41). L'Admin ajoute des points, en renomme, en désactive et dit lesquels sont sensibles ; un point désactivé garde ses états. **Attribution** : la page de préparation, le réglage et le dossier hors ligne nomment la source (ANSSI, titre du guide, version 1.0, janvier 2026, Licence Ouverte 2.0, lien) et disent que cette reprise n'engage pas l'ANSSI ; un point ajouté ou renommé par l'organisation est marqué comme tel et ne porte plus cette mention | 🔜 | 3 |
| SCM-41 | **État de préparation** : tenu **une fois pour l'organisation**, sur le périmètre « Organisation » ([PER-01](../perimetres.md)), par ses gestionnaires. L'Admin désigne les périmètres qui tiennent le leur (Réglages › Paramétrage › Continuité) ; les autres suivent celui de l'organisation. Pour chaque point actif : l'état — À faire, Prêt, ou Sans objet avec un motif —, un responsable, et la **preuve** d'un point Prêt : un ou plusieurs articles de connaissance Publiés ([KB-01](gestion-des-connaissances.md#5-règles-de-gestion)), qui disent où se trouve l'élément et comment s'en servir, ou une mention lue des seuls gestionnaires (500 caractères). Un point **sensible** (SCM-40) ne se prouve que par la mention : un article Publié se lit de toute l'organisation ([PER-05](../perimetres.md)), y relier un article est refusé (400). Jamais un secret : ni mot de passe ni clé, dans l'article comme dans la mention. Un point Prêt se **revoit** tous les 12 mois ; passé ce délai, ou quand tous ses articles sont archivés ou en revue échue (KB-17), il passe « À revoir » et remonte aux gestionnaires (Relances). Taux de préparation d'un périmètre = points Prêts et à jour / points actifs hors Sans objet, sur l'état qu'il tient ou qu'il suit | 🔜 | 3 |
| SCM-42 | **Dossier de reconstruction hors ligne** : un gestionnaire produit, pour un périmètre, le dossier à garder **hors du système d'information** : pour chaque service En service, son plan de reconstruction (vagues, CI, durées, procédures, sites de secours, CAR-16) et le texte des procédures reliées ; les responsables des services et les propriétaires des CI ; les points de préparation que le périmètre tient ou suit, leurs articles et leurs mentions. Il s'imprime et se télécharge en archive (CSV et textes). Chaque production est tracée (périmètre, date, auteur), jamais le fichier. Le poste de pilotage donne l'âge du dernier dossier ; au-delà de l'âge réglé (90 jours par défaut, SCM-27), relance aux gestionnaires (Relances). L'écran rappelle de le conserver hors ligne, en lieu sûr | 🔜 | 3 |

### 5.5. Assistance

Tout ce qui précède fonctionne sans modèle de langage. Quand l'Admin active la
[rédaction assistée](../redaction-assistee.md), trois textes peuvent être préparés à la demande.

| ID | Règle | Statut | Lot |
|---|---|---|---|
| SCM-50 | **Brouillons assistés** : trois tâches de la rédaction assistée ([RED-01](../redaction-assistee.md#3-règles)), activées une à une (RED-13), demandées par l'organisateur ou un gestionnaire du périmètre. **Scénario d'exercice**, sur un exercice Planifié : un scénario, des objectifs et une chronologie d'événements à annoncer aux participants, tirés des services visés, de leurs cartes, de leurs composants critiques et des constats des exercices précédents. **Point de situation**, sur une opération En cours : un texte court pour les décideurs — avancement, retards, étapes en échec, reprises, reprise projetée face au RTO, dernières décisions du journal. **Retour d'expérience**, sur un exercice Réalisé : ce qui a marché, ce qui a manqué, ce qui change, depuis les mesures, les écarts, le journal et les constats | 🔜 | 3 |
| SCM-51 | **Mêmes garanties que la rédaction assistée** : des sources lues dans les périmètres du demandeur (RED-03) et pseudonymisées ([OPT-24](../fonctionnalites-optionnelles.md#4-connecteur-de-modèle-de-langage)) ; une sortie validée, aux **faits vérifiés** : toute référence, date, heure, durée et tout nombre du brouillon figurent dans les sources (RED-07) ; une proposition visible de son seul demandeur, qui la corrige, l'accepte ou l'écarte (RED-09). Acceptée, elle remplit le scénario et les objectifs, ajoute une entrée « Point de situation » au journal, ou remplit le retour d'expérience, par les routes de la pratique et sous le nom de qui accepte (RED-10). Mesure et calibrage comme RED-11 et RED-12 : une tâche non calibrée reste coupée. Sans la fonctionnalité, rien ne manque : chaque texte se rédige à la main, et aucun calcul n'en dépend | 🔜 | 3 |
| SCM-52 | **Serveur MCP** : un outil `reconstruction_capacity`, en lecture seule ([MCP-05](../serveur-mcp.md#2-règles)), donne selon les droits du titulaire du jeton l'indice et son objectif, le niveau de chaque service avec ce qui lui manque, et les opérations en cours avec leur avancement et leur reprise projetée. L'assistant de chacun répond ainsi à « où en est la reconstruction ? » sans rien écrire | 🔜 | 3 |

## 6. Délais, calculs et alertes

| ID | Règle | Statut | Lot |
|---|---|---|---|
| SCM-20 | **Écarts mesurés**, signalés sans blocage sur l'exercice et sur la fiche du service (dernière épreuve) : un temps de reprise mesuré au-delà du RTO cible ; une perte de données constatée au-delà du RPO cible ; un temps de reprise mesuré au-delà de la durée estimée ([CAR-18](../cartographie-et-resilience.md#33-reconstruction)), qui signale une **estimation à revoir** ; une estimation incomplète est dite telle, jamais comparée | ✅ (2026-12-21) : `gaps` de chaque service visé, dans la fiche de l'exercice, le compte rendu et le rapport ; la durée estimée est relevée à la réalisation, conduite ou non ; la fiche du service montre sa dernière épreuve et ses écarts | 3 |
| SCM-21 | **Couverture à 12 mois**, relances sans blocage : un service En service avec un RTO cible doit avoir fait l'objet d'une Reprise réalisée depuis 12 mois. Pour un service dont la criticité atteint le niveau réglé (Élevée par défaut, SCM-27), seule une **épreuve**, à un format mesuré, le couvre ; pour les autres, un exercice Sur table suffit. Un service non couvert remonte à son responsable (Mon travail) et aux gestionnaires du périmètre du service (Relances), qui lisent ce qui manque : aucune Reprise, ou une Reprise Sur table là où une épreuve est attendue. Un périmètre sans Crise réalisée depuis 12 mois, tout format confondu, remonte à ses gestionnaires (Relances). Un exercice Réalisé ou Clos compte, à sa date de réalisation. Couvert ne veut pas dire éprouvé : seul un format mesuré donne le niveau 5 (SCM-34) | ✅ (2026-12-21) : calculée à chaque lecture de la console (`myContinuity`, `management.continuityFollowUps`) ; un service à exercer et à la preuve à confirmer tient sur une ligne, ses motifs réunis ; la ligne d'un périmètre sans exercice de crise mène au programme annuel | 3 |
| SCM-22 | **Échéances d'un exercice** ([console](../regles-metier.md#2-consoles-par-rôle)) : Planifié à 7 jours ou moins de sa date prévue → organisateur (Mon travail, « à préparer ») ; date prévue passée sans réalisation → **en retard**, organisateur (Mon travail) et gestionnaires du périmètre (Relances) ; Réalisé depuis plus longtemps que le délai réglé (30 jours par défaut, SCM-27) sans clôture → **retour d'expérience en retard**, mêmes destinataires | ✅ (2026-12-21) : calculées à chaque lecture de la console ; un exercice Préparé dont la date est passée est en retard lui aussi | 3 |
| SCM-23 | Notifications ([SOC-21](../regles-metier.md#8-notifications)) : exercice Préparé → participants ; J-7 d'un exercice Préparé → participants et organisateur ; départ et fin d'une opération → participants ; étape confiée → son intervenant ; étape En échec, reprise projetée au-delà du RTO (une fois par service) → organisateur et gestionnaires du périmètre ; service remis en état, reprise à prononcer → son responsable et les gestionnaires de son périmètre ; service repris → son responsable et les gestionnaires ; activation réelle ouverte → gestionnaires du périmètre ; en retard, retour d'expérience en retard (SCM-22) → organisateur ; service à exercer (SCM-21), preuve à confirmer (SCM-37) → son responsable, une fois | ✅ (2026-12-21) : les événements d'une action partent avec elle ; J-7, retards, service à exercer, preuve à confirmer et reprise projetée au-delà du RTO sont relevés par la tâche des événements datés (toutes les 15 minutes par défaut, SOC-21), une fois par libellé — un exercice replanifié, une nouvelle cause de preuve à confirmer relancent. Service remis en état, service repris : la notification ouvre le service et nomme l'exercice, que son responsable peut ne pas voir. Une étape saisie après coup (SCM-18) ne notifie pas la remise en état | 3 |
| SCM-24 | **Preuve NIS 2** : la preuve calculée de la résilience ([CAR-19](../cartographie-et-resilience.md#34-nis-2-et-pilotage)) s'enrichit, dans le périmètre de l'évaluation et figée à sa date : de l'indice et de la répartition des services par niveau ; des Reprises et des Crises réalisées depuis 12 mois, par format, activations réelles comprises ; des services éprouvés depuis 12 mois et de ceux dont le temps de reprise mesuré tient le RTO cible ; des preuves à confirmer ; des constats ouverts et des suites en retard ; du taux de préparation et de l'âge du dossier hors ligne. Mêmes thématiques que CAR-19, même route, pas de nouveau type de preuve | 🔜 | 3 |
| SCM-25 | **Tableau de conduite** d'une opération En cours : l'avancement (étapes Faites sur le total, par vague) ; les étapes **prêtes**, dont les prérequis sont Faits, dans l'ordre de SCM-12 ; les étapes **en retard**, dont la durée écoulée dépasse la durée prévue ; les étapes En échec. Pour chaque service visé : son RTO cible, le temps écoulé depuis T0, et sa **reprise projetée** : l'instant présent, plus la plus longue chaîne de durées restantes jusqu'à lui (durée prévue des étapes À faire ; pour une étape En cours, durée prévue moins durée écoulée, jamais négative). Le service est dit **tenable** si la projection reste dans T0 + RTO, **en risque** sinon, **dépassé** quand T0 + RTO est passé sans reprise, **à valider** quand toutes ses étapes sont Faites et que sa reprise n'est pas prononcée ; la projection est dite incomplète quand une étape restante n'a pas de durée. La **courbe de rétablissement** montre, au fil du temps, la part des services visés repris, pondérée par leur criticité (poids de SCM-35) | ✅ (2026-12-21) : `GET …/conduct`. Une étape d'un cycle de dépendances ne compte que pour elle dans la projection. Une opération terminée se lit à l'instant de sa fin. Un service sans RTO cible est dit tel, sans être tenable ni en risque | 3 |
| SCM-26 | **En direct** : le tableau de conduite et le poste de pilotage relisent leurs données sans recharger la page, toutes les 15 secondes pour la conduite, toutes les 60 pour le pilotage, tant que la page est à l'écran. Ils affichent l'heure de la dernière lecture, et disent quand le serveur ne répond plus : des données périmées ne passent pas pour fraîches. Aucune dépendance n'est ajoutée | ✅ (2026-12-21) : le poste de pilotage (60 secondes) et l'onglet Conduite de la fiche d'un exercice (15 secondes) relisent leurs données par le même crochet, `core/useLive` : relecture suspendue hors de l'écran et reprise au retour, heure de la dernière lecture, avertissement quand le serveur ne répond plus | 3 |
| SCM-27 | **Réglages** de l'Admin (Réglages › Paramétrage › Continuité). Trois **seuils** : l'écart au-delà duquel une durée mesurée est à revoir (25 % par défaut, de 5 à 100, SCM-17) ; l'âge au-delà duquel le dossier hors ligne est relancé (90 jours par défaut, de 30 à 365, SCM-42) ; le délai du retour d'expérience (30 jours par défaut, de 7 à 90, SCM-22). La **criticité à partir de laquelle la couverture exige une épreuve** : aucune, Élevée (défaut), Moyenne et Élevée, ou toutes (SCM-21). Les **quatre yeux** sur la reprise d'un service : non par défaut (SCM-14). Un réglage modifié vaut pour les opérations terminées ensuite, les reprises prononcées ensuite et les relances à venir : une durée déjà signalée le reste. Chaque changement est tracé au journal d'audit ([SOC-20](../regles-metier.md#9-traçabilité-commentaires-administration)). Les 12 mois des tests, des épreuves, de la couverture et des revues ne se règlent pas : ils sont ceux de [CAR-17](../cartographie-et-resilience.md#33-reconstruction) | ✅ (2026-12-21) : `GET`, `PUT /api/settings/continuity` et la page Réglages › Paramétrage › Continuité. Servent déjà le seuil des durées à revoir (SCM-17) et les quatre yeux (SCM-14) ; le délai du retour d'expérience et la criticité exigeant une épreuve servent SCM-22 et SCM-21 depuis l'étape 5c-1 ; l'âge du dossier hors ligne servira SCM-42 | 3 |

## 7. Liens avec les autres pratiques

| Lien | Sens | Règle | Statut |
|---|---|---|---|
| Exercice → Service | Services visés, reprise prononcée, temps de reprise mesuré, écarts sur la fiche du service | SCM-03, SCM-14, SCM-20 | 🔜 |
| Exercice → CI | Étapes du plan, tests de restauration enregistrés, durées à revoir sur la fiche de reconstruction | SCM-06, SCM-12, SCM-17, [CAR-15, CAR-17](../cartographie-et-resilience.md#33-reconstruction) | 🔜 |
| Incident majeur → Activation réelle | Reconstruction conduite et mesurée, reliée à l'incident | SCM-16, [INC-12](gestion-des-incidents.md#5-règles-de-gestion) | 🔜 |
| Changement, incident majeur → Service | Preuve à confirmer après un changement sur la carte du service, ou un incident majeur | SCM-37, [CHG-16](habilitation-des-changements.md#5-règles-de-gestion) | ✅ (2026-12-21) |
| Exercice → Amélioration | Constat suivi (source « Exercice », origine reliée) | SCM-07, [CSI-10](amelioration-continue.md#5-règles-de-gestion) | 🔜 |
| Exercice → Problème, Changement | Constat suivi | SCM-07 | 🔜 |
| Article → Préparation, Reconstruction | Article Publié, preuve d'un point de préparation ; procédure d'une étape | SCM-41, [KB-17](gestion-des-connaissances.md#5-règles-de-gestion), CAR-15 | 🔜 |
| Continuité → Évaluation NIS 2 | État de la capacité de reconstruction dans la preuve de la résilience ; scores déclarés au poste de pilotage | SCM-24, SCM-30, [CAR-19](../cartographie-et-resilience.md#34-nis-2-et-pilotage) | 🔜 |
| Continuité → Rédaction assistée, Serveur MCP | Trois brouillons à la demande ; un outil en lecture seule | SCM-50 à SCM-52 | 🔜 |

## 8. Console et indicateurs

Menu ([frontend § Navigation cible](../frontend.md#navigation-cible)) : **Pilotage › Capacité de
reconstruction** (gestionnaires) ; **Pratiques › Continuité**, après les niveaux de service :
registre des exercices, programme, préparation. La conduite s'ouvre depuis un exercice En cours. Pilotage › Capacité de reconstruction ✅ (2026-12-21) ; Pratiques › Continuité ✅ en partie (2026-12-21) : registre et fiche des exercices (services visés, participants, « Déclarer préparé », « Annuler l'exercice »), avec ses onglets Plan d'exécution (dresser, redresser, intervenants, mise hors champ, actions libres, feuille de conduite), Réalisation (réalisation sans conduite, puis son compte rendu) et Constats et clôture (constats, suites, retour d'expérience) ; Programme annuel et rapport d'exercice imprimable (2026-12-21) ; onglet Conduite de la fiche, et « Ouvrir une activation réelle » sur la fiche d'un incident majeur (2026-12-21) ; 🔜 préparation

Console ✅ en partie (2026-12-21, `GET /api/console` : `myContinuity`, `management.continuityUrgent`, `management.continuityFollowUps`) ; 🔜 points de préparation à revoir et dossier hors ligne trop ancien (étape 6) :
- **Urgent** (gestionnaires) : activations réelles en cours ; opérations dont un service est en
  risque ou dépassé (SCM-25).
- **Mon travail** : mes étapes d'une opération en cours ; exercices à préparer, en retard, retour
  d'expérience attendu (organisateur) ; services à exercer, preuves à confirmer (responsable du
  service) ; durées à revoir (propriétaire du CI).
- **Relances** (gestionnaires) : services non exercés depuis 12 mois ; périmètres sans exercice de
  crise ; exercices et retours d'expérience en retard ; preuves à confirmer ; points de préparation
  à revoir ; dossier hors ligne trop ancien.

| Indicateur | Calcul | Statut |
|---|---|---|
| Indice de capacité de reconstruction | SCM-35, avec la répartition par niveau et par criticité | 🔜 SCM-33 |
| Taux de réalisation du programme | Exercices réalisés / exercices prévus de l'année, hors annulés | 🔜 SCM-33 |
| Couverture des services | Services couverts au sens de SCM-21 / services avec un RTO cible ; dont éprouvés, à un format mesuré | 🔜 SCM-33 |
| Temps de validation | Reprise prononcée − remise en état, médiane et pire cas (SCM-14) | 🔜 SCM-33 |
| Objectifs de reprise tenus | Épreuves de la période dont le temps de reprise mesuré tient le RTO cible / épreuves de la période | 🔜 SCM-33 |
| Marge de reprise | Temps de reprise mesuré / RTO cible, médiane et pire cas | 🔜 SCM-33 |
| Dépendances découvertes | Étapes ajoutées pour un CI absent du plan, par épreuve | 🔜 SCM-33 |
| Durées révisées | Durées à revoir retenues ou écartées / durées à revoir | 🔜 SCM-33 |
| Délai du retour d'expérience | Clôture − réalisation, moyenne et maximum sur la période | 🔜 SCM-33 |
| Constats suivis | Constats avec une suite ou acceptés / constats, par gravité et par suite | 🔜 SCM-33 |
| Participation | Participants présents / participants désignés | 🔜 SCM-33 |
| Préparation | Taux de préparation (SCM-41) ; âge du dossier hors ligne (SCM-42) | 🔜 SCM-33 |

## 9. API

| Route | Policy | Rôle |
|---|---|---|
| `GET /api/continuity-exercises` (filtres `type`, `format`, `scenario`, `status`, `year`, `service`, `perimeter`), `GET /api/continuity-exercises/{id}` | User | Registre, fiche (SCM-01) ✅ (2026-12-21) : visibles de qui voit le périmètre de l'exercice, 404 sinon ; le registre en CSV (SCM-11) par `GET /api/continuity-exercises/export`, mêmes filtres ✅ (2026-12-21) : `format` étant un filtre du registre, l'export a sa propre route |
| `POST /api/continuity-exercises`, `PUT /api/continuity-exercises/{id}` | Manager (constats : participant) | Création, contenu, transitions (SCM-02 à SCM-09) ; ✅ en partie (2026-12-21) : création par un gestionnaire du périmètre (403 sinon), contenu, `serviceIds` et `participants` (les listes envoyées remplacent les précédentes ; absentes, rien ne change), `status` Préparé ou Annulé (avec `cancellationReason`) ; 400 pour une activation réelle, une Reprise sans service, un service qui n'est pas En service, un organisateur qui n'est pas gestionnaire du périmètre, un exercice clos ou annulé ; 🔜 le reste |
| `GET`, `POST /api/continuity-exercises/{id}/plan` | Lecture : User qui voit l'exercice ; écriture : organisateur ou gestionnaire du périmètre | `POST` dresse ou redresse le plan d'exécution d'un exercice Planifié ou Préparé (SCM-12) ; `GET` le rend, étape par étape (`hidden` pour le CI d'un périmètre que l'on ne voit pas) ; `GET …/plan?format=csv` : feuille de conduite ; 400 pour un exercice Sur table ou une Crise, ou une fois l'exercice démarré ; 403 pour qui n'est ni organisateur ni gestionnaire ✅ (2026-12-21) |
| `POST /api/continuity-exercises/{id}/realization` | Organisateur ou gestionnaire du périmètre | Réalisation sans conduite d'un exercice Préparé (SCM-05, SCM-06) : `performedOn`, `durationHours`, `result`, `presences` ; à un format mesuré, `services` (`serviceId`, `recoveryHours`, `dataLossHours`) et `steps` (`stepId`, `outcome` : Faite, En échec, Sans objet) ; rend l'exercice et ses étapes, avec `testRecorded` ; 400 pour une date future ou d'avant la création, une mesure sur un exercice non mesuré, une mesure ou une issue manquante, un exercice qui n'est pas Préparé ; 403 sinon ✅ (2026-12-21) |
| `POST /api/continuity-exercises/{id}/start`, `POST …/finish` | Organisateur, gestionnaire du périmètre | Départ, fin de l'opération (SCM-13, SCM-17) ; `start` ✅ (2026-12-21) : Préparé → En cours, T0 fixé, 400 sinon ; `finish` ✅ (2026-12-21) : `result` ; 400 si une étape est En cours ou si un service visé n'est ni repris ni non repris ; `PUT …/start` (SCM-18) : `startedAt` et `reason`, T0 corrigé |
| `GET /api/continuity-exercises/{id}/conduct` | User | Tableau de conduite (SCM-25) : `table` — avancement (`done`, `total`, `waves`), étapes `ready`, `running`, `late` et `failed`, `services` (temps écoulé, `projectedAt`, `incomplete`, `state` : tenable, en risque, dépassé, à valider, repris, non repris, sans RTO cible), `curve` (courbe de rétablissement) — et les dix dernières entrées du journal ✅ (2026-12-21) |
| `POST /api/continuity-exercises/{id}/steps`, `POST …/steps/{stepId}/start`, `…/finish`, `…/fail`, `PUT`, `DELETE …/steps/{stepId}` | Intervenant de l'étape, organisateur, gestionnaire | Étape ajoutée ; début, fin, échec ; intervenant et instants corrigés (SCM-13, SCM-18) ; ✅ en partie (2026-12-21), avant le démarrage, par l'organisateur ou un gestionnaire : `POST …/steps` ajoute une action libre (nom, vague, durée prévue, intervenant), `PUT` désigne l'intervenant, écarte l'étape du champ (`excluded`, avec `exclusionReason`) ou l'y remet, et retouche une action libre, `DELETE` retire une action libre (SCM-12) ; en cours d'opération (2026-12-21, SCM-13) : `POST …/steps/{stepId}/start` (À faire ou En échec → En cours), `…/finish` (→ Faite), `…/fail` (→ En échec), par l'intervenant de l'étape, l'organisateur ou un gestionnaire (403 sinon ; 400 hors d'une opération En cours ou au mauvais statut) ; `POST …/steps` y ajoute une action libre ou, avec `configurationItemId`, une dépendance découverte (409 si le CI a déjà son étape) ; `PUT` n'y change plus que l'intervenant ; `PUT …/steps/{stepId}/times` (2026-12-21, SCM-18) : `startedAt`, `endedAt`, `outcome` (Faite, En échec), par l'organisateur ou un gestionnaire, jusqu'à la clôture |
| `POST /api/continuity-exercises/{id}/services/{serviceId}/recovery` | Qui a autorité sur le service : son responsable, un gestionnaire de son périmètre (« non repris » : aussi l'organisateur) | Reprise prononcée (`dataLossHours`, `recoveredAt` facultatif, `comment` si elle est partielle), ou « non repris » (`notRecovered`, `reason`) (SCM-14) ; En cours, ou Réalisé pour corriger ; 403 sinon 403 pour l'organisateur quand les quatre yeux sont réglés ✅ (2026-12-21) |
| `GET`, `POST /api/continuity-exercises/{id}/log` | User ; écriture : participant, organisateur, gestionnaire | Journal de l'opération (SCM-15) : `kind` (Décision, Fait marquant, Difficulté, Point de situation) et `text` (2 000 caractères) ; écriture En cours ou Réalisé (400 sinon), 403 pour qui ne participe pas ; aucune modification ni suppression ✅ (2026-12-21) |
| `POST /api/incidents/{id}/activation` | Manager du périmètre de l'incident | Ouvre une activation réelle depuis un incident majeur (SCM-16) : `serviceIds` (par défaut le service de l'incident), `startedAt` et `reason` pour un T0 autre que la création de l'incident, `scenarioKind` ; 400 si l'incident n'est pas majeur ou ne vise aucun service ; 409 s'il en a déjà une En cours ✅ (2026-12-21) |
| `GET`, `POST /api/continuity-exercises/{id}/findings`, `PUT`, `DELETE …/findings/{findingId}` | Lecture : User qui voit l'exercice ; ajout : participant, organisateur, gestionnaire du périmètre ; suite et retrait : organisateur, gestionnaire | Constats (SCM-04, SCM-07) : `text`, `severity` (Mineur par défaut) ; `PUT` avec `linkedReference` (problème, changement ou amélioration visibles) ou `accepted` et `acceptanceReason` ; 400 pour un Majeur accepté, une référence inconnue, un exercice Clos ou Annulé ✅ (2026-12-21) |
| `POST /api/continuity-exercises/{id}/findings/{findingId}/improvement` | Organisateur, gestionnaire du périmètre | Amélioration proposée depuis un constat (SCM-07) ; 409 si le constat a déjà une suite ✅ (2026-12-21) |
| `POST /api/continuity-exercises/{id}/closure` | Organisateur, gestionnaire du périmètre | Clôture d'un exercice Réalisé, avec `feedback` (SCM-08) ; 400 sans retour d'expérience, avec un constat sans suite ou un constat Majeur accepté ✅ (2026-12-21) |
| `DELETE /api/continuity-exercises/{id}` | Admin | Suppression ✅ (2026-12-21) : participants et services visés partent avec l'exercice |
| `GET /api/continuity-exercises/programme?year=&perimeter=` | User | Programme annuel (SCM-10), sur les périmètres que l'on voit ou sur l'un d'eux (403 s'il n'est pas vu) : `counts` (prévus, réalisés, annulés, en retard, taux de réalisation et de participation), `exercises`, `activations`, `services` (dernière Reprise), `perimeters` (dernière Crise), `scenarios` (dernière fois jouée, dans les 36 mois ou non) ; `?format=csv` : les exercices de l'année ✅ (2026-12-21) |
| `GET /api/continuity/capacity?perimeter=` | Manager (Admin : tous) | Poste de pilotage : indice, objectif, niveaux, priorités, opérations en cours, preuves, organisation (SCM-30, SCM-34 à SCM-37) ; ✅ en partie (2026-12-19) : indice, formule, niveau moyen pondéré, indice des services Élevée, répartition par niveau et par criticité, niveau de chaque service et ce qui lui manque (SCM-34, SCM-35), dans l'ordre des priorités et avec le gain d'indice de son prochain niveau, `nextLevelGain` (SCM-36, 2026-12-21) ; `target` (2026-12-21), l'objectif du périmètre lu, avec son écart (`gap`), `reached` et `overdue`, `null` sans objectif ou sur plusieurs périmètres ; gestionnaires, sur leurs périmètres ou l'un d'eux (403 sinon) ; 🔜 le reste |
| `GET /api/continuity/capacity/services?perimeter=&criticality=&level=` | Manager (Admin : tous) | Par service, avec ce qui manque (SCM-31), dans l'ordre des priorités : `total`, le nombre de services du champ avant filtre, et `services` ; filtres cumulables, criticité (Élevée, Moyenne, Faible) et niveau (0 à 5), 400 sinon ; 403 hors de ses périmètres gérés ; `?format=csv` : le tableau filtré (référence, service, criticité, niveau, RTO et RPO cibles, durée estimée, ce qui manque), avec le gain d'indice du niveau suivant (SCM-36), ouvert tel quel par Excel ✅ (2026-12-21) ; dernière épreuve, temps de reprise mesuré, écarts et preuve à confirmer ✅ (2026-12-21) |
| `GET /api/continuity/capacity/history?perimeter=&months=12` | Manager (Admin : tous) | Relevés hebdomadaires (SCM-32), sur 1 à 60 mois : `weeks` (lundi, indice, niveau moyen pondéré, nombre de services, répartition par niveau, version de la formule), `comparison` (le relevé d'au moins trois mois avant le dernier, et l'écart d'indice ; `null` sans lui), `target` (l'objectif du périmètre), `services` (un niveau par semaine, `null` quand le service n'y figurait pas) ; 400 hors bornes, 403 hors de ses périmètres gérés ✅ (2026-12-21) |
| `POST /api/continuity/capacity/simulation?perimeter=` | Manager (Admin : tous) | Simulation (SCM-36) : `levels`, une ligne par service du champ, `serviceId` et `level` (0 à 5) ; rend `index`, `simulatedIndex`, `gain`, le niveau moyen pondéré simulé, l'objectif du périmètre avec son écart et son écart simulé (`null` sans objectif), et les services simulés ; rien n'est enregistré ; 400 sans ligne, niveau hors bornes, service en double ou hors du champ ; 403 hors de ses périmètres gérés ✅ (2026-12-21) |
| `PUT /api/continuity/capacity/target?perimeter=` | Manager du périmètre (Admin : tous) | Objectif : `index` (1 à 100) et `dueOn`, l'échéance, aujourd'hui au plus tôt (SCM-35) ; rend l'objectif et son écart ; 400 hors bornes, sans échéance ou sans périmètre, 403 hors de ses périmètres gérés, 404 périmètre inconnu ✅ |
| `DELETE /api/continuity/capacity/target?perimeter=` | Manager du périmètre (Admin : tous) | Retire l'objectif (SCM-35) ; 204, qu'il y en ait un ou non ✅ |
| `GET /api/services/{id}/continuity-proof` | User | Niveau du service et ce qui lui manque, dernière épreuve et ses écarts, preuve à confirmer et ses causes, dernière attestation (SCM-20, SCM-34, SCM-37) ; l'exercice n'est nommé que si on le voit ✅ (2026-12-21) |
| `POST /api/services/{id}/proof-confirmation` | Manager du périmètre du service | « Preuve maintenue », avec `reason` (SCM-37) ; 400 s'il n'y a rien à confirmer, 403 sinon ✅ (2026-12-21) |
| `GET /api/continuity/preparation?perimeter=`, `PUT /api/continuity/preparation/{pointId}?perimeter=` | Manager du périmètre | État de préparation (SCM-41) 🔜 |
| `GET`, `PUT /api/settings/preparation-points` | Admin | Points de préparation (SCM-40) 🔜 |
| `GET`, `PUT /api/settings/continuity` | Lecture : User ; écriture : Admin | Réglages : `durationGapPercent` (5 à 100), `offlineKitDays` (30 à 365), `feedbackDays` (7 à 90), `proofCriticality` (Aucune, Élevée, Moyenne et Élevée, Toutes), `fourEyes` ; un champ absent ne change pas ; 400 hors bornes ; chaque changement au journal d'audit (SCM-27) ✅ (2026-12-21) ; 🔜 périmètres qui tiennent leur préparation (SCM-41) |
| `POST /api/continuity-exercises/{id}/steps/{stepId}/duration-review` | Propriétaire du CI de l'étape, gestionnaire de son périmètre | Durée mesurée à revoir : `retain` la retient comme durée de reconstruction du CI, sinon elle est écartée (SCM-17) ; 400 s'il n'y a rien à revoir ✅ (2026-12-21) |
| `POST /api/continuity/offline-kit?perimeter=`, `GET /api/continuity/offline-kit?perimeter=` | Manager du périmètre | Produit le dossier hors ligne et le trace ; date du dernier (SCM-42) 🔜 |

Type de lien inter-processus : `exercise` (préfixe `EXE`). La preuve de la résilience garde sa
route (`POST /api/assessments/{id}/responses/{requirementId}/resilience-evidence`, CAR-19) et porte
l'état de la capacité (SCM-24). Les brouillons assistés passent par les routes de la rédaction
assistée (`POST /api/assisted-drafting/requests`, tâches `exercise-scenario`, `situation-report`
et `exercise-feedback`, SCM-50).

## 10. Scénarios d'acceptation

- **SCM-05** — *Étant donné* une Reprise Sur table Préparée, *quand* l'organisateur enregistre sa réalisation avec un temps de reprise mesuré, *alors* 400 ; sans mesure, la réalisation passe, et aucun test de restauration n'est enregistré.
- **SCM-06** — *Étant donné* une Reprise en Simulation dont l'étape « Portail Sinistre » est Faite et celle de sa VM En échec, *quand* la réalisation est enregistrée le 2027-03-10, *alors* « Portail Sinistre » a un test de restauration Réussi du 2027-03-10 qui cite l'exercice, sa relance à 12 mois disparaît, et la VM a un test Échoué de la même date ; pour un CI d'un périmètre que l'organisateur ne gère pas, l'exercice signale « test non enregistré ».
- **SCM-08** — *Étant donné* un exercice Réalisé avec un constat Majeur accepté, *quand* on le clôt, *alors* 400 qui cite le constat ; relié à une amélioration, la clôture passe.
- **SCM-12** — *Étant donné* deux services qui partagent un serveur physique, *quand* on dresse le plan d'une Reprise qui les vise tous deux, *alors* le serveur n'a qu'une étape, en vague 1, et les étapes d'une même vague commencent par celles du service de criticité Élevée.
- **SCM-13** — *Étant donné* une opération En cours, *quand* un intervenant lance l'application avant que sa VM soit Faite, *alors* l'étape passe En cours, signalée « avant ses prérequis », et le journal le note ; *quand* un User qui n'est ni l'intervenant, ni l'organisateur, ni gestionnaire tente de la terminer, *alors* 403.
- **SCM-14** — *Étant donné* une opération partie à 09:00, organisée par un gestionnaire du périmètre Siège, qui vise « Messagerie » (Siège, RTO cible de 4 heures) et « Paie » (périmètre RH), *quand* il prononce la reprise de « Messagerie » à 12:30, la dernière étape de sa carte Faite à 12:10, *alors* le temps de reprise mesuré est de 3,5 heures, la reprise est complète et le temps de validation de 20 minutes ; *quand* il prononce celle de « Paie », *alors* 403 : elle revient à son responsable ou à un gestionnaire du périmètre RH. Les quatre yeux réglés, il ne prononce plus celle de « Messagerie » non plus. *Quand* une étape de la carte est encore À faire, *alors* la reprise n'est acceptée qu'avec un commentaire, et elle est partielle.
- **SCM-16** — *Étant donné* un incident majeur créé à 08:12 sur le service « Messagerie », *quand* un gestionnaire de son périmètre ouvre une activation réelle, *alors* elle est En cours, vise « Messagerie », part de 08:12 et l'incident la cite ; *quand* il en ouvre une seconde, *alors* 409.
- **SCM-17** — *Étant donné* une étape prévue pour 2 heures et Faite en 3, au seuil par défaut, *quand* l'opération se termine, *alors* la fiche de reconstruction du CI affiche « 3 h mesurées, à revoir » ; *quand* un service visé n'est ni repris ni non repris, *alors* la fin est refusée (400).
- **SCM-18** — *Étant donné* une opération menée sur le papier, *quand* l'organisateur saisit le lendemain les instants de chaque étape, *alors* ils sont acceptés, marqués « saisi après coup » et tracés ; un instant antérieur à T0 ou futur est refusé (400).
- **SCM-20** — *Étant donné* un service au RTO cible de 4 heures et à la durée estimée de 3 heures, *quand* une épreuve mesure 5 heures, *alors* l'exercice et la fiche du service signalent le dépassement du RTO cible et une estimation à revoir, sans rien bloquer.
- **SCM-21** — *Étant donné* le réglage par défaut et un service de criticité Élevée au RTO cible de 4 heures, exercé Sur table il y a 3 mois et éprouvé pour la dernière fois il y a 13 mois, *alors* il figure parmi les services à exercer de son responsable, avec la mention qu'une épreuve est attendue ; un service de criticité Faible exercé Sur table il y a 3 mois n'y figure pas, un service sans RTO cible non plus.
- **SCM-24** — *Étant donné* une évaluation En cours du périmètre Siège et l'exigence `15.1-EI/EE`, *quand* un User joint l'état de la résilience, *alors* la preuve donne aussi l'indice et les épreuves du seul Siège ; sur l'exigence `14.1-EI/EE`, 400, comme aujourd'hui.
- **SCM-25** — *Étant donné* un serveur (2 h), sa VM (1 h) et l'application (3 h) d'un service au RTO cible de 4 heures, *quand*, deux heures et demie après T0, le serveur est Fait et la VM En cours depuis 30 minutes, *alors* la reprise est projetée à T0 + 6 heures et le service est en risque ; à T0 + 4 heures sans reprise, il est dépassé.
- **SCM-27** — *Étant donné* le seuil d'écart porté à 60 % par l'Admin, *quand* une étape prévue pour 2 heures est Faite en 3, *alors* aucune durée n'est à revoir ; le changement de seuil est tracé, et une durée signalée avant lui le reste.
- **SCM-31** — *Étant donné* deux services d'un périmètre, l'un de criticité Élevée au niveau 1, l'autre Faible au niveau 2, *quand* son gestionnaire filtre le tableau sur le niveau 2, *alors* seul le second paraît, avec le CI sans durée qui lui manque, et le total reste de 2 ; l'export CSV porte la même ligne, et un titre qui commence par « = » y reste du texte.
- **SCM-34** — *Étant donné* un service cartographié, aux RTO et RPO cibles fixés, dont un CI n'a pas de durée de reconstruction, *alors* il est au niveau 2 et « ce qui manque » nomme ce CI ; la durée saisie et l'estimation dans le RTO, il passe au niveau 3 ; ses CI tous testés depuis moins de 12 mois, au niveau 4.
- **SCM-34** — *Étant donné* un service aux RTO et RPO cibles fixés qui repose sur 500 CI complets (501 nœuds avec le service, carte tronquée d'un nœud, CAR-05), *alors* il est au niveau 2 et « ce qui manque » dit que la carte est tronquée ; avec 499 CI, la carte est entière et il est au niveau 3.
- **SCM-35** — *Étant donné* trois services En service : A, Élevée, niveau 5 ; B, Moyenne, niveau 3 ; C, Faible, niveau 1, *alors* l'indice vaut 100 × (15 + 6 + 1) / 30, soit 73, et le niveau moyen pondéré 3,7.
- **SCM-35** — *Étant donné* un périmètre à l'indice 20, *quand* son gestionnaire vise 60 pour une échéance à venir, *alors* l'écart est de −40 et l'objectif n'est ni atteint ni en retard ; visé à 15, il est atteint, avec 5 points d'avance ; l'échéance passée sans que l'indice y soit, il est en retard ; le gestionnaire d'un autre périmètre ne le fixe pas (403).
- **SCM-36** — *Étant donné* les mêmes services, *alors* le gain d'indice du prochain niveau est de 6,7 pour B et de 3,3 pour C ; *quand* on simule B au niveau 4, *alors* l'indice simulé vaut 80 et rien n'est enregistré.
- **SCM-37** — *Étant donné* un service éprouvé le 2027-03-10, *quand* un changement Normal est mis en œuvre le 2027-04-02 sur un CI de sa carte, *alors* le service garde son niveau, signalé « preuve à confirmer », et figure dans Mon travail de son responsable avec le changement ; *quand* un gestionnaire atteste « preuve maintenue », *alors* le signal tombe et le motif est tracé.
- **SCM-41** — *Étant donné* le point « Médias d'installation » Prêt pour l'organisation, prouvé par un article Publié, *quand* la date de revue de l'article est passée, *alors* le point passe « À revoir » pour l'organisation et pour chaque périmètre qui suit son état, sort du taux de préparation et figure dans Relances ; *quand* on relie un article au point sensible « Cas des identifiants bris de glace », *alors* 400 : sa preuve est une mention réservée aux gestionnaires.
- **SCM-42** — *Étant donné* un périmètre dont le dernier dossier hors ligne date de 91 jours, au réglage par défaut, *alors* il figure dans Relances des gestionnaires, et le poste de pilotage donne son âge.
- **SCM-51** — *Étant donné* la tâche « Point de situation » activée et une opération En cours, *quand* l'organisateur demande un brouillon qui annonce une reprise à une heure absente des sources, *alors* le brouillon est écarté (« fait absent des sources ») ; conforme, il est proposé au seul organisateur, et accepté, il devient une entrée du journal sous son nom.

## 11. Sources et attributions

S-Aloha s'appuie sur les textes ci-dessous. Il en reprend des idées et des principes, reformulés ;
il n'en reproduit pas le texte, hors la structure des points de préparation (§ 5.4). Aucun de ces
organismes n'a validé S-Aloha : les citer n'emporte ni reconnaissance ni caution de leur part.

| Source | Droits | Ce que la pratique en reprend |
|---|---|---|
| **ANSSI**, *Préparer la remédiation*, collection « Cyberattaques et remédiation », version 1.0, janvier 2026 — <https://cyber.gouv.fr/piloter-la-remediation-dun-incident-cyber> | Licence Ouverte / Open Licence 2.0 (Etalab) | La référence, le thème et l'intitulé des 27 points de préparation (SCM-40) ; le principe d'un kit gardé hors du système d'information (SCM-42) |
| **ANSSI**, *Cyberattaques et remédiation : piloter la remédiation*, version 1.0, décembre 2023 — même adresse | Licence Ouverte / Open Licence 1.0 (Etalab) | Des principes de pilotage : un pilote, un suivi d'actions, un point de situation pour les décideurs, une reprise validée avec le métier, des conditions de sortie (SCM-13 à SCM-17) |
| **Commission européenne**, règlement d'exécution (UE) 2024/2690 du 17 octobre 2024, annexe, point 4 — <http://data.europa.eu/eli/reg_impl/2024/2690/oj> | Texte officiel de l'Union européenne | Les exigences auxquelles la pratique répond : ordre et objectifs de reprise, plans testés à intervalles planifiés et après un incident ou un changement significatif, tests de restauration |
| **ENISA**, *NIS2 Technical Implementation Guidance*, version 1.0, juin 2025, doi:10.2824/2702548 — <https://www.enisa.europa.eu/publications/nis2-technical-implementation-guidance> | © ENISA, 2025 ; Creative Commons Attribution 4.0 (CC BY 4.0) | Des recommandations, reformulées : test annuel, journal d'activation et d'exécution, plans accessibles pendant une panne, critères de l'ordre de reprise |
| **NIST**, SP 800-184 *Guide for Cybersecurity Event Recovery* (2016), doi:10.6028/NIST.SP.800-184 ; SP 800-84 (2006) ; *Cybersecurity Framework* 2.0 (2024) | Publications du gouvernement des États-Unis, non soumises au droit d'auteur aux États-Unis ; attribution souhaitée par le NIST | Des principes : mesures de reprise produites par l'action, exercice sur table ou exécuté, étapes de la reprise |
| **Carnegie Mellon University** pour la CISA, *Cyber Resilience Review (CRR) : Method Description and Self-Assessment User Guide*, avril 2020 | © 2020 Carnegie Mellon University ; aucun extrait repris | Le seul principe de niveaux cumulatifs (SCM-34) |
| **Argonne National Laboratory**, *Resilience Measurement Index: An Indicator of Critical Infrastructure Resilience*, ANL/DIS-13-01, 2013 — <https://www.osti.gov/biblio/1087819> | Rapport d'un laboratoire du département de l'Énergie des États-Unis ; aucun extrait repris | Le principe d'un indice de 0 à 100, relatif, qui sert à prioriser et à simuler (SCM-35, SCM-36) |
| ***Disaster Recovery Journal***, *Business Continuity Glossary* — <https://drj.com/bc_glossary_index/r/> | © Disaster Recovery Journal ; définitions non reproduites | Les notions de capacité démontrée, RTC et RPC (SCM-14, SCM-20) |
| **ISO**, ISO 22301:2019 ; **ISO/IEC**, ISO/IEC 27031:2025 | © ISO ; normes citées par leur numéro, aucun extrait | Le principe d'un programme d'exercices et d'une évaluation mesurée |
| **Union européenne**, règlement (UE) 2022/2554 (DORA), article 11 | Texte officiel de l'Union européenne | La fréquence annuelle des tests, pour les entités financières |
| **aDRI**, Indice de Résilience Numérique, 2026 — <https://digitalresilienceinitiative.org/> | Référentiel sous licence Creative Commons non commerciale ; non repris | Rien : cité pour s'en distinguer (§ 1) |
| Bruneau et al., « A Framework to Quantitatively Assess and Enhance the Seismic Resilience of Communities », *Earthquake Spectra*, 19 (4), 2003 | Article scientifique ; aucun extrait repris | L'idée d'une courbe de rétablissement (SCM-25) |
