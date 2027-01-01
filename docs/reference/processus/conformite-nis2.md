# 🛡️ Conformité NIS 2

> Pratique ITIL *Information security management*, appliquée à l'évaluation de la
> conformité à la directive NIS 2. Code : `backend/Modules/ComplianceAssessment`,
> `frontend/src/modules/compliance-assessment`. Préfixe des règles : **NIS**. Socle commun et
> conventions (✅ / 🔜, lots) : [règles métier](../regles-metier.md).

<sub>[← Règles métier](../regles-metier.md) · [Toutes les pratiques](readme.md)</sub>

## 1. Objectif et périmètre

*Objectif ITIL (gestion de la sécurité de l'information) : protéger l'information dont
l'organisation a besoin pour conduire ses activités, en comprenant et en gérant les risques
pour sa confidentialité, son intégrité et sa disponibilité.*

La pratique mesure la **conformité d'un périmètre** (une organisation, une entité, un
système) aux exigences de la directive **NIS 2**, telles que déclinées par l'ANSSI dans le
**Référentiel Cyber France (ReCyF)** : 20 objectifs de sécurité répartis en quatre piliers
(Gouvernance, Protection, Défense, Résilience), 152 exigences. Une **évaluation** note
chaque exigence applicable, calcule les scores et la maturité, liste les écarts et
alimente le registre d'**amélioration continue**.

**Référentiel** : ReCyF v2.5 du 17/03/2026, marqué « version de travail » par l'ANSSI. Le
dépôt ne contient que sa **structure** (numéros, titres d'objectifs, piliers, codes
d'exigences, thématiques, cibles, numéros de mesures ISO 27002) ; le **texte** des
exigences est **importé par l'administrateur** depuis le document de l'ANSSI : sa
réutilisation commerciale est soumise à autorisation, incompatible avec l'AGPLv3
([ADR-0012](../../decisions/adr-0012-referentiel-nis2-structure-versionnee-texte-importe.md)).
Les correspondances avec les mesures **ISO/IEC 27002:2022** sont celles de la **table de
correspondance publiée par l'ANSSI** (ReCyF ↔ ISO/IEC 27001, 27002 et 27005, portail
[MesServicesCyber](https://messervices.cyber.gouv.fr)) ; seuls les **numéros** des mesures
figurent, sans leurs intitulés, protégés par le droit d'auteur de l'ISO.

**Référentiel configurable** (décision du 2026-12-05,
[ADR-0028](../../decisions/adr-0028-referentiel-nis2-configurable.md)) : la structure
embarquée reste le référentiel par défaut ; l'Admin peut importer une **structure complète**
(CSV ou XLSX), qui la remplace comme version en vigueur, et donner à chaque exigence un
**niveau** : la maturité se calcule alors par niveaux, et non plus par seuils de score
(NIS-26 à NIS-28).

Hors périmètre : la déclaration d'incidents aux autorités, l'analyse de risques
détaillée, la certification.

## 2. Rôles et droits

| Rôle ITIL | Rôle applicatif | Responsabilités |
|---|---|---|
| Responsable de la sécurité / de la conformité | Manager | Crée et pilote les évaluations, les valide, les rouvre |
| Contributeur | User | Répond aux exigences de son domaine |
| Administrateur | Admin | Importe le texte ou la structure du référentiel, règle les niveaux des exigences, supprime |

| Action | User | Manager | Admin | Statut |
|---|---|---|---|---|
| Consulter le référentiel et les évaluations | ✔ | ✔ | ✔ | ✅ NIS-20 |
| Répondre à une exigence (score ou non applicable) | ✔ | ✔ | ✔ | ✅ NIS-04 |
| Créer, modifier, valider, rouvrir une évaluation | ✘ | ✔ | ✔ | ✅ NIS-02 |
| Créer une action d'amélioration depuis un écart | ✘ | ✔ | ✔ | ✅ NIS-15 |
| Importer le texte des exigences | ✘ | ✘ | ✔ | ✅ NIS-21 |
| Importer ou exporter la structure, revenir à la structure embarquée | ✘ | ✘ | ✔ | ✅ NIS-26 |
| Régler le niveau d'une exigence | ✘ | ✘ | ✔ | ✅ NIS-27 |
| Supprimer une évaluation | ✘ | ✘ | ✔ | ✅ NIS-02 |

## 3. Données

### Référentiel (structure embarquée)

Fichiers `backend/Modules/ComplianceAssessment/Referential/objectifs.csv` et
`exigences.csv`, ressources embarquées dans l'API ; la base est **alignée sur eux à chaque
démarrage**.

| Objet | Champs | Statut |
|---|---|---|
| Objectif (`SecurityObjectives`) | Numéro (1 à 20), titre, pilier : Gouvernance (6), Protection (9), Défense (2), Résilience (3) | ✅ |
| Exigence (`SecurityRequirements`) | Code (ex. `5.B.4-EI/EE`), objectif, thématique, cibles (`ForImportant`, `ForEssential`), numéros des mesures ISO 27002 correspondantes selon la table de l'ANSSI (séparés par des espaces), ordre, **texte importé** et date d'import | ✅ |
| Exigence : `Level` | Niveau de l'exigence, 2 à 5, vide par défaut (NIS-27) | ✅ |
| Exigence : `Retired` | Absente de la structure en vigueur : gardée en base (des réponses peuvent la viser), plus proposée aux évaluations non validées, plus répondue (400) (NIS-22, NIS-26) | ✅ |
| Version en vigueur (`ReferentialStates`, une ligne) | Structure importée ou non, libellé de la version en vigueur, auteur et date de l'import, version embarquée connue à l'import (NIS-22, NIS-26) | ✅ |

Cibles : 76 exigences « EI/EE » (entités importantes et essentielles) et 76 exigences
« EE » (entités essentielles seulement) ; 130 exigences portent au moins une mesure ISO.

### Évaluation (`Assessments`, `EVA-AAAA-NNNN`)

Champs communs (référence, titre, description = périmètre évalué, statut, responsable AD,
créateur, dates) : [socle](../regles-metier.md#5-règles-communes-aux-processus).

| Champ | Type | Oblig. | Valeurs / règle | Statut |
|---|---|---|---|---|
| `EntityCategory` | texte 30 | ✔ | Entité importante, Entité essentielle | ✅ |
| `Status` | texte 30 | auto | Brouillon, En cours, Validée | ✅ |
| `ValidatedBy`, `ValidatedAt` | texte, date | auto | Validation (SOC-08) | ✅ |
| `ReferentialVersion` | texte 100 | auto | Version du référentiel évaluée (celle en vigueur à la création, puis à chaque réouverture) | ✅ NIS-18 |
| `FrozenRequirementsJson` | texte (JSON) | auto | Exigences applicables figées à la validation (code, objectif, pilier, thématique, niveau NIS-27) ; effacées à la réouverture ; non exposé par l'API | ✅ NIS-18 |
| `NextAssessmentDate` | date | | Prochaine évaluation : 12 mois après la validation si vide ou passée ; reste modifiable sur une évaluation validée | ✅ NIS-16 |

### Réponse (`AssessmentResponses`)

| Champ | Type | Règle | Statut |
|---|---|---|---|
| `RequirementId` | lien | Exigence applicable à la catégorie | ✅ |
| `Score` | entier | 0 (absent) à 3 (maîtrisé) ; vide si non applicable | ✅ |
| `NotApplicable` | booléen | Exige une justification à la validation | ✅ |
| `Justification` | texte | | ✅ |
| `UpdatedBy`, `UpdatedAt` | | Dernier répondant | ✅ |
| Preuves (`AssessmentEvidences`) | liens | Enregistrements désignés par leur référence (changement, article, CI…) : type, identifiant, référence et titre recopiés, auteur, date ; une même preuve une fois par exigence ; supprimées avec l'évaluation ; preuve calculée de la découverte (NIS-25) : type `discovery`, sans cible, contenu figé (`Content`), une par réponse ; preuve calculée de la résilience ([CAR-19](../cartographie-et-resilience.md#34-nis-2-et-pilotage)) : type `resilience`, de même | ✅ NIS-08, NIS-25 (pièces jointes : sur l'évaluation, SOC-25 ; par réponse 🔜) |

## 4. Cycle de vie

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Brouillon : Manager
    Brouillon --> EnCours : 1re réponse (auto)
    EnCours --> Validee : toutes les réponses, N/A justifiés
    Validee --> EnCours : réouverture (Manager)
    EnCours : En cours
    Validee : Validée
```

| De → Vers | Qui | Conditions (400 sinon) | Effets | Statut |
|---|---|---|---|---|
| — → Brouillon | Manager | Titre, catégorie d'entité | Référence | ✅ |
| Brouillon → En cours | Auto | Première réponse enregistrée | | ✅ NIS-03 |
| En cours → Validée | Manager | Toutes les exigences applicables ont une réponse ; tout « non applicable » est justifié | `ValidatedAt`, `ValidatedBy` ; réponses et champs figés | ✅ NIS-05, NIS-06 |
| Validée → En cours | Manager | | Validation effacée | ✅ NIS-07 |

## 5. Règles de gestion

| ID | Règle | Statut | Lot |
|---|---|---|---|
| NIS-01 | La **catégorie d'entité** filtre les exigences applicables : *Entité importante* → exigences « EI/EE » ; *Entité essentielle* → toutes | ✅ | |
| NIS-02 | Créer, modifier, valider, rouvrir : Manager ou Admin ; supprimer : Admin. Référence `EVA-AAAA-NNNN`, statuts Brouillon → En cours → Validée | ✅ | |
| NIS-03 | La **première réponse** fait passer l'évaluation de Brouillon à En cours | ✅ | |
| NIS-04 | Tout rôle répond à une exigence **applicable** : score 0 à 3, ou « non applicable » avec justification ; une exigence non applicable à la catégorie ⇒ 400 | ✅ | |
| NIS-05 | **Validation** seulement si toutes les exigences applicables ont une réponse et si tout « non applicable » est justifié (400 avec le nombre manquant) | ✅ | |
| NIS-06 | Une évaluation **validée est figée** : ses réponses et ses champs ne se modifient plus (400) | ✅ | |
| NIS-07 | Seul un gestionnaire la **rouvre** (statut En cours), ce qui efface la validation | ✅ | |
| NIS-08 | **Preuves** : chaque réponse peut porter des liens vers des enregistrements (changement, article, CI) et des pièces jointes (SOC-25) | ✅ (liens : tout rôle, tant que l'évaluation n'est pas validée ; dans le questionnaire et l'export ; une preuve dont la cible est dans un périmètre que le lecteur ne voit pas compte, mais elle est servie masquée, « Enregistrement d'un autre périmètre », sans référence ni lien, et ne se retire pas, PER-08) / ✅ (pièces jointes de l'évaluation, onglet « Pièces jointes », SOC-25) / 🔜 (pièce jointe propre à une réponse) | |
| NIS-09 | **Comparaison** de deux évaluations du même périmètre : évolution des scores par exigence, thématique, objectif et pilier | ✅ (onglet « Comparaison », par défaut avec la dernière évaluation validée du périmètre ; 400 entre deux périmètres) | |
| NIS-16 | **Revue périodique** : une évaluation validée porte la date de la prochaine évaluation (12 mois par défaut, recalculée à la validation si elle est passée : décision du mainteneur du 2026-12-31, #930) ; à l'échéance, relance au responsable (console, Relances) | ✅ (notification au pilote, relevé périodique ; console des gestionnaires, Revues échues « À renouveler » ; une date future choisie à la main reste gardée, `ComplianceExitMvpTests.NIS_16_une_echeance_passee_se_recalcule_a_la_revalidation`) | |
| NIS-17 | **Export** de la synthèse (CSV : exigence, score, justification, écart, action liée) pour les auditeurs | ✅ (bouton « Exporter la synthèse (CSV) » ; une ligne par exigence évaluée, objectif, pilier, thématique, non-applicabilité et statut de l'action compris ; « ; » et BOM UTF-8) | |
| NIS-18 | Une évaluation enregistre la **version du référentiel** évaluée ; une nouvelle version embarquée ne modifie pas une évaluation validée : à la validation, ses exigences applicables (code, objectif, pilier, thématique) sont figées, et son questionnaire, son score et la synthèse du reporting (REP-40) s'en servent ; la rouvrir la réaligne sur la version en vigueur. Les évaluations validées avant la règle sont figées au démarrage, avant l'alignement de la structure embarquée | ✅ | |
| NIS-25 | **Preuve calculée de la découverte** : sur une exigence des thématiques « Recensement des SI », « Cartographie des systèmes d'information » ou « Maintien en condition opérationnelle et de sécurité » (objectifs 1 et 5), « Joindre l'état de la découverte » ajoute à la réponse une preuve **figée à sa date**, calculée dans le périmètre de l'évaluation : CI par type, actifs du sas rapprochés, à rapprocher et en conflit, actifs inconnus ([CFG-42](gestion-de-la-configuration.md#5-règles-de-gestion)), actifs en fin de support dépassée ou proche (CFG-47), dernier scan réussi par type de scan, agents nomades actifs et silencieux (CFG-62). Une seule par réponse : la joindre de nouveau la remplace. Comme les autres preuves (NIS-08), tant que l'évaluation n'est pas validée ; dans le questionnaire et l'export (NIS-17). Exigence d'une autre thématique : 400 | ✅ (2026-12-07 : contenu figé dans `AssessmentEvidences.Content`, résumé daté en titre, détail dépliable dans le questionnaire, titre daté dans l'export ; thématiques reconnues par leur nom, accents, casse et apostrophes ignorés ; une identité d'agent en attente d'accord, CFG-59, n'est comptée ni active ni silencieuse) | 3 |

### Référentiel

| ID | Règle | Statut | Lot |
|---|---|---|---|
| NIS-20 | Tout rôle consulte le référentiel (objectifs, exigences, structure et texte importé) | ✅ | |
| NIS-21 | **Import du texte** réservé à l'Admin (section Paramétrage) : CSV séparé par `;` ou `,`, avec une colonne d'identifiant (« Référence » ou « Code ») et une colonne de texte (« Contenu » ou « Texte ») ; BOM et champs multilignes acceptés ; compte rendu : exigences mises à jour, inchangées, codes inconnus, exigences encore sans texte | ✅ | |
| NIS-22 | L'**alignement au démarrage** ajoute ce qui manque, met à jour thématique, cibles et mesures ISO, **n'écrase jamais le texte importé**, et garde en base une exigence retirée de la structure (des réponses peuvent la viser), marquée retirée : elle n'est plus proposée aux évaluations non validées. Il ne touche pas aux niveaux (NIS-27). Une fois une structure importée en vigueur (NIS-26), il ne la modifie plus : une version embarquée plus récente que celle connue à l'import est seulement signalée à l'Admin (Paramétrage), qui peut y revenir | ✅ | |
| NIS-26 | **Import de la structure** réservé à l'Admin (Paramétrage › Référentiel NIS 2) : CSV (séparateur `;` ou `,`, UTF-8 avec ou sans BOM, champs multilignes) ou classeur **XLSX** (première feuille), 5 Mio et 2 000 exigences au plus. Une ligne par exigence, colonnes reconnues par leur nom : code (« Code » ou « Référence », obligatoire, unique), numéro et titre de l'objectif, pilier (Gouvernance, Protection, Défense, Résilience), thématique, cibles (« EI/EE » ou « EE »), mesures ISO (numéros séparés par des espaces), texte (« Texte » ou « Contenu », facultatif), niveau (facultatif, NIS-27). L'Admin nomme la version (libellé nouveau, ex. « ReCyF 2.6 » : déjà en vigueur, embarqué ou évalué par une évaluation ⇒ 409) et voit un aperçu avant l'enregistrement (compte rendu et 20 premières exigences). **Tout ou rien** : une ligne fautive (code vide ou en double, objectif sans titre ou de titre différent d'une ligne à l'autre, pilier ou cible inconnus, niveau hors bornes) refuse le fichier, et le compte rendu désigne chaque ligne. L'enregistrement aligne la base comme NIS-22 (ajoute, met à jour, garde en base l'exigence absente du fichier, retirée de la structure en vigueur ; le texte n'est remplacé que si le fichier en porte un) et fait de la version importée la **version en vigueur** ; les évaluations suivent NIS-18. L'Admin **exporte** la structure en vigueur (CSV, mêmes colonnes, texte et niveaux compris) pour la modifier et la réimporter, et peut **revenir à la structure embarquée**, réalignée aussitôt. Sans colonne Niveau, les niveaux en place sont gardés ; une exigence retirée ne se répond plus (400). Le classeur se lit sans bibliothèque (première feuille, chaînes partagées ou en ligne, nombres ; XML sans DTD ni entité externe) ; une cellule exportée qui commence par = + - @ porte une apostrophe, retirée à la relecture | ✅ | 3 |
| NIS-27 | **Niveau d'une exigence** : 2 *Géré*, 3 *Défini*, 4 *Maîtrisé et mesuré* ou 5 *Optimisé* (échelle de NIS-12 ; 1 *Initial* est le plancher, sans exigence), ou vide. L'Admin le règle exigence par exigence dans Paramétrage, ou par l'import (NIS-26) ; la structure embarquée n'en donne aucun, le ReCyF n'en définissant pas. Un niveau changé vaut pour les évaluations non validées ; une évaluation validée garde les niveaux figés avec ses exigences (NIS-18) | ✅ | 3 |
| NIS-23 | Les exigences **encore sans texte** sont signalées à l'Admin (console, Relances : nombre d'exigences sans texte, lien vers l'import) tant que l'import n'est pas complet | ✅ | 2 |

## 6. Délais, calculs et alertes

| ID | Règle | Statut | Lot |
|---|---|---|---|
| NIS-10 | **Score** (%) = Σ scores / (3 × nombre de réponses notées) × 100, arrondi au dixième ; « non applicable » et exigences sans réponse exclus. Même formule par thématique, objectif, pilier et global : chaque exigence pèse autant | ✅ | |
| NIS-11 | Score **vide** (null) s'il n'y a aucune réponse notée | ✅ | |
| NIS-12 | **Maturité** (échelle inspirée du CMMI) : 1 *Initial* < 25 % ; 2 *Géré* ≥ 25 % ; 3 *Défini* ≥ 50 % ; 4 *Maîtrisé et mesuré* ≥ 75 % ; 5 *Optimisé* ≥ 90 % ; par niveaux quand toutes les exigences applicables en ont un (NIS-28) | ✅ | |
| NIS-28 | **Maturité par niveaux** : quand toutes les exigences applicables d'une évaluation ont un niveau (NIS-27), la maturité est le plus haut niveau N dont toutes les exigences applicables de niveau inférieur ou égal à N sont notées **3** (« non applicable » justifié exclu) ; aucun niveau 2 tenu : 1 *Initial*. Une seule exigence évaluée sans niveau : la maturité suit les seuils (NIS-12) ; si une partie des exigences a un niveau, la synthèse donne le nombre d'exigences sans niveau. La synthèse, l'export (NIS-17) et le reporting (REP-40) indiquent la règle appliquée | ✅ | 3 |
| NIS-13 | **Écart** d'une exigence = 3 − score ; la liste des écarts est triée par écart décroissant | ✅ | |
| NIS-14 | La synthèse montre, pour chaque écart, l'**action d'amélioration** liée et son statut (plan de traitement) ; l'action se retrouve par le code de l'exigence qu'elle garde depuis sa création (NIS-15), pas par son titre : renommée, elle reste celle de l'écart | ✅ | |
| NIS-15 | **Créer une action d'amélioration** depuis un écart : enregistrement AMI (étape 2, priorité Élevée si score ≤ 1, sinon Moyenne ; mesure de départ = score, cible 3/3) relié à l'évaluation et portant le code de l'exigence ; un seul par exigence, liens lus dans les deux sens (409 sinon, avec la référence existante, tue si l'action est dans un périmètre que l'appelant ne voit pas : [PER-08](../perimetres.md)) ; refusé sans écart noté (400) | ✅ (une action Abandonnée tient encore l'écart : le 409 dit « Cet écart est traité par AMI-…, abandonnée : la reproposer depuis sa fiche. », et la synthèse le signale sous l'action ; relancée, elle repasse par la validation d'un gestionnaire, CSI-12 ; décision du mainteneur du 2026-12-31, #931, `ComplianceAssessmentTests.NIS_15_une_action_abandonnee_se_repropose_depuis_sa_fiche`) | |
| NIS-24 | Notifications (SOC-21) : évaluation créée → responsable ; validation ou réouverture → responsable et contributeurs | ✅ | |

## 7. Liens avec les autres pratiques

| Lien | Sens | Règle | Statut |
|---|---|---|---|
| Évaluation → Amélioration | Traitement d'un écart | NIS-15, [CSI-10](amelioration-continue.md) | ✅ |
| Évaluation → Changement, Article, CI | Preuves de mise en œuvre | NIS-08 | ✅ (preuve d'une réponse, ou lien manuel de l'évaluation) |
| Découverte → Évaluation | État de la découverte joint en preuve (recensement, cartographie, maintien en condition) | NIS-25, [CFG-42, CFG-47, CFG-62](gestion-de-la-configuration.md#5-règles-de-gestion) | ✅ |
| Cartographie → Évaluation | État de la résilience joint en preuve (cartographie, continuité et reprise d'activité, exercices et tests) : services cartographiés, cibles de continuité, composants critiques, tests de restauration | [CAR-19](../cartographie-et-resilience.md#34-nis-2-et-pilotage) | ✅ |
| Continuité → Évaluation | État de la capacité de reconstruction dans la preuve de la résilience : indice et niveaux, épreuves depuis 12 mois, temps de reprise tenus, constats ouverts, préparation ; en retour, les scores des thématiques de continuité, de crise et d'exercices de la dernière évaluation validée s'affichent au poste de pilotage | [SCM-24](gestion-de-la-continuite-des-services.md#6-délais-calculs-et-alertes), [SCM-30](gestion-de-la-continuite-des-services.md#53-pilotage-de-la-capacité-de-reconstruction) | ✅ la preuve de la résilience porte l'état de la capacité (2026-12-21) ; scores affichés au poste de pilotage (SCM-30, 2026-12-30) |
| Évaluation → Évaluation | Évaluation précédente du même périmètre | NIS-09 | ✅ (comparaison, sans lien à créer) |
| Incident cyber → Déclaration réglementaire | Obligation de notification NIS 2 (art. 23) | [DRG-01](declarations-reglementaires.md), [INC-41](gestion-des-incidents.md) | ✅ (la qualification ouvre une déclaration reliée à l'incident) |

## 8. Console et indicateurs

Console : évaluations à renouveler (Revues échues, gestionnaires, NIS-16) ✅. Mes évaluations
ouvertes (Mon travail : celles dont je suis le responsable, directement ou par un groupe, en
Brouillon ou En cours) ✅. Texte du référentiel incomplet (Relances, Admin, NIS-23) ✅.

| Indicateur | Calcul | Statut |
|---|---|---|
| Score global, par pilier, objectif, thématique | NIS-10 | ✅ (synthèse de l'évaluation) |
| Niveau de maturité | NIS-12 ; par niveaux, NIS-28 | ✅ |
| Écarts | NIS-13 | ✅ |
| Évolution entre deux évaluations | NIS-09 | ✅ NIS-30 ([REP-45](../reporting.md#7-conformité-et-métriques)) |
| Écarts traités | Écarts avec action d'amélioration / écarts | ✅ NIS-31 (REP-45) |

### Interface

- **Registre** des évaluations : espace **Conformité › Évaluations** (hors des
  pratiques ITIL, [frontend § Navigation cible](../frontend.md#navigation-cible)) ; la page
  porte le titre du menu, « Évaluations ».
- **Fiche** : Informations · **Questionnaire** · **Synthèse** · Liens.
  - *Questionnaire* : exigences applicables regroupées par objectif (blocs repliables, plusieurs
    ouverts à la fois, « Tout déplier ») ; progression ; « Sans réponse seulement » et « Exigence
    suivante sans réponse », qui ouvre son objectif et y place le curseur ;
    score ou « non applicable » enregistrés à la saisie, justification enregistrée à la
    sortie du champ ; lecture seule si l'évaluation est validée. Tant que le texte d'une
    exigence n'est pas importé, elle s'affiche par son identifiant et ses mesures ISO, avec
    un message qui renvoie vers l'import (Paramétrage).
  - *Synthèse* : score global, maturité (et sa règle, niveaux ou seuils, NIS-28 ; nombre d'exigences sans niveau quand une partie en a), couverture (réponses / exigences applicables),
    scores par pilier et par objectif (un bloc par objectif ; sans réponse, « Pas encore
    évalué », sans barre), écarts triés avec le bouton
    « Créer une action d'amélioration », remplacé par le lien vers l'AMI une fois créée.
- **Paramétrage › Référentiel NIS 2** (Admin) : structure embarquée et import du texte ;
  version en vigueur, import (vérifier, puis enregistrer) et export de la structure, retour à
  la structure embarquée, niveau de chaque exigence (NIS-26, NIS-27).

## 9. API

| Route | Policy | Rôle |
|---|---|---|
| `GET /api/assessments` (filtres `status`, `q`, `owner`), `GET /api/assessments/{id}` | User | Registre, fiche |
| `POST /api/assessments`, `PUT /api/assessments/{id}` | Manager | Création, modification, validation, réouverture |
| `DELETE /api/assessments/{id}` | Admin | Suppression |
| `GET /api/assessments/{id}/questionnaire` | User | Exigences évaluées (figées si validée) et réponses ; `referentialVersion`, `currentReferentialVersion`, `frozen` (NIS-18) |
| `PUT /api/assessments/{id}/responses/{requirementId}` | User | Réponse à une exigence |
| `GET /api/assessments/{id}/score` | User | Scores, maturité et sa règle (`maturityRule` : Niveaux ou Seuils, `withoutLevel`, NIS-28), écarts et leur action d'amélioration (`action` : id, référence, statut — NIS-14 ; `hidden` sans référence pour une action d'un autre périmètre, PER-08) |
| `POST /api/assessments/{id}/responses/{requirementId}/evidence` (`{ reference }`), `DELETE /api/assessments/{id}/evidence/{evidenceId}` | User | Preuves d'une réponse (NIS-08) ; 400 si l'évaluation est validée ; 404 pour retirer une preuve masquée (PER-08) |
| `POST /api/assessments/{id}/responses/{requirementId}/discovery-evidence` | User | Preuve calculée de la découverte, figée à sa date (NIS-25) ; 400 hors des thématiques visées ou si l'évaluation est validée |
| `POST /api/assessments/{id}/responses/{requirementId}/resilience-evidence` | User | Preuve calculée de la résilience, figée à sa date ([CAR-19](../cartographie-et-resilience.md#34-nis-2-et-pilotage)) ; 400 hors des thématiques « Cartographie des systèmes d'information », « Continuité et reprise d'activité », « Exercices, tests et entraînements », ou si l'évaluation est validée |
| `GET /api/assessments/{id}/compare/{otherId}` | User | Comparaison avec une évaluation du même périmètre (NIS-09) : global, piliers, objectifs, thématiques (actuel, autre, évolution) et exigences dont la réponse diffère |
| `GET /api/assessments/{id}/export` | User | Lignes de l'export pour les auditeurs : une par exigence évaluée (NIS-17) ; l'interface en fait le CSV |
| `POST /api/assessments/{id}/improvements` (`{ code }`) | Manager | Action d'amélioration depuis un écart |
| `GET /api/compliance/referential` | User | Référentiel en vigueur (version, source, structure embarquée plus récente, objectifs et exigences non retirées, niveaux) |
| `POST /api/compliance/referential/import` | Admin | Import du texte des exigences |
| `POST /api/compliance/referential/structure` (`{ fileName, content }` en base64, `version`, `preview`), `GET …/structure/export`, `POST …/structure/embedded` | Admin | Import de la structure (CSV ou XLSX ; 400 avec les lignes refusées, 409 libellé déjà employé), export de la structure en vigueur (`{ version, csv }`), retour à la structure embarquée (NIS-26) |
| `PUT /api/compliance/referential/requirements/{id}/level` (`{ level }`, 2 à 5 ou `null`) | Admin | Niveau d'une exigence en vigueur (NIS-27) |

Type de lien inter-processus : `assessment` (préfixe `EVA`).

## 10. Scénarios d'acceptation

- **NIS-01** — *Étant donné* une évaluation d'entité importante, *alors* le questionnaire contient les 76 exigences « EI/EE » ; d'entité essentielle, les 152.
- **NIS-03** — *Étant donné* une évaluation Brouillon, *quand* un User note une exigence, *alors* elle passe En cours.
- **NIS-04** — *Étant donné* une évaluation d'entité importante, *quand* on répond à une exigence « EE », *alors* 400.
- **NIS-05** — *Étant donné* une évaluation avec une exigence sans réponse, *quand* un Manager la valide, *alors* 400 « 1 exigence(s) applicable(s) sans réponse » ; avec un « non applicable » sans justification, 400.
- **NIS-06 / NIS-07** — *Étant donné* une évaluation Validée, *quand* on modifie une réponse, *alors* 400 ; un Manager la rouvre, elle repasse En cours et `ValidatedAt` est vide.
- **NIS-10** — *Étant donné* trois réponses notées 3, 2 et 0 et une « non applicable », *alors* le score vaut 55,6 % (5 / 9) et la maturité 3 *Défini*.
- **NIS-15** — *Étant donné* une exigence notée 1, *quand* un Manager crée l'action d'amélioration, *alors* un AMI à l'étape 2, priorité Élevée, est créé et relié ; une seconde demande pour la même exigence renvoie 409 avec la référence existante, même après que l'action a été renommée.
- **NIS-21** — *Étant donné* un CSV avec les colonnes « Code » et « Texte », une ligne au code inconnu et un texte sur deux lignes, *quand* l'Admin l'importe, *alors* le compte rendu cite le code inconnu et le texte multiligne est conservé.
- **NIS-26** — *Étant donné* un classeur XLSX dont une ligne porte le pilier « Détection », *quand* l'Admin l'importe, *alors* rien n'est enregistré et le compte rendu désigne la ligne ; corrigé et importé sous « ReCyF 2.6 », il devient la version en vigueur, une évaluation validée garde ses exigences figées, et un redémarrage ne le modifie pas.
- **NIS-28** — *Étant donné* une évaluation dont toutes les exigences applicables ont un niveau, celles de niveau 2 notées 3 et une de niveau 3 notée 2, *alors* la maturité vaut 2 *Géré* ; une exigence applicable sans niveau, et la maturité suit les seuils (NIS-12), la synthèse le signalant.
- **NIS-25** — *Étant donné* une évaluation En cours du périmètre « Siège » et l'exigence `5.B.2-EI/EE`, *quand* un User joint l'état de la découverte, *alors* une preuve datée du jour donne le nombre d'actifs inconnus et d'actifs en fin de support du seul périmètre « Siège » ; jointe de nouveau le lendemain, elle remplace la première ; sur l'exigence `10.A.1-EI/EE`, 400.
