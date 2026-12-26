# 2026-12-26 — Recherche : une indexation interrompue reprend au démarrage

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : au démarrage, l'API met en file chaque enregistrement éligible (RAG-01) qui n'a aucun passage dans l'index,
  quand l'index n'est ni vide ni privé de vecteurs (cas où il se reconstruit en entier, comme avant)
  (`IndexWorker.ScheduleAsync`, `SearchSources.UnindexedAsync`). L'incident sans résolution, qui n'est pas éligible, est
  écarté du comptage. RAG-03 le dit (`docs/reference/recherche.md`).
- **Pourquoi** : issue #824, point 1 du découpage (option A, décision du mainteneur du 2026-12-26). Une reconstruction
  initiale interrompue par un redémarrage laissait un index partiel (15 405 incidents indexés sur 62 500 sur la base
  de mesure), que plus rien ne complétait puisqu'il n'était plus vide. Les points 2 (état de l'index dans « Santé de
  la plateforme »), 3 (reconstruction sans vider) et 4 (journal d'EF Core) suivent dans des PR à part.
- **Vérifié** : test d'API `SearchTests.RAG_03_le_demarrage_complete_un_index_partiel_des_enregistrements_sans_passage`
  (un article publié privé de ses passages est remis en file, ni l'index entier ni l'article resté indexé), rouge
  avec la logique de démarrage de `main`, vert après ; suite d'API complète : 629 verts et les 10 échecs connus de
  l'environnement (SSH, SNMP) ; `python3 scripts/check-docs.py` sans erreur.
- **Commit** : correction de #824 (point 1).
