# 📊 Reporting

> Tableau de bord des pratiques (page **Reporting**, `/reports`) : santé des services,
> incidents, problèmes, changements et projets, conformité. Capacité transverse du socle
> (`backend/Core/Pilotage/DashboardController.cs`, `frontend/src/core/pages/Reporting.jsx` et
> `reporting/`), pas une pratique ITIL. Préfixe des règles : **REP**. Conventions (✅ / 🔜,
> lots) : [règles métier](regles-metier.md#3-conventions-de-ce-référentiel). Indicateurs
> propres à chaque pratique : § 8 de son document.

<sub>[← Documentation](../readme.md) · [Produit](produit.md) · [Règles métier](regles-metier.md) · [Architecture](architecture.md) · [Base de données](base-de-donnees.md) · [Frontend](frontend.md) · [Exploitation](exploitation.md) · [Sécurité](securite.md) · [Glossaire](glossaire.md)</sub>

## 1. Objectif

Donner en un écran l'état du service rendu et ce qui demande une action : un score de
santé expliqué, les incidents à suivre, les causes racines en attente, les changements et
projets à risque, la conformité, l'état de la CMDB. Chaque onglet se lit seul et s'exporte.

## 2. Filtres et onglets

Filtres communs, conservés dans l'URL (`?tab=&period=&from=&to=&service=&perimeter=`) :

- **Période** : 7, 30 (défaut), 90 jours, 12 mois ou personnalisée ; bornes **incluses**,
  aujourd'hui compris ([SOC-18](regles-metier.md#7-reporting)).
- **Service** : nom d'un service du catalogue. Il filtre les **incidents**, les
  **demandes** et les **problèmes** (service affecté), pas les changements ni les projets, qui n'ont pas de
  service ; les onglets Changements & projets et Configuration & inventaire l'ignorent.
- **Périmètre** ([PER-09](perimetres.md)) : les indicateurs portent sur les périmètres de
  l'utilisateur (tous pour l'Admin) ; le filtre, affiché dès qu'on en a plusieurs, en retient
  un. Un périmètre qui n'est pas le sien ne renvoie rien.

La barre d'onglets ne défile jamais : quatre onglets y portent un libellé court (« Synthèse »,
« Conformité », « Configuration », « Assisté » ; le nom complet reste celui du panneau, de
l'impression et des lecteurs d'écran), les huit tiennent ainsi sur une ligne sur un grand écran,
et la barre passe à la ligne sur un écran plus étroit. Les filtres et les exports sont sur la
ligne du titre.

| Onglet | API | Règles |
|---|---|---|
| Synthèse globale | `GET /api/reports/dashboard/overview` | REP-01 à REP-07 |
| Incidents | `GET /api/reports/dashboard/incidents` | REP-10 à REP-16 |
| Demandes | `GET /api/reports/dashboard/requests` | REP-60 à REP-63 |
| Problèmes | `GET /api/reports/dashboard/problems` | REP-20 à REP-26 |
| Changements & projets | `GET /api/reports/dashboard/changes-projects` | REP-30 à REP-35 |
| Conformité & métriques | `GET /api/reports/dashboard/compliance` | REP-40 à REP-45 |
| Configuration & inventaire | `GET /api/reports/dashboard/configuration` | REP-50 à REP-54 |
| Continuité (gestionnaires) | `GET /api/reports/dashboard/continuity` | [SCM-33](processus/gestion-de-la-continuite-des-services.md#8-console-et-indicateurs) |
| Fonctionnalités assistées (gestionnaires) | `GET /api/reports/dashboard/assisted` | REP-70 |

Paramètres : `from`, `to` (dates, incluses), `service` (facultatif, sans tenir compte de la
casse). Policy : User. L'ancien point d'entrée `GET /api/reports/summary` reste servi.

### Présentation

Un tableau de bord en **widgets** (`reporting/charts.jsx`) :

- **Tuiles** d'indicateurs : libellé en petites capitales au-dessus du chiffre, unité en plus
  petit, précision dessous ; une tuile en alerte porte un liseré rouge **et** la mention
  écrite de l'alerte. Les rangées se remplissent sans trou (5 ou 6 tuiles : 3 par ligne ;
  7 ou 8 : 4).
- **Intertitres** à repère carré par thème dans les onglets denses : *Conformité réglementaire*,
  *Niveaux de service*, *Amélioration continue*, *Connaissances* ; *CMDB*, *Découverte et
  cycle de vie*.
- **Score de santé** en jauge circulaire, à la couleur de son niveau.
- **Barres horizontales** : une valeur nulle n'a pas de barre, et son chiffre est en retrait.
- **Graphiques** dessinés à la largeur réelle de leur carte (hauteur fixe, graduations à
  11 px) : des **colonnes empilées** pour les comptes par jour (volumétrie, découverte) —
  par **semaine** au-delà de 45 jours —, avec le total de chaque série en légende ; une
  **courbe** pour les cumuls (burn-up). Tout graphique bascule en tableau (« Voir les
  données ») ; une série entièrement nulle affiche « Aucune donnée sur la période ».

## 3. Synthèse globale

| ID | Règle | Statut | Lot |
|---|---|---|---|
| REP-01 | **Score de santé** = 100 − pénalités, plancher 0, formule affichée sous le score : incidents majeurs ouverts −25 chacun (50 au plus), P1 ouverts non majeurs −10 (30 au plus), incidents ouverts hors SLA −5 (25 au plus), changements en échec clos sur la période −5 (20 au plus), projets hors tolérance de délai ou de coût −10 (20 au plus). **Bon** ≥ 80, **Dégradé** 50 à 79, **Critique** < 50 | ✅ | |
| REP-02 | Indicateurs : incidents majeurs ouverts (en alerte), **taux de résolution dans le SLA** sur la période (incidents résolus ayant une échéance, [INC-21](processus/gestion-des-incidents.md)), changements planifiés **cette semaine** (lundi à dimanche, hors rejetés), **projets à risque** (tolérance À surveiller ou Hors tolérance, [PRJ-31, PRJ-32](processus/gestion-de-projet.md)) ; un indicateur de l'instant (incidents majeurs ouverts, changements de la semaine en cours) le dit sous sa valeur, « hors période » | ✅ | |
| REP-03 | **Volumétrie** par jour de la période (colonnes regroupées par semaine au-delà de 45 jours) : incidents et demandes créés, changements mis en œuvre (début planifié des changements Planifié, Mis en œuvre ou Clos) | ✅ | |
| REP-04 | **Incidents et problèmes ouverts par priorité** (un compte par priorité, pas une matrice impact × urgence) : P1 Critique, P2 Élevée, P3 Moyenne, P4 Basse, à l'instant | ✅ | |
| REP-05 | **État de tolérance** d'un projet (délai, coût) : même calcul que la synthèse du projet ([PRJ-31, PRJ-32](processus/gestion-de-projet.md)) | ✅ | |
| REP-06 | **Projets à risque ou en retard** : liste avec leur état de tolérance et le lien vers la fiche | ✅ | |
| REP-07 | **Badges** des onglets : Incidents = majeurs ouverts + ouverts hors SLA (rouge s'il y a un majeur) ; Demandes = demandes en retard (REQ-30) ; Problèmes = RCA en attente (REP-22) ; Changements & projets = projets hors tolérance + changements en échec (rouge s'il y a un projet hors tolérance) ; Conformité = SLA à revoir ; Configuration = actifs matériels en fin de support dépassée + actifs du sas de staging à rapprocher ou en conflit, pour les gestionnaires (rouge s'il y a une fin de support dépassée) | ✅ | |
| REP-08 | **Exports** : CSV de l'onglet actif (séparateur « ; », BOM UTF-8, décimales à la française : s'ouvre tel quel dans Excel ; une cellule texte qui commence par `=`, `+`, `-`, `@`, une tabulation ou un retour chariot est précédée d'une apostrophe et reste du texte, un nombre reste un nombre ; une cellule qui contient « ; », un guillemet, un saut de ligne ou un retour chariot est mise entre guillemets ; les heures sont dans le fuseau de l'organisation, nommé dans l'en-tête de leur colonne, [ORG-13](organisation.md)) ; **PDF** par l'impression du navigateur, sous un en-tête qui dit la période, le service et le périmètre (comme l'export CSV), tous les onglets chargés puis imprimés à la suite, chacun sur une nouvelle page, toujours en thème clair, barres et légendes comprises même sans l'option « arrière-plans » du navigateur | ✅ | |
| REP-09 | **Période** : d'un jour à deux ans, le début avant la fin, entre 2000 et 2100 ; 400 sinon, avec le motif. Les onglets rendent un point par jour : la période borne la réponse | ✅ | |

## 4. Incidents

| ID | Règle | Statut | Lot |
|---|---|---|---|
| REP-10 | **MTTR** : moyenne en heures de `ResolvedAt − CreatedAt` des incidents résolus sur la période | ✅ | |
| REP-11 | **MTTD** : moyenne en heures de `CreatedAt − OccurredAt` des incidents déclarés sur la période qui ont un début constaté ([INC-27](processus/gestion-des-incidents.md)), avec le nombre d'incidents mesurés | ✅ | |
| REP-12 | **FCR** : part des incidents résolus au premier contact ([INC-23](processus/gestion-des-incidents.md)) parmi les résolus de la période | ✅ | |
| REP-13 | **Backlog par âge** des incidents ouverts : < 24 h, 1 à 7 jours, > 7 jours | ✅ | |
| REP-14 | **Burn-up** : cumul jour par jour des incidents créés et résolus depuis le début de la période ; répartition des créés par catégorie et par service | ✅ (un incident du catalogue compte sous le nom courant de son service, filtre par service compris : un service renommé garde une seule ligne, #938) | |
| REP-15 | **Incidents à suivre** : ouverts majeurs, **SLA en risque** (moins de 25 % du délai restant, [INC-24](processus/gestion-des-incidents.md)) ou **SLA dépassé** ; majeurs d'abord, puis par échéance | ✅ | |
| REP-16 | **Prise en charge et réouvertures** : délai moyen en heures de `FirstResponseAt − CreatedAt` des incidents pris en charge sur la période ([INC-31](processus/gestion-des-incidents.md)) ; part des incidents résolus sur la période rouverts au moins une fois (INC-33) | ✅ | 2 |

## 5. Problèmes

| ID | Règle | Statut | Lot |
|---|---|---|---|
| REP-20 | Problèmes ouverts et **erreurs connues** | ✅ | |
| REP-21 | **Incidents par problème** : nombre moyen d'incidents reliés | ✅ | |
| REP-22 | **RCA en attente** : problème En analyse dont une analyse a conclu, sans cause racine validée sur le problème | ✅ | |
| REP-23 | **Top 5 des services** qui génèrent le plus de problèmes, avec leurs incidents reliés | ✅ | |
| REP-24 | **Entonnoir** : Identifié (Nouveau), RCA en cours (En analyse), Contournement trouvé (Erreur connue sans correctif planifié), Correctif planifié (ouvert, avec une action ouverte ou un changement relié), Clôturé (Résolu ou Clos) | ✅ | |
| REP-25 | **Actions correctives** : ouvertes, en retard (avec leurs responsables R), terminées sur la période | ✅ | |
| REP-26 | **Qualité de la résolution** : part des problèmes Résolu ou Clos dont la cause racine est renseignée ([PRB-33](processus/gestion-des-problemes.md)) ; **récurrences** — problèmes résolus ou clos ayant reçu un incident sur la période, d'après l'alerte PRB-23, en alerte s'il y en a (PRB-35) ; **5 problèmes** aux incidents reliés les plus nombreux (PRB-34) | ✅ | 2, 3 |

## 6. Changements et projets

| ID | Règle | Statut | Lot |
|---|---|---|---|
| REP-30 | **Taux de succès** des changements dont le résultat est renseigné, clos sur la période | ✅ | |
| REP-31 | Changements **par type** (Standard, Normal, Urgent) créés sur la période | ✅ | |
| REP-32 | **Avancement** des projets En cours ou Suspendus : points terminés, sinon phases ou étapes terminées, sinon livrables validés ; moyenne des projets mesurables | ✅ | |
| REP-33 | **Calendrier** des changements des 30 prochains jours (hors rejetés et clos), en Gantt | ✅ | |
| REP-34 | **Matrice 5 × 5** des risques ouverts des projets actifs (probabilité × impact) ; l'avancement, les tolérances et cette matrice se lisent aussi dans l'espace Projets ([PRJ-35](processus/gestion-de-projet.md#6-synthèse-calculs-et-alertes)) | ✅ | |
| REP-35 | **Effets des changements** : part des changements mis en œuvre sur la période reliés à un incident créé dans les 7 jours qui suivent ([CHG-33](processus/habilitation-des-changements.md)) ; délai moyen d'autorisation des Normal et Urgent autorisés sur la période (CHG-34) ; **respect des créneaux** — dates réelles comprises dans les dates planifiées, parmi les changements mis en œuvre aux dates réelles saisies (CHG-35) | ✅ | 2, 3 |

## 7. Conformité et métriques

| ID | Règle | Statut | Lot |
|---|---|---|---|
| REP-40 | Dernière **évaluation NIS 2 validée** : score, maturité (par niveaux ou par seuils, la règle indiquée, [NIS-28](processus/conformite-nis2.md#6-délais-calculs-et-alertes)), score par pilier, écarts, actions d'amélioration reliées ([NIS-10 à NIS-12](processus/conformite-nis2.md)), calculés sur ses exigences figées ([NIS-18](processus/conformite-nis2.md)). Seule une évaluation Validée donne un score ; les évaluations non validées sont listées à part (référence, statut, lien vers la fiche), sans score | ✅ | |
| REP-41 | **Respect des SLA par service** (incidents résolus sur la période ayant une échéance) et **SLA à revoir** (En vigueur, date de revue passée) | ✅ (incidents rangés sous le nom courant de leur service du catalogue, #938) | |
| REP-42 | **Amélioration continue** : registre par statut, améliorations réalisées sur la période | ✅ | |
| REP-43 | **Connaissances** : articles publiés, brouillons, revues en retard, publications de la période | ✅ | |
| REP-44 | **Déclarations réglementaires** : par régime, déclarations de la période (prise de connaissance), en cours, non requises, et respect des délais par étape — envois faits avant leur échéance / envois (DRG-20, [DRG](processus/declarations-reglementaires.md)) ; export CSV | ✅ | 2 |
| REP-45 | **Indicateurs des pratiques** : NIS 2 — écarts dotés d'une amélioration reliée (NIS-31) et évolution du score depuis l'évaluation validée précédente du même périmètre (NIS-30) ; **disponibilité** de la période des SLA En vigueur dotés d'une cible (SLM-21, SLM-31) ; amélioration — réalisées sur la période par source, délai moyen de la validation à la réalisation en jours, taux d'abandon (CSI-30 à CSI-32) ; connaissances — articles à jour, incidents résolus de la période reliés à un article, 10 articles les plus reliés à des incidents ou des demandes (KB-30 à KB-32) ; déclarations — délai moyen de la prise de connaissance à la qualification de l'incident, déclarées et non requises par régime (DRG-21, DRG-22) | ✅ | 2, 3 |

## 8. Configuration et inventaire

État de la CMDB **à date** (CI non retirés de mes périmètres) : la période ne règle que la
graphique de la découverte. Le sas de staging n'est montré qu'aux gestionnaires, sur les
périmètres qu'ils gèrent ([CFG-40](processus/gestion-de-la-configuration.md)). La section « Résilience »,
elle aussi pour les gestionnaires et leurs périmètres, suit la cartographie : services cartographiés, avec RTO et
RPO cibles, dont la durée estimée de reconstruction dépasse le RTO cible ; composants critiques à fiche de
reconstruction complète ; tests de restauration à jour ([CAR-20](cartographie-et-resilience.md#34-nis-2-et-pilotage)) ✅.

| ID | Règle | Statut | Lot |
|---|---|---|---|
| REP-50 | **Répartitions de la CMDB** : CI par type, par environnement, par statut ; applications par criticité (« Non renseignée » comprise) ([CFG-31](processus/gestion-de-la-configuration.md)) | ✅ | |
| REP-51 | **Couverture du portefeuille applicatif** : part des applications avec code, direction, propriétaire métier, responsable DSI et criticité ([CFG-35, CFG-43](processus/gestion-de-la-configuration.md)) | ✅ | |
| REP-52 | **Obsolescence** : actifs matériels par état de support, actifs en fin de support dépassée ou dans les 6 mois (25 au plus, du plus ancien au plus récent), avec la source de la date ([CFG-38, CFG-47](processus/gestion-de-la-configuration.md)) ; en alerte s'il y en a une dépassée | ✅ | |
| REP-53 | **Découverte** (gestionnaires) : actifs à rapprocher, en conflit, inconnus (Shadow IT, 25 derniers listés), rapprochés ; actifs par source ; nouveaux actifs et rapprochements par jour de la période ([CFG-36, CFG-37, CFG-42](processus/gestion-de-la-configuration.md)) | ✅ | |
| REP-54 | **Qualité de la CMDB** : exactitude — part des CI En service vérifiés depuis moins de 12 mois, avec le nombre de CI En service mesurés ([CFG-32](processus/gestion-de-la-configuration.md)) ; 10 CI reliés au plus d'incidents créés sur la période (CFG-33) ; CI sans propriétaire ni relation, nombre et 25 premiers (CFG-34) | ✅ | 2 |

## 9. Demandes

Demandes de mes périmètres, filtrées par service ; « Hors catalogue » regroupe les demandes
sans modèle ([gestion des demandes](processus/gestion-des-demandes.md), § 8).

| ID | Règle | Statut | Lot |
|---|---|---|---|
| REP-60 | **Indicateurs** : délai moyen de traitement en heures (`FulfilledAt − CreatedAt`, demandes satisfaites sur la période, REQ-40) ; **respect des délais** (satisfaites au plus tard à l'échéance, ou dans la journée d'une échéance saisie / satisfaites ayant une échéance, REQ-41) ; **taux d'approbation** (approuvées / approuvées + rejetées, décisions de la période ; un modèle pré-approuvé ne compte pas ; une demande rejetée l'est à sa dernière modification, REQ-42) ; **satisfaction moyenne** sur 5 (avis de la période, REQ-43) ; demandes ouvertes et en retard | ✅ | 2 |
| REP-61 | **Par modèle du catalogue** : demandes créées, délai moyen, respect des délais, approbation, satisfaction | ✅ | 2 |
| REP-62 | **Avis de satisfaction** par note (1 à 5) | ✅ | 3 |
| REP-63 | **Demandes en retard** ([REQ-30](processus/gestion-des-demandes.md)) : 25 au plus, de l'échéance la plus ancienne à la plus récente, avec le lien vers la fiche ; export CSV de l'onglet | ✅ | 2 |

## 10. Fonctionnalités assistées

Pour les gestionnaires, quand une fonctionnalité assistée est activée : la qualité de ce
qu'elle propose, sur la période et dans les périmètres gérés (tous pour l'Admin). Décidé le
2026-12-05 (constat 10 de l'[audit du 2026-11-30](../archives/audit-contenus-2026-11-30.md)) :
les gestionnaires qui décident les suggestions en voient la qualité, restreinte à leurs
périmètres ; la mesure de toute l'installation reste en Administration.

| ID | Règle | Statut | Lot |
|---|---|---|---|
| REP-70 | **Onglet Fonctionnalités assistées** (gestionnaires d'au moins un périmètre, une fonctionnalité assistée activée ; 403 pour qui ne gère rien) : les suggestions du tri assisté par champ ([TRI-15](tri-assiste-des-tickets.md#3-règles)) et les propositions de la CMDB assistée par tâche ([CMA-13](cmdb-assistee.md#3-règles)) créées sur la période, dans les périmètres gérés (le filtre en retient un ; un périmètre qu'on ne gère pas : 403) : décidées, parts acceptées, corrigées, rejetées, laissées ou expirées, en attente ; sans décision, « — » ; une fonctionnalité coupée n'a pas sa partie ; export CSV de l'onglet | ✅ (rédaction assistée comprise : décisions des brouillons par tâche, [RED-11](redaction-assistee.md)) | 3 |

## 11. Limites connues

- Les **heures** des échéances SLA sont calendaires ; heures de service et suspension En
  attente viendront avec [INC-22](processus/gestion-des-incidents.md).
- Le service d'un incident est retrouvé **par son nom** dans le catalogue en attendant
  INC-20.
- Les indicateurs se calculent en mémoire sur les enregistrements filtrés. Pour les incidents,
  chaque onglet n'en lit qu'une fois, et dans la base, que ceux dont ses indicateurs ont besoin
  (ouverts, ou créés, résolus ou pris en charge sur la période, selon l'onglet), et seulement
  les colonnes lues, sans les textes (#956). Les problèmes, demandes et changements se lisent
  encore en entier : adapté aux volumes d'une DSI, à revoir au-delà de quelques dizaines de
  milliers d'enregistrements.
