# 2027-01-01 — Doublons : liens et commentaires comptés pour toutes les paires à la fois (#1013)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `GET /api/admin/duplicates` compte les liens (de et vers) et les commentaires de tous les côtés des
  paires par pratique présente, en trois requêtes groupées (`GroupBy`), au lieu de deux `COUNT(*)` par côté. Un lien
  d'un côté vers lui-même reste compté une fois, comme avec le filtre « de ou vers » d'avant.
- **Pourquoi** : #1013 — avec 200 paires, l'ouverture d'Administration › Doublons envoyait jusqu'à 800 requêtes
  `COUNT(*)` l'une après l'autre.
- **Fichiers** : `AdminController.cs` ; un test, et le compteur de commandes SQL de `ResilienceTests` rendu
  accessible aux autres classes de tests.
- **Documentation** : `administration.md`, cellule de statut d'ADM-40.
- **Vérifié** : `AdminDuplicatesTests.ADM_40_les_liens_et_commentaires_des_paires_se_comptent_en_quelques_requetes`
  — les nombres de liens (dans chaque sens et entre les deux côtés) et de commentaires restent justes, et dix paires
  de plus ne font pas dix requêtes de plus. Rouge sur `main` 5f87b9b (11 commandes SQL avant, 51 avec dix paires de
  plus), vert avec le changement. Les autres tests des doublons, verts sans changement.
- **Commit** : correction de #1013.
