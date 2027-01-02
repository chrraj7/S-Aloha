# 2027-01-02 — CMDB assistée : le test de l'onglet caché ne dépend plus de l'ordre des effets (#1064)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `AssistedCmdb.onglet.test.jsx` attend que la page ait posé son intervalle de dix secondes avant
  d'avancer l'horloge simulée, et relance ses essais par `setTimeout` (réel) au lieu de `waitFor`.
- **Pourquoi** : #1064 — « Interface (React) » a été rouge sur `main` après e2f6639, qui ne touche aucun fichier de
  l'interface, puis vert à la relance sur le même commit. Le test simule `setInterval` : `waitFor`, qui relance ses
  essais par `setInterval`, n'essayait plus qu'une fois, puis à chaque changement du DOM. Et l'intervalle de la
  page est posé par un effet qui peut passer après l'apparition du texte attendu : l'horloge avançait alors de dix
  secondes avant qu'il existe, aucune lecture ne partait, et l'essai suivant attendait un changement du DOM qui ne
  venait pas (1 appel au lieu de 2, échec après le délai d'une seconde de `waitFor`).
- **Fichiers** : le seul test. La page ne change pas.
- **Vérifié** : en retardant de 20 ms, dans une copie de la page, la pose de l'intervalle, l'ancien test échoue avec
  le message de la CI (« expected "vi.fn()" to be called 2 times, but got 1 times ») ; le nouveau passe. Une page
  qui relirait aussi onglet caché fait toujours échouer le nouveau test (3 appels au lieu de 2).
- **Commit** : correction de #1064.
