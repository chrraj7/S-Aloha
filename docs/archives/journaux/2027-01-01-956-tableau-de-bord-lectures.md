# 2027-01-01 — Tableau de bord : les incidents lus une fois, filtrés par la base (#956)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `DashboardController.Incidents` prend le filtre de l'onglet et le passe à la base, puis ne ramène que
  les colonnes que lisent les indicateurs (référence, titre, statut, priorité, majeur, responsable, catégorie,
  service, dates, prise en charge, résolution au premier contact, réouvertures) : jamais la description, la
  résolution ni les motifs. La synthèse lit les incidents ouverts, créés ou résolus sur la période ; l'onglet
  Incidents, en plus, ceux pris en charge sur la période ; l'onglet Conformité, les résolus de la période, une seule
  fois pour le respect des SLA (REP-41) et les incidents résolus avec un article (KB-32), au lieu de deux lectures de
  toute la table. Le délai de qualification (DRG-21) ne lit plus que l'identifiant et la date de qualification. Le
  filtre de service (#938) reste appliqué après la lecture, sur le nom courant du service.
- **Pourquoi** : #956 — chaque ouverture chargeait tous les incidents (94 742 lignes lues pour 3 Ko rendus sur
  50 048 incidents) ; dix ouvertures simultanées faisaient passer l'API de 1,1 à 3,8 Go, et jusqu'à
  `OutOfMemoryException` sous une limite de 1 Go.
- **Fichiers** : `DashboardController.cs`, un test.
- **Documentation** : `reporting.md` § 11. Reste de #956 : la mémoire à prévoir dans `exploitation.md`, à mesurer
  sur le volume de la revue de performance, non reproduit ici.
- **Vérifié** : `DashboardReadsTests` — pour la synthèse, l'onglet Incidents et l'onglet Conformité, une seule
  lecture de la liste des incidents, sans `Description`, `Resolution` ni motif, filtrée dans la base sur la période.
  Rouge sur `main` 7078f42 (colonnes de texte lues ; trois lectures pour la Conformité), vert avec le changement.
  Les indicateurs : `DashboardTests` et les tests du reporting et des SLA, verts sans changement.
- **Commit** : correction de #956.
