# ADR-0032 — Gestion de la continuité des services : une capacité de reconstruction pilotée en direct, éprouvée par des exercices

<sub>[← Documentation](../readme.md) · [Toutes les décisions](readme.md)</sub>

- **Date** : 2026-12-18
- **Statut** : proposé
- **Décideur** : Leipa
- **Révision** : 2026-12-18, le jour même, après une passe en profondeur de la première version ; choix arrêtés par le mainteneur le même jour

## Contexte

La cartographie de la CMDB et résilience (F19,
[ADR-0031](adr-0031-cartographie-et-resilience.md)) prépare la reconstruction **sur le papier** :
RTO et RPO cibles des services, fiche de reconstruction par CI, ordre en vagues, durée estimée par
le chemin critique, tests de restauration CI par CI. Elle laissait hors du chantier les
exercices de reprise, « une pratique à part, la gestion de la continuité des services, pourra
suivre ».

Le 2026-12-09, le mainteneur a décidé deux compléments : le **suivi des exercices** de reprise et
de crise, et le **pilotage de la capacité de reconstruction**. La proposition (#735) posait six
décisions, tranchées le 2026-12-18 ; une première spécification a suivi (#736, 20 règles).

Le même jour, le mainteneur a fixé l'objectif du chantier : **offrir aux organisations qui
emploient S-Aloha un outil pour piloter leur capacité de reconstruction, à partir des
fonctionnalités déjà disponibles, en direct, avec ou sans assistance**, en s'appuyant sur des
pratiques de référence. Il a demandé une passe en profondeur de la première version, puis précisé
que « en direct » couvre à la fois un tableau de bord toujours à jour et la conduite d'une
reconstruction, en exercice comme lors d'un incident réel.

La passe a relevé, dans la première version :
- **pas de synthèse** : une liste de compteurs, sans niveau par service ni indice, et un refus de
  principe d'une « note unique », alors que le reporting affiche déjà un score de santé à la
  formule lisible (REP-01) ;
- **une mesure exigée d'un exercice sur table**, où rien n'est exécuté, et des tests de
  restauration « réussis » qu'un tel exercice aurait enregistrés ;
- **la conduite d'une reconstruction réelle écartée**, alors que c'est le moment où l'organisation
  a le plus besoin de son plan, et que le journal d'exécution est une preuve attendue ;
- **aucun lien avec les changements** : une preuve restait valable après une refonte du service ;
- des contradictions : qui voit le programme, qui modifie une mesure après la réalisation, quels
  services relèvent d'un périmètre, le droit d'enregistrer un test sur le CI d'un autre périmètre ;
- **l'organisation absente** : rien sur ce qui se prépare hors des fiches techniques, ni sur un
  plan accessible quand le système d'information est à terre.

## Décision

1. **Une pratique à part**, la gestion de la continuité des services (préfixe `SCM`), au gabarit
   des pratiques ([document](../reference/processus/gestion-de-la-continuite-des-services.md)). Son
   objet est l'**exercice** (`EXE-AAAA-NNNN`), Reprise ou Crise (décision D1).
2. **Quatre formats, dont trois mesurés** : Sur table (rien n'est exécuté, aucune mesure),
   Simulation, Grandeur réelle, et Activation réelle. Une Reprise à un format mesuré est une
   **épreuve** : elle seule démontre un temps de reprise (SCM-05, SCM-34). On mesure la capacité
   démontrée (le temps de reprise mesuré, la perte de données constatée) pour la comparer à
   l'objectif (RTO, RPO) : ce que les glossaires de continuité nomment RTC et RPC.
3. **L'épreuve écrit les tests de restauration** des CI qu'elle a réellement remis en marche, avec
   les droits de qui les a traités (SCM-06, décision D2).
4. **Un niveau de préparation par service, de 0 à 5, cumulatif** : non cartographié, cartographié,
   cadré, préparé, testé, éprouvé. Il se calcule, et dit ce qui manque pour le niveau suivant
   (SCM-34, SCM-31).
5. **Un indice de capacité de reconstruction, de 0 à 100** : la moyenne des niveaux, pondérée par
   la criticité des services (3, 2, 1). Sa formule s'affiche, il se décompose par niveau et par
   criticité, un objectif se fixe par périmètre. C'est une mesure relative : elle se lit dans le
   temps et ne compare pas deux organisations (SCM-35).
6. **Des priorités et une simulation** : le gain d'indice du prochain niveau de chaque service, et
   l'indice qu'on obtiendrait en portant des services à un niveau choisi (SCM-36).
7. **La conduite en direct** d'une Reprise mesurée : un plan d'exécution dressé depuis les cartes
   de tous les services visés, des étapes chronométrées, une reprise prononcée par qui a autorité
   sur le service, l'instant de remise en état noté de lui-même, un
   journal, une fin sur critères, une reprise projetée face au RTO. Les mesures sortent de la
   conduite, sans ressaisie (SCM-12 à SCM-17, SCM-25).
8. **L'activation réelle** : après un incident majeur, la même conduite, reliée à l'incident. Elle
   vaut épreuve (SCM-16).
9. **Hors ligne et après coup** : une feuille de conduite imprimable, une saisie après coup
   marquée et tracée, un dossier de reconstruction à garder hors du système d'information
   (SCM-18, SCM-42).
10. **Couverture à 12 mois glissants** (décision D3) : par une épreuve pour les services critiques,
    par tout format pour les autres ; et une **preuve à
    confirmer** quand un changement ou un incident majeur a touché le service depuis sa dernière
    épreuve (SCM-21, SCM-37).
11. **Les constats vont au registre d'amélioration continue**, source « Exercice » (décision D4) ;
    les durées mesurées reviennent vers les fiches de reconstruction, à revoir (SCM-07, SCM-17).
12. **Pas de nouvelle preuve NIS 2** : la preuve calculée de la résilience (CAR-19) s'enrichit
    (SCM-24, décision D5).
13. **Le pilotage est spécifié avec les exercices** (décision D6) : un poste de pilotage calculé à
    chaque affichage, et un relevé hebdomadaire par service, seul historique conservé, d'où se
    recalcule l'indice passé (SCM-30, SCM-32).
14. **La préparation** : 27 points dont S-Aloha n'embarque que la **structure** (référence, thème,
    intitulé), tirée du guide de l'ANSSI et attribuée partout où elle s'affiche ; ils se prouvent
    par des articles de connaissance revus chaque année (SCM-40, SCM-41).
15. **L'assistance est optionnelle** : trois brouillons de la rédaction assistée (scénario
    d'exercice, point de situation, retour d'expérience) et un outil en lecture seule du serveur
    MCP. Niveaux, indice, projections et relances se calculent sans modèle de langage
    (SCM-50 à SCM-52).
16. **« En direct » par relecture périodique**, sans dépendance nouvelle (SCM-26).
17. **Des réglages tenus par l'Admin**, aux valeurs proposées par défaut : l'écart de durée à
    revoir (25 %), l'âge du dossier hors ligne (90 jours), le délai du retour d'expérience
    (30 jours), la criticité qui exige une épreuve (Élevée), les quatre yeux sur la reprise (non)
    (SCM-27).
18. **Les sources sont citées, avec leurs droits**, dans le document public de la pratique (§ 11),
    et non dans cette seule décision, que le site ne publie pas. S-Aloha reprend des principes,
    reformulés, jamais le texte d'une source.

Choix arrêtés par le mainteneur le 2026-12-18, sur les sept points que la révision lui soumettait :
- le nom « indice de capacité de reconstruction » ; les poids fixes 3, 2 et 1 ;
- **l'exercice sur table** : il couvre l'année d'un service ordinaire, mais un service critique
  exige une épreuve, à un format mesuré ; la criticité visée se règle, Élevée par défaut (SCM-21) ;
- **la reprise d'un service** se prononce par qui a autorité sur lui, son responsable ou un
  gestionnaire de son périmètre ; les quatre yeux sont un réglage de l'Admin (SCM-14) ;
- les seuils sont réglables par l'Admin, aux valeurs proposées par défaut (SCM-27) ;
- les 27 points de préparation : S-Aloha n'en embarque que la structure ; leur état se tient une
  fois pour l'organisation, un périmètre pouvant tenir le sien ; quatre points sensibles ne se
  prouvent que par une mention réservée aux gestionnaires (SCM-40, SCM-41) ;
- une opération se voit de tout son périmètre ;
- l'ANSSI et les sources sont citées.

## Conséquences

- **40 règles**, toutes en lot 3. Douze tables : exercices, participants, services visés, étapes,
  journal, constats, relevés, objectifs, points de préparation, états de préparation, dossiers
  produits, seuils (migration). Un test de restauration gagne un lien facultatif vers l'exercice.
- **Le pilotage se livre d'abord** : les niveaux 0 à 4 ne dépendent que de la cartographie déjà en
  place (carte, cibles, fiches, tests). L'indice a donc une valeur dès la première étape, avant
  tout exercice ; le niveau 5 arrive avec les épreuves.
- La source d'une amélioration gagne la valeur « Exercice » (CSI-10). CAR-15, CAR-16, CAR-17 et
  CAR-19 sont amendées par renvoi, leurs statuts ✅ inchangés. L'incident majeur, le changement,
  l'article de connaissance, la rédaction assistée et le serveur MCP gagnent chacun un lien.
- **La thématique 14 (gestion de crise) reste sans preuve calculée** : la preuve de la résilience
  garde ses thématiques. L'ouvrir est une suite possible, à décider.
- **S-Aloha vit dans le système d'information.** S'il est à terre ou compromis, la conduite en
  direct n'est ni possible ni sûre : le dossier hors ligne fait foi, et l'opération se reporte
  après coup. Le document de la pratique le dit en tête.
- **Une opération se voit de tout son périmètre**, comme un incident de sécurité aujourd'hui. Une
  diffusion restreinte, que la posture de discrétion de l'ANSSI appellerait dans une attaque, n'est
  pas spécifiée ; à décider avec un besoin réel.
- **Les sauvegardes ne sont pas décrites** dans la CMDB ; la pratique en mesure les effets. Suite
  possible : emplacement, copie hors ligne, fréquence.
- Le relevé hebdomadaire compte une ligne par service et par semaine. L'évolution commence au
  premier relevé : le passé ne se reconstitue pas, faute d'historique de la CMDB.

## Alternatives envisagées

- **Un volet de Configuration › Résilience**, sans nouvelle pratique (D1, option B) : écarté.
  L'exercice a son propre cycle, ses participants et ses constats.
- **Des tests de restauration séparés des exercices** (D2, option B) : écarté, la même restauration
  se saisirait deux fois.
- **Un programme libre, sans relance** (D3, option B) : écarté. Les textes de référence demandent
  des tests au moins annuels.
- **Des constats internes à l'exercice** (D4, option B) : écarté, un constat sans suite se perd.
- **Une nouvelle preuve calculée, type `exercises`** (D5, option A, recommandée par la
  proposition) : écartée par le mainteneur, qui préfère une seule preuve de la résilience.
- **Le pilotage spécifié après les exercices** (D6, option A, recommandée) : écarté par le
  mainteneur.
- **Pas d'indice : des mesures, chacune avec son numérateur et son dénominateur** (première
  version) : abandonné à la révision. Une liste de compteurs ne dit ni où l'on en est ni par quoi
  commencer. L'indice garde ce que cette position défendait : il se décompose jusqu'au CI qui
  manque.
- **Un indice additif**, cinq critères indépendants à 20 points : écarté. Il laisserait monter
  l'indice d'un service éprouvé une fois et jamais cartographié depuis. L'échelle cumulative
  interdit de sauter une marche.
- **Un score à pénalités**, comme le score de santé (REP-01) : écarté. Il part de 100 et retranche
  des incidents ; la capacité de reconstruction se construit, elle part de 0.
- **Des poids réglables par l'Admin** : écartés. Changer une pondération changerait le sens de
  l'historique. La version de la formule est notée dans chaque relevé, si elle devait évoluer.
- **Reprendre l'Indice de Résilience Numérique** (IRN, aDRI) : écarté. Il mesure les dépendances
  numériques, pas la reconstruction ; son score officiel est réservé à l'association et à ses
  agréés, et son référentiel ne se réutilise pas librement. S-Aloha ne le calcule pas et n'en
  reprend pas le nom.
- **Un objet « reconstruction » distinct de l'exercice** pour l'incident réel : écarté. Les mêmes
  étapes, le même journal, les mêmes constats se seraient écrits deux fois. L'activation réelle est
  un format du même enregistrement.
- **Laisser la crise réelle à l'incident majeur** (première version) : abandonné. L'incident
  majeur ne porte ni plan, ni étapes, ni temps de reprise.
- **Un canal temps réel** (WebSocket, événements serveur) : écarté. Une relecture toutes les
  15 secondes suffit à une opération qui dure des heures, sans rien ajouter à l'architecture.
- **Un questionnaire de préparation noté**, comme une évaluation NIS 2 : écarté. Les référentiels
  importés ont été abandonnés ([ADR-0025](adr-0025-referentiels-de-conformite-importes.md)), et les
  thématiques de continuité du référentiel NIS 2 s'évaluent déjà. Les points de préparation
  renvoient à des articles de connaissance, qui portent le contenu et sa revue.
- **Embarquer le détail des actions du guide de l'ANSSI**, même reformulé : écarté par prudence. Le
  guide est sous Licence Ouverte 2.0, qui permet l'adaptation avec mention de la source ; mais le
  projet n'embarque que la structure des contenus de l'ANSSI depuis
  l'[ADR-0012](adr-0012-referentiel-nis2-structure-versionnee-texte-importe.md), et l'organisation
  rédige ses propres descriptions. À rouvrir si le mainteneur le souhaite.
- **Un exercice sur table qui couvre toujours l'année, ou qui ne la couvre jamais** : écartés par
  le mainteneur. Le premier laisse un service critique sans jamais de mesure ; le second impose
  autant d'épreuves que de services. La fréquence reste de 12 mois pour tous (D3) ; c'est le
  format exigé qui suit la criticité.
- **Une reprise que l'organisateur prononce pour tout service** : écartée. Il aurait validé un
  service d'un périmètre qu'il ne gère pas. Les quatre yeux imposés à tous bloqueraient une petite
  équipe : ils sont un réglage.
- **Un état de préparation par périmètre, d'office** : écarté, 27 points à tenir autant de fois
  qu'il y a de périmètres. L'état est commun à l'organisation, sauf pour un périmètre qui tient le
  sien.
- **Un relevé quotidien** : écarté, les mesures bougent à l'échelle de la semaine.

## Références

Textes lus pour cette décision, et ce qui en est retenu. Leurs droits sont rappelés au § 11 du
[document de la pratique](../reference/processus/gestion-de-la-continuite-des-services.md#11-sources-et-attributions),
seul publié sur le site.

- **Règlement d'exécution (UE) 2024/2690** de la Commission, annexe, point 4 : un plan qui donne
  l'ordre de reprise et les objectifs de reprise (4.1.2) ; des plans testés, revus et mis à jour à
  intervalles planifiés, et après un incident ou un changement significatif, qui intègrent les
  leçons des tests (4.1.4) ; des tests réguliers de restauration, aux résultats
  documentés (4.2.6) ; un plan de gestion de crise testé de même (4.3.4).
- **ENISA**, *NIS2 Technical Implementation Guidance*, version 1.0, juin 2025 (CC BY 4.0), § 4.1 à 4.3 : tester
  les plans au moins une fois par an ; tenir des journaux d'activation et d'exécution, avec les
  décisions prises, les étapes suivies et le temps de reprise final ; enregistrer les temps de
  reprise tenus et manqués ; garder les plans accessibles pendant une panne, y compris sur papier ;
  ordonner la reprise par dépendances, importance du service et objectifs de reprise.
  <https://www.enisa.europa.eu/publications/nis2-technical-implementation-guidance>
- **ANSSI**, collection « Cyberattaques et remédiation » : *Piloter la remédiation* (version 1.0,
  décembre 2023, Licence Ouverte 1.0) — la séquence endiguement, éviction, éradication et la reconstruction qui les accompagne ;
  le pilotage comme gestion de projet et suivi d'actions ; un format synthétique d'avancement pour
  les décideurs ; le rétablissement d'une activité validé avec le métier ; des conditions de
  sortie. *Préparer la remédiation* (version 1.0, janvier 2026, Licence Ouverte 2.0) — les points
  à préparer à froid, qui « devraient faire partie de la gestion de la continuité d'activité » ; la
  copie du kit de continuité hors du système d'information ; des informations d'incident gardées
  hors d'atteinte de l'attaquant. <https://cyber.gouv.fr/piloter-la-remediation-dun-incident-cyber>
- **ISO 22301:2019**, § 8.5 (programme d'exercices, qui valide dans le temps les stratégies et
  solutions de continuité, et produit des rapports) et § 9.1 (surveillance, mesure, analyse et
  évaluation) ; **ISO/IEC 27031:2025**, préparation des technologies de l'information à la
  continuité d'activité.
- **NIST SP 800-184**, *Guide for Cybersecurity Event Recovery*, décembre 2016 : § 3.1, les
  exercices et les tests confirment ou infirment les objectifs de reprise ; § 4, les mesures de
  reprise doivent être un sous-produit automatique de l'action et ne jamais la gêner, et comparer
  ces mesures entre organisations peut tromper ; tableau 4-1, exemples de mesures (fréquence des
  exercices, dépendances non identifiées, reprises ayant atteint leurs objectifs).
  <https://doi.org/10.6028/NIST.SP.800-184>
- **NIST SP 800-84**, *Guide to Test, Training, and Exercise Programs for IT Plans and
  Capabilities*, 2006 : l'exercice sur table se discute, l'exercice fonctionnel s'exécute dans un
  environnement simulé.
- **NIST Cybersecurity Framework 2.0**, 2024, fonction *Recover* (RC.RP, RC.CO).
- ***Disaster Recovery Journal***, glossaire de continuité : *Recovery Time Capability* et
  *Recovery Point Capability*, la capacité démontrée lors d'un exercice ou d'un événement réel.
  <https://drj.com/bc_glossary_index/r/>
- **CISA**, *Cyber Resilience Review : Method Description and Self-Assessment User Guide*, avril
  2020 (© 2020 Carnegie Mellon University) : des niveaux de maturité, de MIL0 à MIL5, dont chacun
  suppose les précédents. Seul ce principe est retenu ; aucun extrait n'est repris.
- **Argonne National Laboratory**, *Resilience Measurement Index: An Indicator of Critical
  Infrastructure Resilience*, ANL/DIS-13-01, 2013 : un indice de 0 à 100, somme pondérée de
  composants (préparation, atténuation, réponse, rétablissement) ; une mesure relative, dont un
  niveau élevé ne garantit pas qu'un événement restera sans conséquence ; un tableau de bord qui
  simule l'effet d'une mesure. <https://www.osti.gov/biblio/1087819>
- **Règlement (UE) 2022/2554** (DORA), article 11, paragraphe 6 : des plans testés au moins une
  fois par an et après tout changement substantiel, pour les entités financières.
- **aDRI**, Indice de Résilience Numérique, 2026 : huit piliers, dont la « résilience
  opérationnelle » (continuité d'activité, gestion des incidents, plans de reprise).
  <https://digitalresilienceinitiative.org/>
- Bruneau et al., « A Framework to Quantitatively Assess and Enhance the Seismic Resilience of
  Communities », *Earthquake Spectra*, 19 (4), 2003 : la rapidité du rétablissement comme mesure,
  d'où vient la courbe de rétablissement (SCM-25).
