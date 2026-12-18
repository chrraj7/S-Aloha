# 2026-12-18 — Révise la gestion de la continuité des services (F20) : pilotage en direct de la capacité de reconstruction, 40 règles

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : révision, le jour même, de la spécification du chantier **F20**
  ([document de pratique](../../reference/processus/gestion-de-la-continuite-des-services.md),
  [ADR-0032](../../decisions/adr-0032-gestion-de-la-continuite-des-services.md),
  [§ F20](../../plan-action.md#gestion-de-la-continuité-des-services-f20)). La pratique passe de 20 à
  40 règles, toutes en lot 3. Elle gagne :
  - un **niveau de préparation** par service, de 0 à 5, cumulatif et calculé (SCM-34), et un
    **indice de capacité de reconstruction** de 0 à 100, à la formule affichée, avec son objectif
    (SCM-35) ;
  - des priorités, le gain d'indice de chaque prochain niveau et une simulation (SCM-36) ;
  - la **conduite en direct** d'une reconstruction : plan d'exécution de plusieurs services, étapes
    chronométrées, reprise prononcée par le métier, journal, fin sur critères, reprise projetée face
    au RTO, saisie après coup (SCM-12 à SCM-18, SCM-25, SCM-26) ;
  - l'**activation réelle**, ouverte depuis un incident majeur, qui vaut épreuve (SCM-16) ;
  - la **preuve à confirmer** après un changement ou un incident majeur (SCM-37) ;
  - la **préparation** : 27 points dont la structure est tirée du guide de l'ANSSI, un dossier de
    reconstruction hors ligne (SCM-40 à SCM-42) ; trois seuils réglables par l'Admin (SCM-27) ;
  - une **assistance optionnelle** : trois brouillons de la rédaction assistée, un outil du serveur
    MCP (SCM-50 à SCM-52).
- **Pourquoi** : le mainteneur a fixé l'objectif du chantier, offrir un outil pour piloter la
  capacité de reconstruction à partir des fonctionnalités existantes, en direct, assisté ou non,
  sur des pratiques de référence, et demandé une passe en profondeur de la première version (#736).
- **Défauts corrigés** de la première version : une mesure exigée d'un exercice sur table, qui
  aurait enregistré des tests de restauration réussis sans rien restaurer ; le droit d'enregistrer
  un test sur le CI d'un autre périmètre ; des mesures modifiables par un participant après la
  réalisation ; le programme visible de tous dans un tableau, des seuls gestionnaires dans l'API ;
  des services sans rattachement défini à un périmètre ; une preuve sans limite d'âge ni lien avec
  les changements ; le refus d'une synthèse chiffrée, contraire à l'usage du reporting (REP-01) ;
  des étapes du chantier où la clôture précédait les suites qu'elle exige.
- **Décisions du mainteneur** (2026-12-18) : « en direct » couvre le tableau de bord et la conduite
  d'une reconstruction, en exercice comme lors d'un incident réel ; l'assistance s'ajoute à un
  socle qui fonctionne sans elle. Sur les sept choix soumis : le nom « indice de capacité de
  reconstruction », les poids fixes, les 27 points et la visibilité sont retenus ; les seuils
  deviennent réglables par l'Admin ; l'ANSSI et les sources doivent être citées. Après analyse :
  un exercice sur table couvre l'année d'un service ordinaire, un service critique exige une épreuve
  (criticité réglable, Élevée par défaut) ; la reprise se prononce par qui a autorité sur le service,
  les quatre yeux étant un réglage ; l'état de préparation se tient une fois pour l'organisation, et
  quatre points sensibles ne se prouvent que par une mention réservée aux gestionnaires.
- **Sources et droits** : le document de la pratique gagne un § 11, public, qui cite chaque source
  avec ses droits. S-Aloha n'embarque que la structure des points de préparation (référence, thème,
  intitulé), sans le texte du guide de l'ANSSI, comme pour le référentiel NIS 2 (ADR-0012), et
  affiche la source partout où ils paraissent.
- **Références lues** : règlement d'exécution (UE) 2024/2690 et guide technique de l'ENISA ; guides
  de l'ANSSI *Piloter la remédiation* et *Préparer la remédiation* ; ISO 22301 et ISO/IEC 27031 ;
  NIST SP 800-184, SP 800-84 et CSF 2.0 ; glossaire du *Disaster Recovery Journal* ; *Cyber
  Resilience Review* de la CISA ; *Resilience Measurement Index* d'Argonne ; Indice de Résilience
  Numérique de l'aDRI, voisin dont l'indice de S-Aloha se distingue. Détail dans l'ADR-0032.
- **Documentation** : le document de pratique et l'ADR-0032, réécrits ; `cartographie-et-resilience.md`
  (renvois de CAR-15, CAR-16, CAR-17, CAR-19), `processus/gestion-des-incidents.md`,
  `processus/habilitation-des-changements.md`, `processus/gestion-des-connaissances.md`,
  `processus/gestion-des-niveaux-de-service.md`, `processus/conformite-nis2.md` et
  `processus/amelioration-continue.md` (liens), `redaction-assistee.md` et `serveur-mcp.md`
  (renvois), `frontend.md` (navigation cible), `glossaire.md`, `regles-metier.md`,
  `processus/readme.md` (synthèse : 507 ✅, 41 🔜), index des décisions, `docs/plan-action.md`
  (§ F20, état, feuille de route).
- **Suite** : étape 1, le pilotage sur l'existant : les niveaux 0 à 4 et l'indice ne dépendent que
  de la cartographie déjà en place.
- **Commit** : révision de la gestion de la continuité des services (pilotage en direct, 40 règles)
