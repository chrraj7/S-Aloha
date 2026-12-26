# 2026-12-26 — Recherche : la reconstruction de l'index ne le vide plus (RAG-08, #824 point 3)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : la reconstruction de l'index de recherche (Administration › Index de recherche, `POST /api/search/reindex`,
  et la reconstruction du démarrage) se fait **en place** : chaque article, problème ou incident candidat est réindexé à
  son tour, ses anciens passages remplacés dans le même enregistrement en base, puis les passages dont la source n'est
  plus candidate (enregistrement supprimé, sorti de ses statuts) sont retirés. Référence (`recherche.md` RAG-08 et § API,
  `exploitation.md` § Recherche) mise à jour.
- **Pourquoi** : la reconstruction vidait l'index avant de le refaire. Pendant toute sa durée, des minutes sur une
  grande base, la recherche et les cas similaires ne trouvaient qu'une partie des enregistrements (#824, option A du
  dossier de décision, retenue par le mainteneur).
- **Vérifié** : test d'API
  `SearchTests.RAG_08_la_reconstruction_garde_l_index_lisible_et_retire_les_passages_orphelins` (à chaque autre
  enregistrement réindexé, l'article surveillé a encore ses passages ; un passage orphelin est retiré à la fin ;
  l'article reste trouvable) : rouge sur `main` 9bfa5df, vert avec la correction. `python3 scripts/check-docs.py` sans
  erreur.
- **Commit** : correction de #824, point 3.
