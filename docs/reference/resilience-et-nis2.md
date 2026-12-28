# 🧭 Résilience et NIS 2

> **Sauriez-vous reconstruire votre SI ? Tafarina vous le dit en un chiffre, et vous aide à le
> prouver.** Cette page s'adresse à qui porte la sécurité ou la continuité d'une entité soumise à
> NIS 2 : ce que Tafarina apporte face au point 4 de l'annexe du règlement d'exécution (UE) 2024/2690,
> « continuité des activités et gestion des crises », exigence par exigence, et ce qu'il n'apporte
> pas. Le détail des règles est dans la
> [gestion de la continuité des services](processus/gestion-de-la-continuite-des-services.md) et la
> [cartographie et résilience](cartographie-et-resilience.md).

<sub>[← Produit](produit.md) · [Cartographie et résilience](cartographie-et-resilience.md) · [Gestion de la continuité des services](processus/gestion-de-la-continuite-des-services.md) · [Conformité NIS 2](processus/conformite-nis2.md) · [Déclarations réglementaires](processus/declarations-reglementaires.md)</sub>

## 1. De la CMDB à la reconstruction

Au cœur de Tafarina, la CMDB : elle se tient à jour avec vous, se dessine du métier à
l'infrastructure, et dit en combien de temps chaque service se reconstruit. Tout ce qui suit se
calcule à partir d'elle, **sans modèle de langage** et sans double saisie :

- la carte d'un service donne son **ordre de reconstruction** et sa **durée estimée**, comparée à
  son RTO ;
- un **niveau de préparation** par service, de 0 à 5, et un **indice** de 0 à 100 disent où vous en
  êtes et ce qui manque pour progresser ;
- les **exercices** de reprise et de crise se planifient sur l'année, se conduisent en direct et
  laissent leurs mesures ;
- l'**état de la résilience**, figé à sa date, se joint en preuve à votre évaluation NIS 2.

## 2. Un rançongiciel, en quatre temps

**Avant : savoir où l'on en est.** Le poste de pilotage donne l'indice, son objectif, et pour
chaque service ce qui lui manque : une durée estimée au-delà du RTO, une procédure absente, un
composant jamais testé. Les services se classent par criticité, avec le gain d'indice de leur
prochain niveau.

![Capacité de reconstruction : indice, objectif, services par niveau de préparation](../screenshots/34-capacite-de-reconstruction.png)

**S'exercer : le programme de l'année.** Reprises et crises, ce qui est fait, ce qui est en
retard, les services jamais exercés. Un service critique exige une épreuve mesurée ; pour les
autres, un exercice sur table couvre l'année. Chaque constat reçoit une suite.

![Programme annuel des exercices : réalisation, participation, dernière reprise de chaque service](../screenshots/36-programme-annuel.png)

**Le jour venu : conduire la reconstruction.** Le plan devient une liste d'étapes, lancées et
terminées une à une ; chaque service est repris par qui en a l'autorité ; la reprise projetée se
lit face au RTO ; le journal garde les décisions. La même conduite s'ouvre depuis un incident
majeur, en activation réelle.

![Conduite d'une opération : étapes faites, services repris, reprise projetée face au RTO cible](../screenshots/35-conduite-d-une-operation.png)

**Si Tafarina lui-même ne répond plus.** Tafarina vit dans le système d'information : s'il est à
terre ou compromis, la conduite en direct n'est ni possible ni sûre. Le dossier de reconstruction
se garde donc **hors ligne**, imprimé ou sur un support déconnecté, et l'opération se reporte après
coup.

![Dossier de reconstruction hors ligne : production tracée, archive, contenu à imprimer](../screenshots/38-dossier-hors-ligne.png)

## 3. Le règlement, exigence par exigence

Les intitulés résument l'annexe du règlement d'exécution (UE) 2024/2690, point 4, dans les termes
de sa version française. Trois niveaux : **Outillé** (Tafarina porte l'exigence et en garde la
trace), **En partie** (Tafarina y contribue, le reste revient à l'organisation), **Hors périmètre**.

Ce tableau dit ce que l'outil **apporte**. Il ne dit pas qu'une organisation est conforme : la
conformité s'évalue, exigence par exigence, dans l'[évaluation NIS 2](processus/conformite-nis2.md).

### 3.1. Plan de continuité de l'activité et de rétablissement (4.1)

| Point | Ce que le texte demande | Niveau | Ce que Tafarina apporte | Règles |
|---|---|---|---|---|
| 4.1.1 | Établir et maintenir un plan de continuité de l'activité et de rétablissement | En partie | Le volet reconstruction du plan : fiche de chaque composant, ordre par service, dossier hors ligne. Le plan lui-même reste un document de l'organisation | CAR-15, CAR-16, SCM-42 |
| 4.1.2 | Rétablir les opérations conformément au plan | Outillé | Conduite en direct d'une reprise : étapes chronométrées, reprise prononcée par qui a autorité sur le service, fin sur critères ; activation réelle depuis un incident majeur | SCM-12 à SCM-17 |
| 4.1.2 b) | Rôles et responsabilités | En partie | Organisateur, intervenant de chaque étape, participants et leur présence, responsable du service qui prononce la reprise | SCM-04, SCM-12, SCM-14 |
| 4.1.2 c) | Personnes de contact et canaux de communication | En partie | Les responsables figurent au dossier hors ligne ; les canaux de communication ne sont pas décrits | SCM-42 |
| 4.1.2 d) | Conditions d'activation et de désactivation du plan | En partie | L'activation et la fin sont tracées ; leurs conditions s'écrivent dans le plan de l'organisation | SCM-16, SCM-17 |
| 4.1.2 e) | Ordre de rétablissement des opérations | Outillé | Ordre en vagues, calculé sur les dépendances de la CMDB | CAR-16, SCM-12 |
| 4.1.2 f) | Plans de rétablissement et objectifs de rétablissement | Outillé | RTO et RPO cibles par service ; durée estimée par le chemin critique, comparée à la cible | CAR-04, CAR-15, CAR-18 |
| 4.1.2 g) | Ressources nécessaires, sauvegardes et ressources redondantes | En partie | Site de secours de chaque composant ; les sauvegardes et la redondance ne sont pas décrites | CAR-15 |
| 4.1.2 h) | Retour des mesures temporaires à la normale | En partie | Reprise complète ou partielle prononcée par service | SCM-14 |
| 4.1.3 | Bilan d'impact sur l'activité, dont découlent les exigences de continuité | Hors périmètre | Le bilan d'impact n'est pas outillé. Ses résultats se portent : RTO et RPO cibles, incohérences signalées | CAR-04, CAR-13 |
| 4.1.4 | Tester, réexaminer et mettre à jour les plans à intervalles prédéfinis, après un incident important ou un changement majeur ; tenir compte des enseignements | Outillé | Programme annuel, couverture à 12 mois, preuve à confirmer après un changement ou un incident majeur, constats avec leur suite, durées révisées, rapport d'exercice | SCM-07, SCM-08, SCM-10, SCM-11, SCM-17, SCM-21, SCM-37 |

Le guide de l'ENISA recommande de tenir un journal d'activation et d'exécution du plan : décisions
prises, étapes suivies, temps de rétablissement final. La conduite le produit sans saisie de plus
(SCM-13, SCM-15, SCM-17).

### 3.2. Gestion des sauvegardes et des ressources redondantes (4.2)

| Point | Ce que le texte demande | Niveau | Ce que Tafarina apporte | Règles |
|---|---|---|---|---|
| 4.2.1 | Conserver des copies de sauvegarde et prévoir des ressources redondantes | Hors périmètre | Les sauvegardes ne sont pas décrites dans la CMDB, la redondance n'est pas modélisée | — |
| 4.2.2 | Plans de sauvegarde : délai de rétablissement, complétude, stockage, contrôles d'accès, restauration, conservation | En partie | Deux volets seulement : le délai de rétablissement face aux cibles (a) et la restauration, par ses tests (e) | CAR-15, CAR-17, CAR-18 |
| 4.2.3 | Contrôles d'intégrité réguliers des copies de sauvegarde | Hors périmètre | — | — |
| 4.2.4 | Redondance au moins partielle des systèmes, des actifs, du personnel et des canaux | Hors périmètre | Les composants critiques sont classés : ils disent où une redondance compte le plus | CAR-14 |
| 4.2.5 | Guider la surveillance et l'adaptation des ressources par les exigences de sauvegarde et de redondance | Hors périmètre | — | — |
| 4.2.6 | Tester régulièrement la récupération des sauvegardes, consigner les résultats, corriger | Outillé | Tests de restauration par composant, relancés au bout de 12 mois ; une épreuve écrit les tests des composants remis en marche ; écarts mesurés et suites | CAR-17, SCM-06, SCM-07, SCM-20 |

### 3.3. Gestion des crises (4.3)

| Point | Ce que le texte demande | Niveau | Ce que Tafarina apporte | Règles |
|---|---|---|---|---|
| 4.3.1 | Mettre en place une procédure de gestion des crises | Hors périmètre | Tafarina conduit la reconstruction, pas la crise | — |
| 4.3.2 | Rôles en crise, communication avec les autorités compétentes, maintien de la sécurité en crise | En partie | Les communications obligatoires et leurs délais : un incident de sécurité ouvre ses déclarations, aux échéances calculées et rappelées. Les rôles en crise et le maintien de la sécurité restent à l'organisation | [DRG-10, DRG-11](processus/declarations-reglementaires.md) |
| 4.3.3 | Gérer et utiliser les informations reçues des CSIRT et des autorités | Hors périmètre | — | — |
| 4.3.4 | Tester, réexaminer et mettre à jour le plan de gestion des crises | En partie | Exercices de type Crise au registre et au programme, constats suivis ; la thématique de gestion de crise n'a pas de preuve calculée | SCM-01, SCM-07, SCM-10 |

## 4. Les guides de l'ANSSI sur la remédiation

La collection « Cyberattaques et remédiation » de l'ANSSI traite de la reprise de contrôle d'un
système d'information compromis. Tafarina n'outille pas la remédiation dans son ensemble : il outille
la **reconstruction** et sa préparation. Les tableaux ci-dessous reformulent ce que deux guides
recommandent, avec la section et la page où le lire ; ils ne les citent pas.

### 4.1. *Piloter la remédiation* (décembre 2023)

| Ce que le guide recommande | Où | Niveau | Ce que Tafarina apporte | Règles |
|---|---|---|---|---|
| Un ou plusieurs pilotes établissent le plan et en suivent l'exécution | II.3.a, p. 43 | Outillé | Un organisateur par opération, un plan d'exécution, des étapes suivies une à une | SCM-02, SCM-12, SCM-13 |
| Des documents de suivi d'actions pour les équipes | II.3.b, p. 44 | Outillé | Chaque étape a son intervenant, son statut et ses instants | SCM-12, SCM-13 |
| Un format synthétique pour les décideurs, souvent remis à jour | II.3.b, p. 43 | En partie | Le tableau de conduite, relu toutes les 15 secondes, et les entrées « Point de situation » du journal ; le calendrier et le suivi des risques de la remédiation ne s'y tiennent pas | SCM-15, SCM-25, SCM-26 |
| Planifier l'ordre de redémarrage des services, avec les métiers | I.3.d, p. 29 ; II.4.e, p. 49 | Outillé | Ordre en vagues calculé sur les dépendances de la CMDB ; les services classés par criticité | CAR-16, SCM-12, SCM-36 |
| Valider chaque étape et prévoir des points de décision avant de poursuivre | II.4.e, p. 49 | En partie | Chaque étape se termine Faite ou En échec, une étape en échec se reprend ; les tests de validation eux-mêmes ne sont pas décrits | SCM-13 |
| Reprendre une activité après validation par les métiers | I.3.d, p. 29 ; II.4.e, p. 52 | Outillé | La reprise d'un service est prononcée par son responsable, ou par un gestionnaire de son périmètre | SCM-14 |
| Définir les conditions de sortie et les niveaux de service attendus | II.4.a, p. 46-47 | En partie | L'opération se termine quand aucune étape n'est en cours et que chaque service est repris ou non repris ; les objectifs stratégiques de la remédiation ne sont pas modélisés | SCM-17 |
| Recueillir les retours d'expérience, à chaud de préférence | II.4.d, p. 49 | Outillé | Le retour d'expérience est exigé à la clôture ; chaque constat a sa suite, dont une amélioration au registre | SCM-07, SCM-08 |
| Tracer les actions prises, par une main courante | II.2.a, p. 35 | Outillé | Journal horodaté et signé de l'opération. Le guide le dit des mesures d'endiguement ; Tafarina tient ce journal pour la reconstruction | SCM-15 |
| Mener la remédiation hors du système compromis | II.6.d, p. 67 | Limite | Tafarina vit dans le système d'information : le dossier hors ligne et la saisie après coup prennent le relais | SCM-18, SCM-42 |
| Prévoir une procédure de retour à l'état antérieur | II.4.e, p. 52 | Hors périmètre | — | — |
| Endiguer, évincer, éradiquer ; comprendre l'attaque ; sélectionner et piloter des prestataires | II.2.a à c, II.6, partie III | Hors périmètre | Tafarina conduit la reconstruction, pas l'investigation ni la réponse à l'attaque | — |

### 4.2. *Préparer la remédiation* (janvier 2026)

Reconstruire demande plus que des fiches techniques. Tafarina tient **vingt-sept points de
préparation**, dont il embarque la structure — référence, thème, intitulé — du guide de l'ANSSI
*Préparer la remédiation* : chaque point a son état, son responsable, sa preuve (un article de
connaissance publié, ou une mention réservée aux gestionnaires pour un point sensible) et sa revue
annuelle. L'organisation rédige ses propres descriptions ; elle peut ajouter ses points et retirer
ceux qui ne la concernent pas (SCM-40, SCM-41).

![Préparation : taux, points à revoir, état et preuve de chaque point](../screenshots/37-preparation.png)

Les vingt-sept points sont les sous-sections II.c à X.c du guide, sous leurs intitulés. Ses deux
premières, sur la qualification initiale d'un incident et les actions déjà entreprises (II.a,
II.b), ne sont pas reprises : elles relèvent de la réponse à l'incident.

| Ce que le guide recommande | Où | Ce que Tafarina apporte | Règles |
|---|---|---|---|
| Garder une copie du kit de continuité hors du système d'information | III.c, p. 18 | Dossier de reconstruction hors ligne, en archive ou à imprimer ; chaque production est tracée, et relancée au-delà d'un âge que règle l'Admin (90 jours par défaut) | SCM-27, SCM-42 |
| Traiter sur papier les informations d'un incident, quand c'est le plus sûr | I.f, p. 10 | Feuille de conduite et dossier imprimables ; l'opération se saisit après coup | SCM-12, SCM-18, SCM-42 |
| Maintenir ces éléments dans la durée | III.c, p. 18 | Chaque point se revoit 12 mois après avoir été dit prêt. Le guide ne fixe pas de périodicité : celle-ci est un choix de Tafarina | SCM-41 |
| Employer des exercices pour trouver les limites des plans | X.b, p. 44 ; III.a, p. 16 | Programme annuel d'exercices de reprise et de crise, constats suivis | SCM-07, SCM-10 |
| Intégrer ces éléments à la gestion de la continuité et de la reprise d'activité | I.a, p. 6 | Les points se tiennent dans la pratique de la continuité, et leur taux s'affiche au poste de pilotage | SCM-30, SCM-41 |

## 5. Ce que Tafarina ne fait pas

- **Le bilan d'impact sur l'activité** : les objectifs de rétablissement se saisissent, ils ne se
  déduisent pas.
- **La gestion stratégique d'une crise** : cellule de crise, communication de crise, investigation
  d'une attaque.
- **Les sauvegardes et la redondance** : la CMDB ne décrit ni l'emplacement d'une copie, ni sa
  fréquence, ni un composant de secours. La pratique en mesure les effets, par les tests de
  restauration et la perte de données constatée.
- **Garantir** : un indice élevé dit que la reconstruction est préparée, testée et éprouvée, pas
  qu'un sinistre restera sans conséquence. Il se lit dans le temps, au sein de l'organisation, et
  ne compare pas deux organisations.
- **Fonctionner si le système d'information est à terre** : le dossier hors ligne fait alors foi.

## 6. Essayer

Le [mode démonstration](exploitation.md#mode-démonstration) démarre en une commande, sans Active
Directory, et charge un scénario de continuité : un indice, un exercice clos, un exercice préparé
que l'on démarre soi-même, la préparation, le dossier hors ligne et la preuve jointe à une
évaluation NIS 2.

## 7. Sources et attributions

Aucun de ces organismes n'a validé Tafarina : les citer n'emporte ni reconnaissance ni caution de
leur part. Le détail des sources de la pratique est au
[§ 11 de la gestion de la continuité des services](processus/gestion-de-la-continuite-des-services.md#11-sources-et-attributions).

| Source | Droits | Ce que cette page en reprend |
|---|---|---|
| **Commission européenne**, règlement d'exécution (UE) 2024/2690 du 17 octobre 2024, annexe, point 4 — <http://data.europa.eu/eli/reg_impl/2024/2690/oj> | Texte officiel de l'Union européenne ; seule la version publiée au Journal officiel fait foi | Le numéro et l'objet de chaque exigence, résumés dans les termes de la version française |
| **ENISA**, *NIS2 Technical Implementation Guidance*, version 1.0, juin 2025 — <https://www.enisa.europa.eu/publications/nis2-technical-implementation-guidance> | © ENISA, 2025 ; Creative Commons Attribution 4.0 (CC BY 4.0) | La recommandation d'un journal d'activation et d'exécution du plan, reformulée |
| **ANSSI**, *Préparer la remédiation*, collection « Cyberattaques et remédiation », version 1.0, janvier 2026 — <https://cyber.gouv.fr/piloter-la-remediation-dun-incident-cyber> | Licence Ouverte / Open Licence 2.0 (Etalab) | La structure des points de préparation, que la pratique embarque, et cinq recommandations, reformulées, avec leur section et leur page |
| **ANSSI**, *Cyberattaques et remédiation : piloter la remédiation*, version 1.0, décembre 2023 — même adresse | Licence Ouverte / Open Licence 1.0 (Etalab) | Douze recommandations, reformulées, avec leur section et leur page ; aucun passage n'est recopié |
