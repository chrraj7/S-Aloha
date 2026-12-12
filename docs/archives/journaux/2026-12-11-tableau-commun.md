# 2026-12-11 — Tableau commun, premier lot

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : un composant `DataTable` (`core/components/DataTable.jsx`) décrit un tableau par
  ses colonnes et ses lignes. Vingt-six tableaux écrits à la main y passent : reporting
  (incidents, demandes, problèmes, conformité, configuration, fonctionnalités assistées,
  synthèse), onglets Liens et Historique des fiches, inventaire, résilience, modèles de
  changement standard, périmètres, utilisateurs, santé, journal d'audit, index de recherche,
  jetons d'accès.
- **Pourquoi** : audit de design du jour (A22). 61 tableaux écrits au fil des passes : 45
  fichiers sans `scope` sur leurs en-têtes, des colonnes d'actions sans nom, la cellule vide
  écrite « — » ici et rien là, des tableaux sans cadre. Le mainteneur a demandé le tableau
  commun avant la suite du lot 2.
- **Effet visible** : au-dessus de 640 px, rien ne change. Sur téléphone, ces tableaux prennent
  la carte par ligne posée le même jour pour les registres.
- **Vérifié** sur le laboratoire, sur dix-sept vues à 1 440 et 390 px : aucune erreur de page,
  aucun tableau ni page plus large que l'écran, tous les en-têtes avec `scope`.
- **Reste** : une quarantaine de tableaux (découverte du réseau, sas de staging, fiches de CI, de
  service, d'accord et de demande, réglages, console, projets, évaluations), dont ceux à
  structure propre.
- **Deuxième lot, le même jour** : onze tableaux de plus (mesures du tri assisté, de la CMDB
  assistée et de la rédaction assistée, état des fonctionnalités optionnelles, calendrier des
  changements, écarts d'une évaluation, composants d'un projet, plan de reconstruction d'un
  service, respect mensuel d'un accord, déclarations d'un incident, avancement des projets).
  Dans la carte d'un téléphone, le titre vient sous la référence et le statut quelle que soit
  la place de sa colonne. Vérifié sur le laboratoire sur neuf vues aux deux largeurs ; l'onglet
  de suivi d'un accord et le plan de reconstruction, sans données dans le laboratoire, n'ont
  pas été vus remplis.

