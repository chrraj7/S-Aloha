# 🚨 Gestion des incidents

> Pratique ITIL *Incident management*. Code : `backend/Modules/IncidentManagement`,
> `frontend/src/modules/incident-management`. Préfixe des règles : **INC**. Socle commun et
> conventions (✅ / 🔜, lots) : [règles métier](../regles-metier.md).
> Fonctionnalité optionnelle qui s'y greffe : [tri assisté des tickets](../tri-assiste-des-tickets.md)
> (suggestions de catégorie, service, groupe et impact, panne probable ; règles TRI).

<sub>[← Règles métier](../regles-metier.md) · [Toutes les pratiques](readme.md)</sub>

## 1. Objectif et périmètre

*Objectif ITIL : minimiser l'impact négatif des incidents en rétablissant le
fonctionnement normal du service le plus rapidement possible.*

Un **incident** est une interruption non planifiée d'un service, ou une baisse de sa
qualité. La pratique couvre l'enregistrement, la priorisation, la prise en charge,
l'escalade, la résolution et la clôture, ainsi que le traitement particulier de
l'**incident majeur**. Hors périmètre : chercher la cause (→ [problèmes](gestion-des-problemes.md)),
traiter une demande prédéfinie (→ [demandes](gestion-des-demandes.md)).

## 2. Rôles et droits

| Rôle ITIL | Rôle applicatif | Responsabilités |
|---|---|---|
| Gestionnaire des incidents | Manager | Supervise la file, déclare et pilote l'incident majeur, clôt |
| Agent de support (niveaux 1 à 3) | User | Enregistre, prend en charge, diagnostique, résout |
| Groupe de support | Groupe AD | Responsable d'un incident en attente d'un agent |
| Administrateur | Admin | Droits du Manager, suppression |

| Action | User | Manager | Admin | Statut |
|---|---|---|---|---|
| Créer, modifier, prendre en charge, résoudre | ✔ | ✔ | ✔ | ✅ |
| Déclarer / retirer le caractère **majeur** | ✘ | ✔ | ✔ | ✅ INC-13 |
| Clore | ✘ | ✔ | ✔ | ✅ INC-10 (manuelle ; automatique au terme de la fenêtre de réouverture) |
| Rouvrir un incident résolu | ✔ | ✔ | ✔ | ✅ (motif et délais INC-11) |
| Supprimer | ✘ | ✘ | ✔ | ✅ |

## 3. Données

Champs communs (référence `INC-AAAA-NNNN`, titre, description, statut, responsable AD,
créateur, dates) : [socle](../regles-metier.md#5-règles-communes-aux-processus).

| Champ | Type | Oblig. | Valeurs / règle | Statut |
|---|---|---|---|---|
| `Impact` / `Urgency` | texte 10 | ✔ | Faible, Moyen, Élevé / Faible, Moyenne, Élevée | ✅ |
| `Priority` | texte 10 | calculé | P1–P4 ([matrice](../regles-metier.md#6-priorité)) | ✅ |
| `Category` | texte 100 | | Catégorie active de la pratique, tirée du référentiel ([SOC-27](../regles-metier.md), [ADM-50 à ADM-52](../administration.md)) ; saisie libre tant que la pratique n'a aucune catégorie active | ✅ |
| `AffectedService` | texte 150 | | Nom du service, recopié du catalogue ; un libellé inconnu du catalogue reste un simple texte, sans SLA | ✅ |
| `IsMajor` | booléen | | Incident majeur | ✅ |
| `Resolution` | texte | à la résolution | Description de la résolution | ✅ |
| `ResolvedAt`, `ClosedAt` | date UTC | auto | SOC-08 | ✅ |
| `ServiceId` | lien | | Service du catalogue ([SLM-10](gestion-des-niveaux-de-service.md)) ; un service retiré ne se choisit plus (SLM-15) | ✅ INC-20 |
| `Channel` | texte 20 | | Portail, Téléphone, Courriel, Supervision, Sur place | ✅ INC-04 |
| `CallerId`, `CallerDisplayName` | AD | | Utilisateur affecté (déclarant métier), notifié comme le déclarant | ✅ INC-05 |
| `EscalationReason` | texte | à l'escalade | Motif de la dernière escalade vers un autre groupe ; l'historique garde chacun | ✅ INC-17 |
| `OnHoldReason` | texte 30 | si En attente | Attente utilisateur, Attente fournisseur, Attente changement ; effacé à la sortie de l'attente | ✅ INC-07 |
| `OnHoldSince`, `HeldMinutes` | date UTC, entier | auto | Début de l'attente en cours ; attente cumulée en minutes de service (INC-22) | ✅ |
| `ResolutionCode` | texte 30 | à la résolution | Correctif appliqué, Contournement, Résolu sans action, Non reproductible, Doublon | ✅ |
| `FirstResponseAt` | date UTC | auto | Première prise en charge (passage à En cours) | ✅ |
| `ResolutionDueAt` | date UTC | calculé | Échéance de résolution tirée du SLA (§ 6) | ✅ INC-21 (partiel) |
| `ResponseDueAt` | date UTC | calculé | Échéance de prise en charge (SLM-13) | ✅ INC-21 (partiel, comme `ResolutionDueAt`) |
| `OccurredAt` | date UTC | | Début constaté de l'interruption, jamais postérieur à la déclaration (MTTD) ; saisi par l'API, pas encore dans le formulaire, qui le renvoie tel quel à l'enregistrement de la fiche | ✅ INC-27 |
| `FirstContactResolution` | booléen | auto | Résolu au premier contact ; vide tant que non résolu | ✅ INC-23 |
| `OwnerChanged` | booléen | auto | Le responsable a changé depuis la création (INC-23) | ✅ |
| `ReopenCount` | entier | auto | Nombre de réouvertures | ✅ INC-11 |
| `ReopenReason` | texte | à la réouverture | Motif de la dernière réouverture ; effacé à la résolution suivante (l'historique le garde) | ✅ INC-11 |
| `ParentId` | lien | | Incident parent (même panne), un seul niveau, même périmètre ; supprimer le parent détache ses enfants | ✅ INC-16 |
| `IsSecurity` | booléen | | Incident de nature sécurité (cyber) ; ne se retire plus après qualification | ✅ INC-40 |
| `Nis2Important`, `PersonalDataBreach` | booléen + motif (`Nis2Reason`, `PersonalDataBreachReason`) | si cyber | Qualification réglementaire, avec `QualifiedAt`, `QualifiedBy` | ✅ INC-41 |

## 4. Cycle de vie

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Nouveau
    Nouveau --> EnCours : prise en charge
    Nouveau --> Resolu : résolution immédiate
    EnCours --> EnAttente : motif
    EnAttente --> EnCours : reprise
    EnCours --> Resolu : résolution + code
    Resolu --> EnCours : réouverture
    Resolu --> Clos : gestionnaire ou 10 jours ouvrés
    EnCours : En cours
    EnAttente : En attente
    Resolu : Résolu
```

Seules les transitions ci-dessous sont permises (✅ INC-09, SOC-05) ; Résolu et Clos exigent
une résolution.

| De → Vers | Qui | Conditions (400 sinon) | Effets | Statut |
|---|---|---|---|---|
| — → Nouveau | Tous | Titre, impact, urgence | Référence, priorité | ✅ |
| Nouveau → En cours | Tous | Responsable renseigné (utilisateur ou groupe) ; incident majeur : un gestionnaire pour responsable (INC-13) | `FirstResponseAt` | ✅ |
| Nouveau → Résolu | Tous | Résolution et code ; incident majeur : un gestionnaire pour responsable (INC-13) | `ResolvedAt` ; résolu au premier contact (INC-23) | ✅ INC-23 |
| En cours → En attente | Tous | `OnHoldReason` | Horloge SLA suspendue (INC-22) ; ni risque ni dépassement relevés pendant l'attente | ✅ INC-07 |
| En attente → En cours | Tous | | `OnHoldReason` effacé, horloge reprise : l'attente, en heures de service, prolonge les échéances | ✅ INC-07, INC-22 |
| En cours → Résolu | Tous | Résolution et `ResolutionCode` | `ResolvedAt` | ✅ |
| Résolu → En cours | Tous | Motif ; dans les 10 jours ouvrés suivant la résolution | `ResolvedAt` effacé, `ReopenCount` + 1 | ✅ INC-11 |
| Résolu → Clos | Manager, ou automatique après 10 jours ouvrés | | `ClosedAt` | ✅ INC-10 (Manager du périmètre ; automatique) |
| Clos → … | — | Aucune : un nouvel incident est créé et relié | | ✅ INC-11 |

## 5. Règles de gestion

| ID | Règle | Statut | Lot |
|---|---|---|---|
| INC-01 | Incident créé au statut **Nouveau**, référence `INC-AAAA-NNNN` | ✅ | |
| INC-02 | Priorité **P1–P4** calculée par la matrice impact × urgence ([socle § 6](../regles-metier.md#6-priorité)) | ✅ | |
| INC-03 | **Résolu** ou **Clos** exige une résolution décrite, y compris aux modifications ultérieures (SOC-06) | ✅ | |
| INC-04 | **Canal** de signalement enregistré (Portail, Téléphone, Courriel, Supervision, Sur place) | ✅ | 2 |
| INC-05 | **Utilisateur affecté** (AD) distinct du créateur : un agent enregistre pour un utilisateur ; l'utilisateur affecté reçoit les notifications publiques (résolution) | ✅ | 2 |
| INC-06 | **Prise en charge** : passer à En cours exige un responsable ; horodate `FirstResponseAt` (délai de prise en charge, INC-21) | ✅ | 1 |
| INC-07 | **En attente** exige un motif fermé ; le temps passé En attente ne compte pas dans les délais SLA | ✅ (motif vérifié à l'entrée En attente : un incident déjà en attente avant la règle reste modifiable) | |
| INC-08 | La résolution exige un **code de résolution** fermé ; *Doublon* exige un lien vers l'incident conservé | ✅ | 1 |
| INC-09 | **Transitions contraintes** selon le § 4 (SOC-05) | ✅ | 1 |
| INC-10 | **Clôture** par un Manager, ou **automatique** 10 jours ouvrés après la résolution sans réouverture, au terme de la fenêtre de réouverture d'INC-11 (décision du 2026-11-24, #335) ; la clôture automatique suit les conditions de la clôture manuelle (résolution décrite et codée, INC-08 ; déclarations réglementaires closes ou non requises, INC-43) et prévient le déclarant et l'utilisateur affecté (« Incident clos automatiquement ») | ✅ (manuelle : Manager du périmètre, un User est refusé en 403 ; automatique : relevé des événements datés, `IncidentAutoClose`) | 3 (auto) |
| INC-11 | **Réouverture** d'un incident Résolu dans les 10 jours ouvrés, avec motif, `ReopenCount` + 1 ; au-delà, ou une fois Clos, un **nouvel** incident est créé et relié | ✅ | 1 |
| INC-12 | **Incident majeur** : remonte dans la console des gestionnaires tant qu'il n'est ni Résolu ni Clos | ✅ | |
| INC-13 | Seul un **Manager** déclare ou retire le caractère majeur ; un incident majeur a toujours priorité P1 ; il peut être déclaré sans responsable, mais ne sort de « Nouveau » qu'avec un Manager pour responsable | ✅ (sortie de « Nouveau » sans responsable : 400, et la résolution d'un parent le laisse ouvert, listé dans `unresolvedChildren` (INC-16) ; la console des gestionnaires le signale « Responsable à désigner » ; responsable nominatif, désigné par un Manager ; il est gestionnaire du périmètre de l'incident — rôle par périmètre, PER-03, lu dans l'annuaire — vérifié quand il est désigné ou que l'incident devient majeur ; annuaire injoignable : désignation acceptée et tracée au journal de l'API) | 1 |
| INC-14 | **Ouvrir un problème lié** depuis l'incident : crée le problème avec les mêmes titre, description, impact, urgence, catégorie et service, dans le périmètre de l'incident (PER-04), puis relie les deux | ✅ | |
| INC-15 | Un incident **majeur** ne passe à Résolu que relié à un **problème** (existant ou créé, INC-14) : la revue de l'incident majeur s'y conduit | ✅ | 2 |
| INC-16 | **Incidents enfants** : un incident peut être rattaché à un incident parent (même panne) ; résoudre le parent résout ses enfants avec la même résolution, sauf un enfant **majeur sans problème relié** (INC-15, sans exception) ou **majeur Nouveau sans responsable** (INC-13), qui reste ouvert ; un parent résolu en **Doublon** laisse tous ses enfants ouverts (un doublon est relié à l'incident conservé, INC-08) : la réponse de la résolution liste les enfants laissés ouverts et la raison (`unresolvedChildren`) ; un majeur peut être rattaché comme enfant | ✅ (rattachement par la référence du parent, par tout rôle qui voit l'incident ; un seul niveau : le parent n'a pas de parent, l'enfant n'a pas d'enfants ; même périmètre ; ni soi-même ni un parent résolu ou clos, 400 : la cascade ne joue qu'à la résolution du parent, un enfant rattaché après elle ne serait jamais résolu par lui (décision du mainteneur du 2026-12-31, #940) ; figé une fois l'incident résolu. Un enfant rattaché ne change pas de périmètre, ni un parent qui a des enfants **ouverts** rattachés (PER-07) : détacher d'abord (400 sinon) ; un enfant résolu ou clos, qui ne se détache plus, **suit le parent déplacé** dans le même enregistrement, avec ses déclarations et ses notifications, et son historique le montre (décision du 2026-11-10) ; un enfant terminé d'un troisième périmètre (lien hérité) retient encore le parent (400, décision du 2026-11-18). À la résolution du parent, ses enfants ouverts du même périmètre que lui (un lien hérité entre deux périmètres, d'avant cette règle, est gardé mais l'enfant ne suit pas), hors majeurs sans problème relié ou Nouveau sans responsable, et sauf si le parent est résolu en *Doublon*, passent Résolu avec sa résolution et son code, leur attente prend fin ; déclarant et utilisateur affecté notifiés ; encadré « Même panne » sur la fiche ; le rattachement et le détachement sont tracés dans l'historique de l'enfant, champ « incident parent », références de l'ancien et du nouveau parent, [SOC-20](../regles-metier.md), #539) | 3 |
| INC-17 | **Escalade fonctionnelle** : changer le responsable vers un autre groupe est tracé (SOC-20) avec un motif (`EscalationReason`, nouveau à chaque escalade) | ✅ | 2 |
| INC-18 | **Escalade hiérarchique** : un P1, ou un incident dont l'échéance de résolution est dépassée, notifie les gestionnaires (SOC-21) | ✅ (notification des gestionnaires, relevé périodique) | |
| INC-19 | **Suggestion de connaissance** : l'onglet Informations de la fiche présente les « **Cas similaires** » (articles publiés, problèmes établis, incidents résolus) par la recherche hybride ([RAG-06](../recherche.md)) ; relier en un clic l'élément retenu à l'incident : [RAG-09](../recherche.md) | ✅ (relier : ✅ RAG-09) ; brouillon d'article à la demande, sur un incident résolu sans article : ✅ [RED-01, RED-02](../redaction-assistee.md) (F17, fonctionnalité optionnelle) | 2 |

### Incidents de sécurité (cyber) et déclarations réglementaires

Un incident de nature cyber peut imposer des déclarations à délais légaux (NIS 2 :
alerte précoce sous 24 h ; RGPD : notification sous 72 h) :
[déclarations réglementaires](declarations-reglementaires.md).

| ID | Règle | Statut | Lot |
|---|---|---|---|
| INC-40 | **Nature sécurité (cyber)** : un incident est marqué « sécurité » (`IsSecurity`) à la création ou en cours de traitement, par tout rôle ; la fiche l'affiche en tête | ✅ ; la marque ne se retire plus d'un incident qualifié, ni tant qu'une de ses déclarations, même créée à la main, n'est ni Close ni Non requise (400, avec les références en cause ; #924) | 2 |
| INC-41 | **Qualification réglementaire** : un incident cyber est qualifié par un Manager du périmètre de l'incident (PER-06) — *incident important* au sens NIS 2 (oui / non, motif) et *violation de données personnelles* (oui / non, motif). Tant qu'il ne l'est pas, il figure dans le bloc « Urgent » des gestionnaires ; la qualification est attendue dans les 24 h suivant la prise de connaissance | ✅ | 2 |
| INC-42 | **Déclarations associées** : la qualification crée, pour chaque régime retenu (NIS 2 si *important*, RGPD si *violation de données*), une **déclaration réglementaire** reliée à l'incident, au statut À déclarer ; une qualification « non » sur les deux régimes est tracée et ne crée rien | ✅ (requalifié « non », un régime déjà déclaré garde sa déclaration : À déclarer et sans envoi, elle est proposée « Non requise », `proposeNotRequired` et mention de la fiche, sans être passée d'office, DRG-04, #932) | 2 |
| INC-43 | Un incident cyber ne passe pas à **Clos** tant qu'une de ses déclarations n'est ni Close ni Non requise (400, avec les références en cause) | ✅ | 2 |
| INC-44 | Un incident cyber qualifié *important* au sens NIS 2 est proposé comme **incident majeur** (INC-13 : décision d'un Manager) | ✅ | 2 |

## 6. Délais, calculs et alertes

Les cibles viennent du **SLA en vigueur** du service affecté
([niveaux de service](gestion-des-niveaux-de-service.md)) : délais de prise en charge et de
résolution par priorité, mesurés en échéances et en état SLA (INC-21, INC-22, INC-24).

| ID | Règle | Statut | Lot |
|---|---|---|---|
| INC-20 | Le service affecté est choisi dans le **catalogue** (`ServiceId`) ; l'ancien texte libre est repris à la migration | ✅ (liste du catalogue dans le formulaire ; un nom donné par l'API est retrouvé dans le catalogue, casse ignorée ; migration `ServiceCatalogLinks` : les noms connus rattachent l'incident au service) | |
| INC-21 | **Échéances** calculées à la création et au changement de priorité : `ResolutionDueAt` = création + délai de résolution de la priorité (SLA du service) ; `ResponseDueAt` = création + délai de prise en charge (SLM-13). Sans SLA : pas d'échéance | ✅ (SLA En vigueur du service du catalogue, INC-20 ; recalculées quand la priorité ou le service change et à la sortie d'une attente, reprises au démarrage de l'API ; `ResponseDueAt` si le SLA a des délais de prise en charge) | |
| INC-22 | Les délais se comptent en **heures de service** du service (SLM-14) et excluent le temps En attente | ✅ (échéance = création + délai + attente cumulée, comptés dans le calendrier du service ; 24 h/24 sans calendrier ; un enfant En attente résolu par son parent, INC-16, voit son attente comptée et ses échéances prolongées comme à une reprise ; un incident En attente n'est compté ni « hors SLA » au pilotage, REP-01, ni manqué au mois mesuré, SLM-20, #927) | |
| INC-23 | **Résolu au premier contact** : résolu sans passer par En cours, sans changement de responsable ni réouverture ; fixé à la première résolution, une réouverture le met à faux | ✅ | |
| INC-24 | **SLA en risque** : moins de 25 % du délai de résolution restant ⇒ bloc « Urgent » de la console du responsable et des gestionnaires ; **SLA dépassé** ⇒ marqué sur la fiche et le registre | ✅ (état SLA calculé `slaState` : Dans le SLA, SLA en risque, SLA dépassé, SLA suspendu En attente, SLA respecté ou non une fois résolu, Sans SLA ; badge sur la fiche et colonne du registre ; console : Urgent du responsable et des gestionnaires) | |
| INC-25 | Notifications (SOC-21) : affectation → responsable (ou membres du groupe) ; résolution → utilisateur affecté ; incident majeur déclaré → tous les gestionnaires ; SLA en risque → responsable | ✅ | |
| INC-26 | Un incident **En attente** depuis plus de 5 jours ouvrés remonte en relance au responsable | ✅ (calcul `holdFollowUp` : console du responsable, Mon travail, et des gestionnaires, Relances ; notification au responsable, une fois par attente, par le relevé périodique) | 3 |
| INC-27 | **Début constaté** (`OccurredAt`), facultatif, jamais postérieur à la déclaration (5 minutes de tolérance, 400 sinon) ; le MTTD en découle ([REP-11](../reporting.md)) | ✅ | |

## 7. Liens avec les autres pratiques

| Lien | Sens | Règle | Statut |
|---|---|---|---|
| Incident → Problème | Cause à rechercher | INC-14, INC-15 | ✅ |
| Incident → CI | CI affecté | Lien manuel ; CI Retiré refusé (CFG-14) | ✅ |
| Incident → Service / SLA | Service affecté, cibles | INC-20, INC-21 | ✅ |
| Incident → Article | Solution utilisée, cas similaires | INC-19, RAG-06, RAG-09 | ✅ (suggestion, lien en un clic) |
| Incident → Changement | Changement à l'origine de l'incident | Lien manuel ; indicateur CHG-33 | ✅ |
| Incident → Déclaration réglementaire | Incident cyber à déclarer (NIS 2, RGPD) | INC-40 à INC-44, [DRG-01](declarations-reglementaires.md) | ✅ |
| Incident majeur → [Activation réelle](gestion-de-la-continuite-des-services.md) | Reconstruction conduite en direct et mesurée, ouverte depuis la fiche de l'incident et reliée à lui | [SCM-16](gestion-de-la-continuite-des-services.md#52-conduite-en-direct) | ✅ (2026-12-21) |

## 8. Console et indicateurs

Console ✅ : incidents majeurs en cours (Urgent, gestionnaires ; « Responsable à désigner »
tant qu'aucun responsable n'est désigné, INC-13) ; SLA en risque ou dépassé
(Urgent : les miens, et ceux des périmètres gérés, INC-24) ; mes incidents ouverts (Mon
travail) ; En attente depuis plus de 5 jours ouvrés (Mon travail du responsable, Relances des
gestionnaires, INC-26). À venir : incidents non pris en charge depuis plus d'une heure
(Décisions, gestionnaires, lot 2).

| Indicateur | Calcul | Statut |
|---|---|---|
| MTTR incidents | Moyenne en heures (`ResolvedAt − CreatedAt`), incidents résolus ou clos | ✅ |
| Incidents majeurs ouverts | Majeurs ni Résolu ni Clos | ✅ |
| Volumétrie par statut | | ✅ |
| Respect du SLA | Part des incidents résolus avant `ResolutionDueAt`, par service et priorité | ✅ global et par service ([REP-02, REP-41](../reporting.md)) / 🔜 INC-30 (par priorité) |
| MTTD | `CreatedAt − OccurredAt` (INC-27) | ✅ [REP-11](../reporting.md) |
| Délai moyen de prise en charge | `FirstResponseAt − CreatedAt` | ✅ INC-31 ([REP-16](../reporting.md#4-incidents)) |
| Résolution au premier contact | Part INC-23 | ✅ [REP-12](../reporting.md) |
| Taux de réouverture | Incidents avec `ReopenCount` > 0 / résolus | ✅ INC-33 (REP-16) |
| Stock par ancienneté | Incidents ouverts par tranche d'âge (< 1 j, 1–3 j, 3–7 j, > 7 j) et priorité | ✅ trois tranches (< 24 h, 1 à 7 j, > 7 j, [REP-13](../reporting.md)) / 🔜 INC-34 (tranches cibles, priorité) |

## 9. API

| Route | Policy | Rôle |
|---|---|---|
| `GET /api/incidents` (filtres `status`, `q`, `owner`), `GET /api/incidents/{id}` | User | Registre, fiche |
| `POST /api/incidents`, `PUT /api/incidents/{id}` | User | Création, modification, transitions ; la résolution d'un parent renvoie `unresolvedChildren: [{ reference, reason }]` quand des enfants restent ouverts (INC-16) |
| `DELETE /api/incidents/{id}` | Admin | Suppression (liens et déclarations réglementaires compris) |
| `GET /api/incidents/{id}/family`, `PUT /api/incidents/{id}/parent` (`parentReference`, vide : détaché) | User | Parent et enfants d'un incident, rattachement (INC-16) |
| `POST /api/incidents/{id}/qualification` (`nis2Important`, `nis2Reason`, `personalDataBreach`, `personalDataBreachReason`, `awareAt`) | Manager | Qualification réglementaire d'un incident cyber : crée les déclarations des régimes retenus, propose l'incident majeur (INC-41, INC-42, INC-44) et, sur une requalification, « Non requise » pour les déclarations À déclarer sans envoi d'un régime qui n'est plus retenu (`proposeNotRequired`, #932) |
| `GET/POST /api/links`, `DELETE /api/links/{id}` | User | Liens (problème, CI, article…) |

## 10. Scénarios d'acceptation

- **INC-03** — *Étant donné* un incident En cours sans résolution, *quand* on le passe à Résolu, *alors* 400 « Décrire la résolution… ».
- **INC-06** — *Étant donné* un incident Nouveau sans responsable, *quand* on le passe à En cours, *alors* 400 ; avec un responsable, `FirstResponseAt` est posé.
- **INC-07** — *Étant donné* un incident En cours, *quand* on le passe En attente sans motif, *alors* 400.
- **INC-10** — *Étant donné* un incident résolu depuis plus de 10 jours ouvrés, *quand* le relevé des événements datés passe, *alors* il est Clos et l'utilisateur affecté est prévenu ; résolu depuis 8 jours, il reste Résolu ; un incident cyber avec une déclaration en cours reste Résolu.
- **INC-11** — *Étant donné* un incident Clos, *quand* on le passe à En cours, *alors* 400 « créer un nouvel incident » ; Résolu depuis 2 jours, la réouverture passe et `ReopenCount` vaut 1.
- **INC-13** — *Étant donné* un User, *quand* il coche « incident majeur », *alors* 403. *Étant donné* un incident majeur Nouveau sans responsable, *quand* on le passe à En cours ou Résolu, *alors* 400, et la console des gestionnaires l'affiche « Responsable à désigner » ; avec un gestionnaire pour responsable, la prise en charge passe.
- **INC-15** — *Étant donné* un incident majeur sans problème relié, *quand* on le passe à Résolu, *alors* 400 qui demande de relier ou d'ouvrir un problème.
- **INC-16** — *Étant donné* un parent avec trois enfants ouverts, dont un majeur sans problème relié et un majeur relié à un problème, *quand* on résout le parent, *alors* le majeur sans problème reste ouvert et figure dans `unresolvedChildren` avec la raison ; les deux autres passent Résolu. *Étant donné* un parent relié à l'incident conservé et un enfant non relié, *quand* on résout le parent en *Doublon*, *alors* l'enfant reste ouvert, sans code, et figure dans `unresolvedChildren`. *Étant donné* un enfant rattaché, *quand* on change son périmètre pour un autre que celui du parent, *alors* 400 et rien ne change ; détaché, il se déplace. *Étant donné* un parent avec un enfant ouvert rattaché, *quand* on change le périmètre du parent, *alors* 400 et rien ne change ; l'enfant détaché, le parent se déplace. *Étant donné* un parent avec un enfant résolu et un enfant ouvert, *quand* on change le périmètre du parent, *alors* 400 tant que l'enfant ouvert est rattaché ; celui-ci détaché, le parent se déplace et l'enfant résolu le suit, toujours rattaché, son changement de périmètre tracé dans son historique.
- **INC-21** — *Étant donné* un service avec un SLA en vigueur (P2 = 8 h) et des heures de service 24/7, *quand* on crée un incident P2 à 10 h, *alors* `ResolutionDueAt` = 18 h le même jour.
