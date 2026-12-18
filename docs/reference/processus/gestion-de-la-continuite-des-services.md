# 🛟 Gestion de la continuité des services

> Prouver que l'organisation sait **reprendre ses services** et **tenir une crise** : des
> exercices de reprise et de crise, leur programme et leurs résultats, et le **pilotage de la
> capacité de reconstruction** dans le temps. Pratique ITIL *Service continuity management*,
> qui s'appuie sur la [cartographie et résilience](../cartographie-et-resilience.md). Préfixe des
> règles : **SCM**. Socle commun et conventions (✅ / 🔜, lots) : [règles métier](../regles-metier.md).
> Décision : [ADR-0032](../../decisions/adr-0032-gestion-de-la-continuite-des-services.md).
> <!-- site:hors -->Spécifiée le 2026-12-18 (chantier F20, #735), 20 règles en lot 3, aucune faite.<!-- /site:hors -->

<sub>[← Règles métier](../regles-metier.md) · [Toutes les pratiques](readme.md) · [Cartographie et résilience](../cartographie-et-resilience.md)</sub>

## 1. Objectif et périmètre

La cartographie dit ce dont un service dépend, dans quel ordre le reconstruire et en combien de
temps, **sur le papier**. Seul un exercice dit si c'est vrai : le service a-t-il repris dans son
RTO cible, les procédures ont-elles servi, l'organisation a-t-elle su décider pendant la crise ?
Cette pratique tient le **programme** des exercices, enregistre leurs **résultats** mesurés contre
les cibles, fait suivre leurs **constats**, et montre comment la capacité de reconstruction de
l'organisation **évolue**.

Ce qui existe déjà, et qu'elle ne refait pas :

| Existant | Règle |
|---|---|
| RTO et RPO cibles des services, carte d'un service | [CAR-04, CAR-05](../cartographie-et-resilience.md#31-modèle-et-carte) |
| Incohérences de continuité, composants critiques | [CAR-13, CAR-14](../cartographie-et-resilience.md#32-résilience) |
| Fiche de reconstruction, ordre en vagues, tests de restauration par CI, durée estimée | [CAR-15 à CAR-18](../cartographie-et-resilience.md#33-reconstruction) |
| Preuve calculée de la résilience, indicateurs de la résilience | [CAR-19, CAR-20](../cartographie-et-resilience.md#34-nis-2-et-pilotage) |
| Registre d'amélioration continue, source et origine d'une amélioration | [CSI-01, CSI-10](amelioration-continue.md#5-règles-de-gestion) |
| Pièces jointes, journal d'audit, notifications | [SOC-25, SOC-20](../regles-metier.md#9-traçabilité-commentaires-administration), [SOC-21](../regles-metier.md#8-notifications) |

Le référentiel NIS 2 embarqué consacre son objectif 15 aux exercices (« Exercices, tests et
entraînements », 15.1-EI/EE, 15.2-EE, 15.3-EE ; ISO 27001 7.2 et 7.3, ISO 27002 5.30 et 6.3), et
ses objectifs 13 (continuité et reprise d'activité) et 14 (gestion de crise) en dépendent
([conformité NIS 2](conformite-nis2.md)).

**Hors périmètre** :
- la **conduite d'une crise réelle** (main courante, cellule de crise en temps réel) : une crise
  réelle se suit comme un incident majeur ([gestion des incidents](gestion-des-incidents.md)) et,
  si elle est cyber, par ses [déclarations réglementaires](declarations-reglementaires.md) ;
- l'**analyse d'impact métier** (impacts dans le temps, par service) : à décider avec un besoin
  réel ;
- la planification automatique des exercices ;
- tout **modèle de langage** : comme la cartographie, tout se calcule.

## 2. Rôles et droits

| Rôle | Rôle applicatif | Responsabilités |
|---|---|---|
| Responsable de la continuité (RPCA) | Manager | Tient le programme, suit la couverture et la capacité de reconstruction |
| Organisateur d'un exercice | Manager | Prépare l'exercice, enregistre sa réalisation, rédige le retour d'expérience, le clôt |
| Participant | User | Prend part à l'exercice, complète ses mesures et ses constats |
| Responsable d'un service | User ou Manager | Voit quand son service doit être exercé ([SLM-01](gestion-des-niveaux-de-service.md)) |

| Action | User | Manager | Admin | Statut |
|---|---|---|---|---|
| Consulter le registre, le programme et un exercice | ✔ | ✔ | ✔ | 🔜 SCM-01 |
| Compléter les mesures et les constats d'un exercice dont on est participant | ✔ | ✔ | ✔ | 🔜 SCM-04 |
| Créer, préparer, enregistrer la réalisation, clore, annuler | ✘ | ✔ | ✔ | 🔜 SCM-02 |
| Supprimer un exercice | ✘ | ✘ | ✔ | 🔜 SCM-02 |
| Voir le pilotage de la capacité de reconstruction | ✘ | ✔ (périmètres gérés) | ✔ | 🔜 SCM-30 |

Un exercice appartient à un **périmètre** et se voit de qui voit ce périmètre ; les services du
catalogue, référentiel partagé, sont visibles de tous ([PER-05](../perimetres.md)).

## 3. Données

Exercice (`ContinuityExercises`, `EXE-AAAA-NNNN`) ; champs communs :
[socle](../regles-metier.md#5-règles-communes-aux-processus).

| Champ | Type | Oblig. | Valeurs / règle | Statut |
|---|---|---|---|---|
| `Type` | texte 20 | ✔ | **Reprise** (un ou plusieurs services remis en marche, mesurés contre leurs cibles) ou **Crise** (l'organisation mise en situation : décision, communication, coordination) | 🔜 |
| `Format` | texte 20 | ✔ | Sur table, Simulation, Grandeur réelle | 🔜 |
| `Title` | texte 200 | ✔ | | 🔜 |
| `PerimeterId` | lien | ✔ | Périmètre de l'exercice ([PER](../perimetres.md)) | 🔜 |
| `PlannedOn` | date du calendrier | ✔ | Date prévue ([ORG-11](../organisation.md)) | 🔜 |
| `OrganizerId` | utilisateur | ✔ | Un Manager ; par défaut, le créateur | 🔜 |
| `Scenario`, `Objectives` | texte | à la préparation | Situation simulée (ex. chiffrement du stockage, perte du site principal) ; ce que l'exercice doit montrer | 🔜 |
| Participants (`ExerciseParticipants`) | liens | à la préparation | Utilisateurs ou groupes ; au moins un | 🔜 SCM-04 |
| Services visés (`ExerciseServices`) | liens | Reprise | Services du catalogue En service ; au moins un pour une Reprise, facultatifs pour une Crise. Par service, à la réalisation d'une Reprise : **RTO mesuré** et **RPO constaté** (heures, une décimale, positifs ou nuls) | 🔜 SCM-03, SCM-05 |
| CI exercés (`ExerciseConfigurationItems`) | liens | | CI de la carte d'un service visé ([CAR-05](../cartographie-et-resilience.md#31-modèle-et-carte)) ; à la réalisation : Réussi ou Échoué | 🔜 SCM-03, SCM-06 |
| `PerformedOn`, `DurationHours` | date du calendrier, heures | à la réalisation | Date de réalisation, jamais dans le futur ([ORG-12](../organisation.md)) ; durée, une décimale, positive | 🔜 SCM-05 |
| `Result` | texte 20 | à la réalisation | Atteint, Partiellement atteint, Non atteint (au regard des objectifs) | 🔜 SCM-05 |
| Constats (`ExerciseFindings`) | liste | | Texte (500), gravité (Mineur, Majeur), suite : une amélioration, un problème ou un changement relié, ou **accepté** avec un motif | 🔜 SCM-07 |
| `Feedback` | texte | à la clôture | Retour d'expérience : ce qui a marché, ce qui a manqué, ce qui change | 🔜 SCM-08 |
| `CancellationReason` | texte | si annulé | | 🔜 SCM-09 |

Pièces jointes de l'exercice : compte rendu, chronologie, main courante de l'exercice
([SOC-25](../regles-metier.md#9-traçabilité-commentaires-administration)).

Relevé de la capacité de reconstruction (`ReconstructionCapacitySnapshots`) : une ligne par
semaine et par périmètre, et une pour l'ensemble, portant les mesures de SCM-30 à leur date
(SCM-32). Il ne se modifie pas.

## 4. Cycle de vie

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Planifie : Manager
    Planifie --> Prepare : scénario, objectifs, participants
    Prepare --> Realise : date, durée, résultat, mesures
    Realise --> Clos : retour d'expérience, constats soldés
    Planifie --> Annule : motif
    Prepare --> Annule : motif
    Planifie : Planifié
    Prepare : Préparé
    Realise : Réalisé
    Annule : Annulé
```

| De → Vers | Qui | Conditions (400 sinon) | Effets |
|---|---|---|---|
| — → Planifié | Manager | Type, format, titre, périmètre, date prévue ; une Reprise vise au moins un service (SCM-03) | Inscrit au programme de l'année de sa date prévue (SCM-10) |
| Planifié → Préparé | Organisateur ou gestionnaire du périmètre | Scénario, objectifs, au moins un participant | Participants notifiés (SCM-23) |
| Préparé → Réalisé | Organisateur ou gestionnaire du périmètre | Date de réalisation, durée, résultat ; une Reprise : RTO mesuré et RPO constaté de chaque service visé, résultat de chaque CI exercé (SCM-05) | Tests de restauration enregistrés (SCM-06) ; écarts calculés (SCM-20) |
| Réalisé → Clos | Organisateur ou gestionnaire du périmètre | Retour d'expérience ; chaque constat a une suite, ou est accepté s'il est Mineur (SCM-08) | Exercice figé |
| Planifié, Préparé → Annulé | Organisateur ou gestionnaire du périmètre | Motif | Reste au registre, compté comme annulé au programme (SCM-09) |

Clos et Annulé sont des statuts finaux : un exercice à refaire est un nouvel exercice.

## 5. Règles de gestion

### 5.1. Exercices

| ID | Règle | Statut | Lot |
|---|---|---|---|
| SCM-01 | **Registre des exercices** (filtres : type, format, statut, année, service visé, périmètre) et **fiche** ; un exercice appartient à un périmètre, visible de qui le voit ([PER-05](../perimetres.md)) | 🔜 | 3 |
| SCM-02 | Créer, préparer, enregistrer la réalisation, clore et annuler : un **Manager**, organisateur de l'exercice ou gestionnaire de son périmètre ; supprimer : Admin ; transitions selon le § 4 ([SOC-05](../regles-metier.md#5-règles-communes-aux-processus)) | 🔜 | 3 |
| SCM-03 | **Services et CI visés** : une Reprise vise au moins un service du catalogue En service ; ses CI exercés se choisissent dans la carte de ces services ([CAR-05](../cartographie-et-resilience.md#31-modèle-et-carte)), un CI hors de ces cartes : 400. Une Crise peut ne viser aucun service. Les services et les CI se changent jusqu'à la réalisation | 🔜 | 3 |
| SCM-04 | Les **participants** (utilisateurs, ou membres des groupes désignés) complètent les mesures et les constats tant que l'exercice est Préparé ou Réalisé ; tout se fige à la clôture | 🔜 | 3 |
| SCM-05 | **Réalisation** : date de réalisation, ni dans le futur ([ORG-12](../organisation.md)) ni avant la création de l'exercice ; durée positive ; résultat. Une Reprise exige le RTO mesuré et le RPO constaté de chaque service visé, et le résultat de chaque CI exercé | 🔜 | 3 |
| SCM-06 | **Tests de restauration** : la réalisation d'une Reprise enregistre, pour chaque CI exercé, un test de restauration ([CAR-17](../cartographie-et-resilience.md#33-reconstruction)) daté de la réalisation, du résultat du CI, au nom de l'organisateur, avec la référence de l'exercice en commentaire et un lien vers lui. Ces tests comptent comme les autres : un test réussi complète la fiche de reconstruction (CAR-15) et lève la relance à 12 mois (CAR-17). Supprimer l'exercice ne les supprime pas | 🔜 | 3 |
| SCM-07 | **Constats et suites** : chaque constat reçoit une suite. « Proposer une amélioration » crée une amélioration Proposée au registre d'amélioration continue, source « **Exercice** », l'exercice relié comme origine ([CSI-10](amelioration-continue.md#5-règles-de-gestion)), à valider par un gestionnaire. Un problème ou un changement existant peut aussi être relié. Un constat Mineur peut être **accepté**, avec un motif | 🔜 | 3 |
| SCM-08 | **Clôture** : le retour d'expérience est exigé, et chaque constat a sa suite ; un constat **Majeur** ne s'accepte pas, il exige une amélioration, un problème ou un changement | 🔜 | 3 |
| SCM-09 | **Annulation** : un exercice Planifié ou Préparé s'annule avec un motif ; il reste au registre et compte au programme comme annulé | 🔜 | 3 |
| SCM-10 | **Programme annuel**, par périmètre (gestionnaires : leurs périmètres ; Admin : tous) : exercices de l'année (par date prévue) prévus, réalisés, annulés et en retard (date prévue passée, ni réalisé ni annulé), taux de réalisation ; services En service avec un RTO cible, avec la date de leur dernière Reprise réalisée ; périmètres, avec la date de leur dernière Crise réalisée. Export CSV | 🔜 | 3 |
| SCM-11 | **Rapport d'exercice**, imprimable : scénario, objectifs, participants, mesures par service et écarts (SCM-20), CI exercés et résultats, constats et suites, retour d'expérience. Le registre s'exporte en CSV ([SOC-19](../regles-metier.md#7-reporting)) | 🔜 | 3 |

### 5.2. Pilotage de la capacité de reconstruction

La capacité de reconstruction réunit ce que la cartographie prépare et ce que les exercices
éprouvent. Elle ne se résume pas en une note : chaque mesure garde son numérateur et son
dénominateur, pour qu'un auditeur sache ce qu'elle compte.

| ID | Règle | Statut | Lot |
|---|---|---|---|
| SCM-30 | **Vue d'ensemble** (gestionnaires : leurs périmètres ; Admin : tous, et par périmètre), calculée à la demande sur les services En service : cartographiés (au moins un CI) ; avec RTO et RPO cibles ; dont la durée estimée tient le RTO cible, ou dont l'estimation est incomplète ([CAR-18](../cartographie-et-resilience.md#33-reconstruction)) ; avec un RTO cible et exercés depuis 12 mois (SCM-21) ; dont le dernier RTO mesuré tient la cible (SCM-20). S'y ajoutent les composants critiques à fiche de reconstruction complète ([CAR-14, CAR-15](../cartographie-et-resilience.md#32-résilience)), les CI à test de restauration à jour (CAR-17), les périmètres exercés en crise depuis 12 mois, les constats sans suite et les suites en retard | 🔜 | 3 |
| SCM-31 | **Par service** : un tableau des services En service avec criticité, RTO cible, durée estimée, dernier RTO mesuré et sa date, dernière Reprise, CI à tester, écarts ; trié par criticité, puis par écart ; filtres par périmètre et par criticité ; export CSV | 🔜 | 3 |
| SCM-32 | **Évolution dans le temps** : chaque lundi, à 02:00 dans le fuseau de l'organisation ([ORG-12](../organisation.md)), une tâche périodique fige les mesures de SCM-30, par périmètre et pour l'ensemble (`ReconstructionCapacitySnapshots`). La vue montre leur évolution sur 12 mois, une courbe par mesure, et l'écart avec le relevé d'il y a trois mois. Le passé ne se reconstitue pas : l'évolution commence au premier relevé. Les relevés sont conservés et ne se modifient pas | 🔜 | 3 |
| SCM-33 | **Indicateurs** (reporting des gestionnaires, périmètres gérés) : taux de réalisation du programme de l'année ; part des services avec un RTO cible exercés depuis 12 mois ; RTO mesurés tenus ; délai entre réalisation et clôture ; constats soldés, par gravité et par suite ; et leur export | 🔜 | 3 |

## 6. Délais, calculs et alertes

| ID | Règle | Statut | Lot |
|---|---|---|---|
| SCM-20 | **Écarts mesurés**, signalés sans blocage sur l'exercice et sur la fiche du service (dernière Reprise) : un RTO mesuré au-delà du RTO cible du service ; un RPO constaté au-delà du RPO cible ; un RTO mesuré au-delà de la durée estimée ([CAR-18](../cartographie-et-resilience.md#33-reconstruction)), qui signale une **estimation à revoir** ; une estimation incomplète est dite telle, jamais comparée | 🔜 | 3 |
| SCM-21 | **Couverture à 12 mois**, relances sans blocage : un service En service avec un RTO cible, sans Reprise réalisée le visant depuis 12 mois, remonte à son responsable (Mon travail) et aux gestionnaires (Relances) ; un périmètre sans Crise réalisée depuis 12 mois remonte à ses gestionnaires (Relances). Un exercice Réalisé ou Clos compte, à sa date de réalisation | 🔜 | 3 |
| SCM-22 | **Échéances d'un exercice** ([console](../regles-metier.md#2-consoles-par-rôle)) : Planifié à 7 jours ou moins de sa date prévue → organisateur (Mon travail, « à préparer ») ; date prévue passée sans réalisation → **en retard**, organisateur (Mon travail) et gestionnaires du périmètre (Relances) ; Réalisé depuis 30 jours sans clôture → **retour d'expérience en retard**, mêmes destinataires | 🔜 | 3 |
| SCM-23 | Notifications ([SOC-21](../regles-metier.md#8-notifications)) : exercice Préparé → participants ; J-7 d'un exercice Préparé → participants et organisateur ; exercice Réalisé → participants ; en retard, retour d'expérience en retard (SCM-22) → organisateur ; service à exercer (SCM-21) → son responsable, une fois à l'échéance | 🔜 | 3 |
| SCM-24 | **Preuve NIS 2** : la preuve calculée de la résilience ([CAR-19](../cartographie-et-resilience.md#34-nis-2-et-pilotage)) s'enrichit de l'état des exercices, dans le périmètre de l'évaluation et figé à sa date : Reprises et Crises réalisées depuis 12 mois ; services avec un RTO cible exercés depuis 12 mois, et ceux dont le dernier RTO mesuré tient la cible ; périmètres exercés en crise ; constats ouverts et suites en retard. Mêmes thématiques que CAR-19, même route, pas de nouveau type de preuve | 🔜 | 3 |

## 7. Liens avec les autres pratiques

| Lien | Sens | Règle | Statut |
|---|---|---|---|
| Exercice → Service | Services éprouvés, RTO mesuré et RPO constaté, écarts sur la fiche du service | SCM-03, SCM-20 | 🔜 |
| Exercice → CI | CI exercés, tests de restauration enregistrés | SCM-06, [CAR-17](../cartographie-et-resilience.md#33-reconstruction) | 🔜 |
| Exercice → Amélioration | Constat suivi (source « Exercice », origine reliée) | SCM-07, [CSI-10](amelioration-continue.md#5-règles-de-gestion) | 🔜 |
| Exercice → Problème, Changement | Constat suivi | SCM-07 | 🔜 |
| Exercice → Article | Procédure de reconstruction suivie pendant l'exercice | Lien manuel | 🔜 |
| Exercice → Évaluation NIS 2 | État des exercices dans la preuve de la résilience | SCM-24, [CAR-19](../cartographie-et-resilience.md#34-nis-2-et-pilotage) | 🔜 |

## 8. Console et indicateurs

Menu : entrée **Continuité** de l'espace Pratiques, après les niveaux de service : registre des
exercices, programme, pilotage (gestionnaires)
([frontend § Navigation cible](../frontend.md#navigation-cible)). 🔜

Console : exercices à préparer, en retard, retour d'expérience attendu (Mon travail de
l'organisateur) ; services à exercer (Mon travail de leur responsable) ; services non exercés
depuis 12 mois, périmètres sans exercice de crise, exercices et retours d'expérience en retard
(Relances des gestionnaires). 🔜

| Indicateur | Calcul | Statut |
|---|---|---|
| Taux de réalisation du programme | Exercices réalisés / exercices prévus de l'année, hors annulés | 🔜 SCM-33 |
| Couverture des services | Services En service avec un RTO cible et une Reprise réalisée depuis 12 mois / services En service avec un RTO cible | 🔜 SCM-33 |
| RTO tenus | Services dont le dernier RTO mesuré tient la cible / services exercés depuis 12 mois | 🔜 SCM-33 |
| Délai du retour d'expérience | Clôture − réalisation, moyenne et maximum sur la période | 🔜 SCM-33 |
| Constats soldés | Constats avec une suite ou acceptés / constats, par gravité et par suite | 🔜 SCM-33 |

## 9. API

| Route | Policy | Rôle |
|---|---|---|
| `GET /api/continuity-exercises` (filtres `type`, `format`, `status`, `year`, `service`, `perimeter`), `GET /api/continuity-exercises/{id}` | User | Registre, fiche (SCM-01) ; `?format=csv` (SCM-11) 🔜 |
| `POST /api/continuity-exercises`, `PUT /api/continuity-exercises/{id}` | Manager (mesures et constats : participant) | Création, contenu, transitions (SCM-02 à SCM-09) 🔜 |
| `POST /api/continuity-exercises/{id}/findings/{findingId}/improvement` | Manager | Amélioration proposée depuis un constat (SCM-07) 🔜 |
| `DELETE /api/continuity-exercises/{id}` | Admin | Suppression 🔜 |
| `GET /api/continuity-exercises/programme?year=&perimeter=` | Manager | Programme annuel (SCM-10) ; `?format=csv` 🔜 |
| `GET /api/continuity/capacity?perimeter=` | Manager (Admin : tous) | Vue d'ensemble et par service (SCM-30, SCM-31) ; `?format=csv` 🔜 |
| `GET /api/continuity/capacity/history?perimeter=&months=12` | Manager (Admin : tous) | Relevés hebdomadaires (SCM-32) 🔜 |

Type de lien inter-processus : `exercise` (préfixe `EXE`). La preuve de la résilience garde sa
route (`POST /api/assessments/{id}/responses/{requirementId}/resilience-evidence`, CAR-19) et
porte l'état des exercices (SCM-24).

## 10. Scénarios d'acceptation

- **SCM-03** — *Étant donné* le service « Gestion des sinistres » dont la carte compte « Portail Sinistre » et sa VM, *quand* un Manager prépare une Reprise de ce service et y ajoute un CI d'un autre service, *alors* 400 ; une Crise sans service est acceptée.
- **SCM-05** — *Étant donné* une Reprise Préparée de « Gestion des sinistres », *quand* l'organisateur enregistre la réalisation sans le RTO mesuré du service, *alors* 400 ; avec une date de demain, 400.
- **SCM-06** — *Étant donné* une Reprise dont « Portail Sinistre » est exercé avec succès et sa VM en échec, *quand* la réalisation est enregistrée le 2027-03-10, *alors* « Portail Sinistre » a un test de restauration Réussi du 2027-03-10 qui cite l'exercice, sa relance à 12 mois disparaît, et la VM a un test Échoué de la même date.
- **SCM-08** — *Étant donné* un exercice Réalisé avec un constat Majeur accepté, *quand* on le clôt, *alors* 400 qui cite le constat ; relié à une amélioration, la clôture passe.
- **SCM-07** — *Étant donné* un constat « La procédure de restauration de la base n'est pas à jour », *quand* l'organisateur propose une amélioration, *alors* une amélioration Proposée, source « Exercice », porte l'exercice comme origine, et le constat la cite comme suite.
- **SCM-20** — *Étant donné* un service au RTO cible de 4 heures et à la durée estimée de 3 heures, *quand* une Reprise mesure 5 heures, *alors* l'exercice et la fiche du service signalent le dépassement du RTO cible et une estimation à revoir, sans rien bloquer.
- **SCM-21** — *Étant donné* un service En service au RTO cible de 8 heures, dont la dernière Reprise réalisée date de 13 mois, *quand* son responsable ouvre la console, *alors* le service figure dans Mon travail parmi les services à exercer ; un service sans RTO cible n'y figure pas.
- **SCM-22** — *Étant donné* un exercice Réalisé il y a 31 jours et non clos, *alors* il figure, retour d'expérience en retard, dans Mon travail de l'organisateur et dans Relances des gestionnaires du périmètre.
- **SCM-24** — *Étant donné* une évaluation En cours du périmètre Siège et l'exigence `15.1-EI/EE`, *quand* un User joint l'état de la résilience, *alors* la preuve donne aussi les Reprises et Crises réalisées depuis 12 mois et les services exercés du seul Siège ; sur l'exigence `14.1-EI/EE`, 400, comme aujourd'hui.
- **SCM-32** — *Étant donné* une organisation sur Europe/Paris, *quand* vient le lundi 02:00 à Paris, *alors* un relevé par périmètre et un pour l'ensemble sont figés ; la vue de l'évolution les montre, et rien ne se calcule pour les semaines d'avant le premier relevé.
