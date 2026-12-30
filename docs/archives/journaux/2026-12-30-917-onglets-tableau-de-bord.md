# 2026-12-30 — Tableau de bord : le nom lu d'un onglet à pastille sépare le libellé du compte (#917)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : dans la barre d'onglets du tableau de bord (`Reporting.jsx`), une espace sépare désormais le libellé de la
  pastille d'alertes : un lecteur d'écran annonce « Incidents 3 alerte(s) », et non « Incidents3 alerte(s) ». Les
  onglets à libellé court (« Conformité ») sont couverts de même : « Conformité & métriques 1 alerte(s) ».
- **Pourquoi** : un élément en ligne n'ajoute aucun blanc au calcul du nom accessible ; c'est le défaut que #580 avait
  corrigé pour les onglets d'une fiche (`RecordDetail.jsx`), resté dans le tableau de bord.
- **Fichiers** : `Reporting.jsx`, son test.
- **Documentation** : `frontend.md` (onglets, nom lu du compte).
- **Vérifié** : test d'interface `Reporting.test.jsx`, « le nom lu d'un onglet à pastille sépare le libellé du compte,
  libellé court compris » (onglets cherchés par leur nom accessible), rouge sur `main`, vert avec la correction ; le
  test de la synthèse, qui relevait le texte des onglets sans espace (« Incidents3 »), suit la correction.
- **Commit** : correction de #917.
