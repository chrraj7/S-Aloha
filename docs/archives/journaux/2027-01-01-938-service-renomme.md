# 2027-01-01 — Tableau de bord : un service renommé garde ses statistiques en une ligne (REP-14, REP-41)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : les incidents du tableau de bord se rangent sous le nom **courant** de leur service du catalogue
  (`ServiceId`), et non plus sous le libellé recopié dans l'incident : répartition « par service » de l'onglet
  Incidents, respect des SLA par service de l'onglet Conformité, incidents à suivre, et filtre par service des
  onglets qui lisent les incidents. Le libellé recopié ne sert qu'aux incidents hors catalogue.
- **Pourquoi** : renommé, un service comptait deux lignes (ancien et nouveau nom), et le filtre sur le nouveau nom
  perdait les incidents d'avant (#938).
- **Fichiers** : `DashboardController.cs`, `DashboardTests.cs`.
- **Documentation** : REP-14 et REP-41 (cellules de statut) de la référence du reporting.
- **Vérifié** : `REP_14_un_service_renomme_garde_ses_incidents_sous_son_nom_courant`, rouge sur `main` (une ligne
  de 1 incident au lieu de 2 sous le nouveau nom), vert ensuite.
- **Reste** : les problèmes et les demandes du tableau de bord se filtrent et se groupent encore par leur libellé
  recopié ; hors du constat de #938, à suivre à part.
- **Commit** : correction de #938.
