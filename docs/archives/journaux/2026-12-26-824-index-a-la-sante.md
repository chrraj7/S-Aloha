# 2026-12-26 — Santé : l'index de recherche dit ses enregistrements indexés sur attendus

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : un composant « Index de recherche » dans Administration › Santé, groupe « Tâches de fond » : enregistrements
  indexés sur attendus (articles, problèmes et incidents éligibles, RAG-01), « OK » si rien ne manque, « Dégradé »
  sinon, avec le nombre d'enregistrements introuvables et ce qui les reprend (`AdminController.SearchIndexState`,
  `SearchSources.CoverageAsync` : deux comptages par type, sans charger d'identifiant). La définition des
  enregistrements éligibles est partagée avec la reprise au démarrage (`SearchSources.EligibleIds`, appelée aussi par
  `UnindexedAsync`). ADM-20 et RAG-03 le disent.
- **Pourquoi** : issue #824, point 2 du découpage (option A, décision du mainteneur du 2026-12-26). Sur la base de
  mesure, 15 405 incidents sur 62 500 étaient indexés et la recherche répondait normalement : rien ne signalait l'index
  partiel. Les points 1, 3 et 4 sont livrés (#842, #849, #845).
- **Vérifié** : test d'API `SearchTests.ADM_20_la_sante_dit_les_enregistrements_indexes_sur_attendus` (un article
  publié privé de ses passages passe la Santé à « Dégradé », un indexé de moins sur le même nombre d'attendus ; réindexé,
  il est de nouveau compté), rouge sur `main` (composant absent), vert après ; `SearchTests.ADM_20_letat_de_lindex_nomme_ce_qui_manque`
  (messages, singulier et pluriel) ; test d'interface `AdminHealthAudit.test.jsx` (le composant est rangé dans « Tâches
  de fond ») ; `python3 scripts/check-docs.py` sans erreur.
- **Commit** : correction de #824 (point 2).
