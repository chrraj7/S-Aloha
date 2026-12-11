# 2026-12-11 — Sur téléphone, une carte par ligne

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : sous 640 px, un tableau qui porte la classe `cards` montre chaque ligne en carte.
  Première application : le registre commun (incidents, demandes, problèmes, changements, CI,
  services, accords, articles, améliorations, projets, évaluations), les actions correctives et
  la file des propositions de la CMDB assistée. Dans un registre : référence et statut en tête,
  titre, puis les colonnes de la pratique par deux, chacune sous son nom. Rien ne change
  au-dessus de 640 px.
- **Pourquoi** : audit de design du jour. À 390 px, un tableau faisait 412 à 872 px de large
  pour 356 : trois colonnes visibles, le statut, l'échéance ou les boutons « Appliquer » et
  « Rejeter » hors de l'écran, sans que rien l'annonce.
- **Décision du mainteneur** : la carte par ligne, plutôt que le défilement gardé avec une
  colonne figée.
- **Choix** : des attributs sur les cellules (`data-label`, `data-cell`) et une règle CSS,
  plutôt qu'un second rendu : le tableau reste le même au-dessus de 640 px, et le motif s'étend
  tableau par tableau.
- **Vérifié** sur le laboratoire à 390 px, sur treize pages : aucun tableau ni page plus large
  que l'écran, aucun lien ni bouton hors écran ; à 1 440 px, tableaux inchangés.
- **Reste** : les autres tableaux (inventaire, calendrier, journal d'audit, onglets des fiches,
  réglages) défilent encore de côté sur téléphone ; à 1 024 px, la priorité des colonnes des
  registres reste à faire.
