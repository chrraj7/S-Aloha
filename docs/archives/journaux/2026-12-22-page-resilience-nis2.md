# 2026-12-22 — Une page « Résilience et NIS 2 » pour qui porte la sécurité ou la continuité

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `docs/reference/resilience-et-nis2.md`, publiée sur le site sous « Découvrir ». Elle
  dit, exigence par exigence, ce que S-Aloha apporte face au point 4 de l'annexe du règlement
  d'exécution (UE) 2024/2690 (plan de continuité de l'activité et de rétablissement, sauvegardes et
  ressources redondantes, gestion des crises), sur trois niveaux : Outillé, En partie, Hors périmètre.
  - **Outillé** : rétablir selon le plan (4.1.2), ordre et objectifs de rétablissement (4.1.2 e, f),
    tester et réexaminer les plans (4.1.4), tester la récupération des sauvegardes (4.2.6).
  - **Hors périmètre, dit tel quel** : le bilan d'impact sur l'activité (4.1.3), les sauvegardes et
    la redondance (4.2.1, 4.2.3 à 4.2.5), la procédure de crise (4.3.1, 4.3.3).
  - Autour du tableau : le fil « de la CMDB à la reconstruction », un rançongiciel en quatre temps
    avec ses captures, la préparation à froid, les limites, l'essai, les sources.
- **Sources lues** : le texte français officiel du règlement, obtenu de l'Office des publications
  (`publications.europa.eu/resource/celex/32024R2690`, EUR-Lex ne servant qu'une page vide) ; le
  guide de l'ENISA de juin 2025, pages 51 à 62. Les intitulés du tableau sont des résumés, dans les
  termes de la version française (« plan de continuité de l'activité et de rétablissement », « bilan
  d'impact sur l'activité », « ressources redondantes ») ; aucun passage n'est recopié.
- **Ce que la page ne prétend pas** : que l'outil rende conforme ; qu'il soit le seul à le faire.
  Aucun organisme cité n'a validé S-Aloha.
- **Non fait** : la correspondance détaillée avec les guides de l'ANSSI, qui n'ont pas été relus (la
  page ne cite que la structure des points de préparation) ; l'édition anglaise (`pub/en`) ; le
  rendu du site, non relu dans un navigateur.
- **Documentation** : `docs/reference/resilience-et-nis2.md`, `mkdocs.yml`, `docs/readme.md`,
  `README.md`, `docs/assets/site/accueil.html`
- **Commit** : Page « Résilience et NIS 2 »
