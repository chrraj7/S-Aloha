# 2026-12-01 — Tests : la recherche lexicale relue une fois l'index écrit

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `SearchTests.Seul_le_contenu_valide_est_indexe` attend que la recherche voie
  l'article, puis vérifie `lexical` sur une nouvelle recherche, comme les autres tests du
  fichier.
- **Pourquoi** : la CI de `main` a échoué le 2026-12-01 sur ce test (`lexical` faux, ligne 69),
  pour un commit qui ne touchait que l'interface ; le même test passait sur le commit précédent.
  `HybridSearch.SearchAsync` cherche le lexical avant le vectoriel : quand l'indexation en
  tâche de fond écrit les passages entre les deux requêtes, la première réponse qui voit
  l'article ne le trouve que par le vectoriel. La file d'indexation traite un enregistrement à
  la fois ; chargée par les tests précédents, elle rend ce cas possible en CI.
- **Vérifié** : le mécanisme a été rejoué par un essai jetable (attente de 400 ms entre les deux
  requêtes et de 200 ms avant l'écriture des passages) : le test d'avant échoue à la même ligne,
  le test corrigé passe. Sans l'essai : classe `SearchTests` complète, 12 verts.
- **Fichiers** : `tests/SAloha.Api.Tests/SearchTests.cs`
- **Documentation** : aucune règle ne change ; le code de l'API n'est pas touché
- **Commit** : correction d'un test instable sur `main`
