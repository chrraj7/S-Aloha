# 🔁 Habilitation des changements

> Pratique ITIL *Change enablement*. Code : `backend/Modules/ChangeEnablement`,
> `frontend/src/modules/change-enablement`. Préfixe des règles : **CHG**. Socle commun et
> conventions (✅ / 🔜, lots) : [règles métier](../regles-metier.md).

<sub>[← Règles métier](../regles-metier.md) · [Toutes les pratiques](readme.md)</sub>

## 1. Objectif et périmètre

*Objectif ITIL : maximiser le nombre de changements de services et de produits réussis,
en veillant à ce que les risques soient correctement évalués, en autorisant les changements
et en gérant le calendrier des changements.*

Un **changement** est l'ajout, la modification ou le retrait de tout élément susceptible
d'avoir un effet sur les services. ITIL distingue trois types : **standard** (faible
risque, pré-autorisé, suit un modèle), **normal** (évalué et autorisé au cas par cas),
**urgent** (à mettre en œuvre au plus vite, autorisation accélérée). Hors périmètre :
réaliser techniquement le changement (outils de déploiement).

## 2. Rôles et droits

| Rôle ITIL | Rôle applicatif | Responsabilités |
|---|---|---|
| Demandeur du changement | Tous | Décrit, évalue, planifie |
| Responsable du changement | User (responsable) | Prépare les plans, met en œuvre, renseigne le résultat |
| Autorité de changement | Manager | Autorise ou rejette ; selon le risque, seul ou en comité (CHG-20) |
| Comité consultatif (CAB) | 2 Managers distincts | Autorise les changements normaux à risque Élevé (CHG-20) |
| Administrateur | Admin | Droits du Manager, suppression |

| Action | User | Manager | Admin | Statut |
|---|---|---|---|---|
| Créer, évaluer, planifier | ✔ | ✔ | ✔ | ✅ |
| Mettre en œuvre, clore | Responsable | ✔ | ✔ | ✅ CHG-14 (§ 4) |
| Changer le responsable d'un changement Autorisé, Planifié ou Mis en œuvre | Responsable | ✔ | ✔ | ✅ CHG-07 |
| Autoriser / rejeter | ✘ | ✔ | ✔ | ✅ |
| Définir les périodes de gel | ✘ | ✔ | ✔ | ✅ CHG-25, PER-13 |
| Tenir les modèles de changement standard | ✘ | ✔ | ✔ | ✅ CHG-26, PER-13 |
| Supprimer | ✘ | ✘ | ✔ | ✅ |

## 3. Données

Champs communs (référence `CHG-AAAA-NNNN`, titre, description, statut, responsable AD,
créateur, dates) : [socle](../regles-metier.md#5-règles-communes-aux-processus).

| Champ | Type | Oblig. | Valeurs / règle | Statut |
|---|---|---|---|---|
| `ChangeType` | texte 10 | ✔ | Standard, Normal, Urgent | ✅ |
| `Risk` | texte 10 | ✔ | Faible, Moyen, Élevé | ✅ |
| `PlannedStart`, `PlannedEnd` | date UTC | à la planification | Fin ≥ début | ✅ |
| `ImplementationPlan` | texte | | Plan de mise en œuvre | ✅ (exigé ✅) |
| `BackoutPlan` | texte | | Plan de retour arrière | ✅ (exigé ✅) |
| `Outcome` | texte 10 | à la clôture | Réussi, Échoué | ✅ |
| `AuthorizedBy`, `AuthorizedAt` | texte, date | auto | Autorisation (SOC-08) | ✅ |
| `ClosedAt` | date UTC | auto | | ✅ |
| `ActualStart`, `ActualEnd` | date UTC | à la mise en œuvre | Dates réelles ; `overrun` (calculé) signale un dépassement de la fin planifiée | ✅ CHG-14 |
| `PirNotes` | texte | selon CHG-15 | Revue post-implémentation (sa date est celle de l'historique) | ✅ CHG-15 |
| `ConflictComment` | texte | selon CHG-22 | Commentaire de l'autorité qui autorise un changement en conflit de calendrier | ✅ CHG-22 |
| `ImplementedAt` | date UTC | auto | Entrée dans Mis en œuvre (relance CHG-31 ; à défaut, le début réel) | ✅ CHG-31 |
| `StandardModelId` | lien | si Standard | Modèle de changement standard, choisi à la création ; plans et risque en sont repris | ✅ CHG-26 |
| Modèle : `SuspendedAt`, `SuspendedByChange`, `ReviewedAt`, `ReviewedBy`, `ReviewNote` | date, référence, texte | auto | Suspension après un échec et sa revue | ✅ CHG-27 |
| Décisions du CAB (`ChangeApprovals`) | liste | si CAB | Approbateur, décision, date, commentaire ; une par gestionnaire ; effacées à une nouvelle évaluation, et quand le type, le risque, les plans ou le créneau d'un changement Évalué changent | ✅ CHG-20 |

## 4. Cycle de vie

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Demande : Normal, Urgent
    [*] --> Autorise : Standard (pré-autorisé)
    Demande --> Evalue
    Evalue --> Autorise : autorité de changement
    Evalue --> Rejete
    Autorise --> Planifie : créneau
    Autorise --> Evalue : modification
    Planifie --> Evalue : modification
    Planifie --> MisEnOeuvre
    MisEnOeuvre --> Clos : résultat (+ revue si requise)
    Demande : Demandé
    Evalue : Évalué
    Autorise : Autorisé
    Rejete : Rejeté
    Planifie : Planifié
    MisEnOeuvre : Mis en œuvre
```

**Transitions (✅ CHG-11)** : seules les transitions ci-dessous sont permises (SOC-05), avec
les conditions de statut.

| De → Vers | Qui | Conditions (400 sinon) | Effets | Statut |
|---|---|---|---|---|
| — → Demandé | Tous | Type Normal ou Urgent | | ✅ |
| — → Autorisé | Auto | Type Standard | `AuthorizedBy` = « Modèle standard (pré-autorisé) » | ✅ |
| Demandé → Évalué | Tous | Risque, plan de mise en œuvre, plan de retour arrière ; au moins un CI relié (Normal, Urgent) | | ✅ (CI : CHG-16) |
| Évalué → Autorisé | Manager (CAB si Normal à risque Élevé) ; pas le demandeur (CHG-21) | | `AuthorizedAt`, `AuthorizedBy` (« CAB : … ») | ✅ |
| Évalué → Rejeté | Manager | Motif | | ✅ |
| Autorisé → Planifié | Tous | Début et fin planifiés ; hors période de gel (sauf Urgent) | Inscrit au calendrier | ✅ |
| Autorisé, Planifié → Évalué | Auto | Modification d'un champ d'évaluation par un User, ou par un gestionnaire dans les cas de CHG-07 (demandeur, CAB, conflit) | Autorisation effacée | ✅ |
| Planifié → Mis en œuvre | Responsable, Manager | Début réel | `ActualStart` | ✅ CHG-14 (qui : responsable d'avant la modification, membre du groupe responsable ou gestionnaire, #259) |
| Mis en œuvre → Clos | Responsable, Manager | Résultat ; fin réelle ; revue si requise (CHG-15) | `ClosedAt` | ✅ (qui : comme la mise en œuvre, #259) |
| Rejeté, Clos → … | — | Statuts finaux | | ✅ CHG-11 |

## 5. Règles de gestion

| ID | Règle | Statut | Lot |
|---|---|---|---|
| CHG-01 | Types **Standard**, **Normal**, **Urgent** ; risque **Faible**, **Moyen**, **Élevé** | ✅ | |
| CHG-02 | Un changement **standard** (modèle déjà évalué) est créé directement **Autorisé**, autorisation « Modèle standard (pré-autorisé) » | ✅ | |
| CHG-03 | **Autorisé** et **Rejeté** : gestionnaire uniquement ; l'autorisation horodate `AuthorizedAt` / `AuthorizedBy` | ✅ | |
| CHG-04 | **Planifié**, **Mis en œuvre** et **Clos** exigent un changement autorisé ; **Planifié** exige un début planifié ; **Clos** exige le résultat (*Réussi* ou *Échoué*) | ✅ (le résultat ne se renseigne qu'à Mis en œuvre ou Clos, 400 avant : posé « Échoué » sur un changement standard encore Autorisé, il suspendait son modèle, CHG-27, #935) | |
| CHG-05 | Un changement **rejeté est terminé** : ni planifié, ni mis en œuvre, ni clos | ✅ | |
| CHG-06 | Revenir à Demandé ou Évalué **efface l'autorisation** ; la fin planifiée ne peut précéder le début | ✅ | |
| CHG-07 | **Modifier un changement autorisé** (Autorisé ou Planifié) — type, risque, plans ou créneau — le **ramène à Évalué** et efface l'autorisation. Exceptions : la modification par un gestionnaire vaut autorisation, à son nom (`AuthorizedBy`, `AuthorizedAt`), **sauf** s'il est le demandeur (CHG-21, hors Admin), si le changement relève du CAB après modification (Normal à risque Élevé, CHG-20) ou si le nouveau créneau crée un conflit sans nouveau commentaire de l'autorité (CHG-22) : retour à Évalué ; replanifier un changement **standard** ne retire pas son autorisation ; titre et description se modifient librement. Le **responsable** d'un changement Autorisé, Planifié ou Mis en œuvre n'est changé que par le responsable en place (ou un membre du groupe responsable) ou par un gestionnaire du périmètre (400 sinon) : un tiers ne se désigne pas pour mettre en œuvre à l'envoi suivant. Un changement autorisé **sans responsable** est confié par un gestionnaire (400 pour un User qui se désigne) ; avant l'autorisation, et à la création d'un changement standard, le responsable se désigne librement | ✅ | |
| CHG-08 | **Calendrier des changements** : changements non rejetés ayant un début planifié, sur cinq semaines depuis la semaine dernière, que l'on parcourt de cinq en cinq. Trois vues des mêmes changements : **calendrier**, chaque jour qu'un changement occupe ; **frise**, sa place dans la semaine ; **liste**, une fois, dans la semaine où il commence. Quatre tuiles comptent et filtrent : planifiés, en conflit de CI (CHG-09), dans un gel (CHG-25), de risque Élevé ou Urgents ; s'y ajoutent une recherche (référence, titre, responsable, CI reliés) et des filtres par type, risque et alerte. Le détail d'un changement donne son créneau, les gels qu'il traverse, ses conflits et ses CI reliés ; un CI d'un autre périmètre y figure sans être décrit ([PER-08](../perimetres.md)) | ✅ (vues, tuiles, filtres et détail : 2027-01-01) | |
| CHG-09 | **Conflit de calendrier** : deux changements non rejetés liés à un **même CI** (lien dans un sens ou dans l'autre) dont les créneaux **se chevauchent** (bout à bout : pas de chevauchement ; sans fin, un changement occupe une heure). Signalé sur le calendrier et la fiche, avec le changement et le CI en cause ; non bloquant | ✅ (un changement ou un CI d'un autre périmètre y est compté sans être décrit : « CI d'un autre périmètre », sans référence ni lien, [PER-08](../perimetres.md)) | |
| CHG-10 | Recherche (titre, référence) insensible à la casse ; le registre ne renvoie pas les plans (SOC-13) | ✅ (accents du titre ignorés aussi, par le filtre commun de [SOC-11](../regles-metier.md#5-règles-communes-aux-processus), #937) | |
| CHG-11 | **Transitions contraintes** selon le § 4 (SOC-05) ; Rejeté et Clos sont finaux | ✅ | 1 |
| CHG-12 | Passer à **Évalué** exige un plan de mise en œuvre et un plan de retour arrière renseignés (Normal et Urgent) | ✅ | 1 |
| CHG-13 | **Planifié** exige aussi une fin planifiée | ✅ | 1 |
| CHG-14 | **Dates réelles** : `ActualStart` exigé à Mis en œuvre, `ActualEnd` à Clos ; un dépassement de la fin planifiée est signalé | ✅ (vérifiés à l'entrée du statut ; dépassement affiché sur la fiche) | |
| CHG-15 | **Revue post-implémentation** exigée avant Clos pour tout changement **Urgent** ou de résultat **Échoué** (`PirNotes` : ce qui s'est passé, causes, enseignements), et la revue ne s'efface plus ensuite ; elle reste modifiable | ✅ (un changement Urgent ne quitte plus ce type une fois Mis en œuvre ou Clos, ni dans l'envoi qui le met en œuvre ou le clôt, 400 : le renvoyer Normal, en un envoi ou en deux, éviterait la revue, et le gel depuis Planifié ; un changement déjà clos dont le résultat passe « Échoué » exige aussi la revue, 400 sans elle, #935 ; clos, Urgent ou « Échoué », un envoi qui vide la revue est refusé, 400, et un changement clos sans revue avant la règle reste modifiable, #1019) | |
| CHG-16 | Un changement **Normal** ou **Urgent** doit être relié à au moins un **CI** avant d'être Évalué (analyse d'impact, CFG-20) | ✅ (à l'évaluation, Demandé → Évalué ; le retour automatique à Évalué d'un changement autorisé puis modifié n'est pas bloqué) | |
| CHG-17 | Un **rejet** exige un motif, communiqué au demandeur | ✅ | 1 |

### Autorité de changement

| ID | Règle | Statut | Lot |
|---|---|---|---|
| CHG-20 | **Autorité selon le risque** : Normal à risque Faible ou Moyen → un Manager ; Normal à risque **Élevé** → **CAB** : deux Managers distincts approuvent (`Approvals`), un seul rejet suffit à rejeter ; une décision porte sur le contenu que le gestionnaire a vu : modifier le type, le risque, les plans ou le créneau d'un changement Évalué **efface les décisions déjà données** (titre et description se modifient librement) ; un risque **Élevé** ne s'abaisse que dans un envoi qui ne change pas l'étape, et celui qui l'a abaissé n'autorise pas ensuite le changement : une autre personne s'en charge (décision du mainteneur du 2026-12-30, #947) ; Urgent → un Manager (autorisation accélérée), revue obligatoire (CHG-15) | ✅ (`POST /api/changes/{id}/approvals` ; deux gestionnaires distincts sont deux comptes, deux homonymes comptent pour deux ; deux décisions simultanées se suivent, la seconde lit la première, #934 ; autorisation directe refusée à risque Élevé ; Urgent : un Manager, revue CHG-15 ; encadré « CAB » de la fiche ; risque Élevé abaissé, 400 s'il l'est dans l'envoi qui autorise, et refus à qui l'a abaissé, lu au journal des changements de champ : `ChangeGovernanceTests.CHG_20_abaisser_un_risque_eleve_ne_contourne_pas_le_CAB`) | |
| CHG-21 | Le demandeur d'un changement ne peut pas l'autoriser lui-même (séparation des tâches), sauf Admin | ✅ (le demandeur est le créateur du changement) | |
| CHG-22 | **Conflit non résolu** : autoriser un changement en conflit de calendrier (CHG-09) exige un commentaire de l'autorité (`ConflictComment` ; au CAB, le commentaire de l'approbation) ; le refus cite les changements en conflit | ✅ (un changement ou un CI d'un autre périmètre y est compté sans être nommé, comme dans `/conflicts`, [PER-08](../perimetres.md)) | 2 |
| CHG-23 | Un changement peut être **créé depuis un problème ou une action corrective** (PRB-27) : titre, description et lien repris | ✅ (depuis une action ; depuis la fiche du problème, « Créer un changement » : dans le périmètre du problème) | 2 |
| CHG-24 | Notifications (SOC-21) : changement Évalué → autorité (ou CAB) ; autorisation ou rejet → demandeur et responsable ; J-1 de la mise en œuvre → responsable | ✅ | |

### Calendrier, gel et modèles

| ID | Règle | Statut | Lot |
|---|---|---|---|
| CHG-25 | **Périodes de gel** (début, fin, motif) définies par les gestionnaires : planifier un créneau qui les chevauche est refusé, sauf changement **Urgent** ; elles apparaissent sur le calendrier | ✅ (périodes communes à l'organisation ; vérifiées à la planification, à tout déplacement d'un changement planifié et quand un changement planifié quitte le type Urgent ; affichées sur le calendrier) | |
| CHG-26 | **Modèles de changement standard** (F4) : nom, plan de mise en œuvre et de retour arrière types, risque, CI concernés ; un changement Standard se crée depuis un modèle actif dont il reprend les plans | ✅ (modèle obligatoire pour un Standard — décision du 2026-10-16 ; page « Modèles standard » ; désactivé plutôt que supprimé) / 🔜 (CI concernés du modèle) | |
| CHG-27 | Un modèle standard dont un changement a échoué est **suspendu** jusqu'à revue par un Manager | ✅ (résultat Échoué d'un changement Standard : modèle suspendu, gestionnaires notifiés ; un nouveau changement Standard depuis ce modèle est refusé ; revue motivée par un gestionnaire — remise en service ou désactivation, conclusion gardée sur le modèle ; console « Décisions » ; badge « Suspendu » et bouton « Revoir » sur la page des modèles) | 3 |

## 6. Délais, calculs et alertes

| ID | Règle | Statut | Lot |
|---|---|---|---|
| CHG-30 | Un changement **Planifié** dont la fin planifiée est passée sans être Mis en œuvre est signalé en relance au responsable | ✅ | 2 |
| CHG-31 | Un changement **Mis en œuvre** depuis plus de 2 jours ouvrés sans être Clos (résultat non renseigné) remonte en relance | ✅ | 2 |

## 7. Liens avec les autres pratiques

| Lien | Sens | Règle | Statut |
|---|---|---|---|
| Changement → CI | CI modifiés | CHG-09, CHG-16 ; onglet « Impact » de la fiche : CI reliés, CI touchés en aval, services touchés (CFG-20) | ✅ |
| Problème → Changement | Correctif | CHG-23 | ✅ (lien manuel, ou créé depuis le problème ou son action) |
| Demande → Changement | Besoin non standard | REQ-12 | ✅ (requalification de la demande : changement créé et relié, ou lien manuel) |
| Changement → Incident | Incident causé par le changement | CHG-33 | ✅ (lien, indicateur) |
| Changement → Article | Procédure | Lien manuel | ✅ |
| Changement → Service | Un changement Normal ou Urgent mis en œuvre sur un CI de la carte d'un service éprouvé : preuve à confirmer | [SCM-37](gestion-de-la-continuite-des-services.md#53-pilotage-de-la-capacité-de-reconstruction) | ✅ (2026-12-21) |

## 8. Console et indicateurs

Console ✅ : changements Demandé et Évalué, modèles standard suspendus à revoir (CHG-27) dans
« Décisions » (gestionnaires) ; mes
changements ouverts (Mon travail) ; relances CHG-30 et CHG-31 du responsable (Mon travail),
et de l'équipe (Relances, gestionnaires), avec une notification au responsable par motif.
À venir : mises en œuvre du jour (Mon travail), changements Urgent sans revue (Relances).

| Indicateur | Calcul | Statut |
|---|---|---|
| Taux de changements réussis | Réussi / résultats renseignés | ✅ |
| Volumétrie par statut | | ✅ |
| Part des changements urgents | Urgent / changements créés, sur la période et par mois (reporting, onglet Changements & projets) | ✅ CHG-32 (lot 2) |
| Changements ayant causé un incident | Changements reliés à un incident créé dans les 7 jours suivant leur mise en œuvre | ✅ CHG-33 ([REP-35](../reporting.md#6-changements-et-projets)) |
| Délai moyen d'autorisation | `AuthorizedAt − CreatedAt`, Normal et Urgent | ✅ CHG-34 (REP-35) |
| Respect des créneaux | Changements mis en œuvre dans leur créneau planifié | ✅ CHG-35 (REP-35) |

## 9. API

| Route | Policy | Rôle |
|---|---|---|
| `GET /api/changes` (filtres `status`, `q`, `owner`), `GET /api/changes/{id}` | User | Registre, fiche (avec conflits) |
| `GET /api/changes/schedule` | User | Calendrier (avec conflits et CI reliés) |
| `POST /api/changes`, `PUT /api/changes/{id}` | User (Autorisé/Rejeté : Manager) | Création, modification, transitions |
| `DELETE /api/changes/{id}` | Admin | Suppression |
| `GET /api/changes/{id}/approvals`, `POST /api/changes/{id}/approvals` (`{ approve, comment }`) | User ; décision : Manager du périmètre, pas le demandeur | Décisions du CAB (CHG-20) |
| `GET /api/change-freezes`, `POST`, `DELETE /api/change-freezes/{id}` | User (lecture), gestionnaire d'un périmètre ([PER-13](../perimetres.md)) (écriture) | Périodes de gel (CHG-25), communes à l'organisation |
| `GET /api/standard-changes` (`?all=true`), `POST/PUT /api/standard-changes[/{id}]`, `DELETE` | User (lecture), gestionnaire d'un périmètre ([PER-13](../perimetres.md)) (écriture), Admin (suppression d'un modèle inutilisé) | Modèles de changement standard (CHG-26) |
| `POST /api/standard-changes/{id}/review` (`note`, `keep`) | gestionnaire d'un périmètre ([PER-13](../perimetres.md)) | Revue d'un modèle suspendu : remise en service ou désactivation (CHG-27) |

## 10. Scénarios d'acceptation

- **CHG-02** — *Quand* on crée un changement Standard, *alors* il est Autorisé, `AuthorizedBy` = « Modèle standard (pré-autorisé) ».
- **CHG-05** — *Étant donné* un changement Rejeté, *quand* on le passe Planifié, *alors* 400.
- **CHG-07** — *Étant donné* un changement Normal Planifié, *quand* un User change son risque, *alors* il revient à Évalué et `AuthorizedAt` est vide ; si c'est un Manager autre que le demandeur, il reste Planifié, autorisé à son nom. *Quand* ce Manager passe le risque à Élevé, ou *quand* le demandeur, même Manager, réécrit ses plans, *alors* il revient à Évalué (CHG-20, CHG-21).
- **CHG-09** — *Étant donné* deux changements liés au CI `VPN-GW-01`, de 10 h à 12 h et de 11 h à 13 h le même jour, *alors* chacun signale un conflit avec l'autre ; de 10 h à 11 h et de 11 h à 12 h, aucun.
- **CHG-15** — *Étant donné* un changement Urgent Mis en œuvre avec résultat Réussi et sans revue, *quand* on le clôt, *alors* 400 « revue post-implémentation requise ». *Quand* on le renvoie Normal, avec ou sans la clôture dans le même envoi, *alors* 400 et il reste Urgent.
- **CHG-20** — *Étant donné* un changement Normal à risque Élevé, *quand* un premier Manager l'approuve, *alors* il reste Évalué (1 approbation sur 2) ; au second Manager distinct, il passe Autorisé. *Quand* le demandeur réécrit les plans entre les deux approbations, *alors* la première est effacée et il faut de nouveau deux approbations. *Étant donné* un changement Normal à risque Élevé, Évalué, *quand* un gestionnaire envoie `risk: "Moyen"` et `status: "Autorisé"`, *alors* 400 ; *quand* il n'envoie que le risque revu, *alors* le changement reste Évalué, à risque Moyen, et c'est un autre gestionnaire qui l'autorise.
- **CHG-25** — *Étant donné* une période de gel du 20 au 31 décembre, *quand* on planifie un changement Normal le 22, *alors* 400 ; Urgent, accepté ; ce changement Urgent planifié le 22, renvoyé Normal par un gestionnaire sans toucher au créneau, *alors* 400 et il reste Urgent.
