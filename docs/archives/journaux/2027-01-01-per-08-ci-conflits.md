# 2027-01-01 — Conflits de calendrier : le CI d'un autre périmètre n'est pas décrit (PER-08)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `GET /api/changes/{id}/conflicts`, le champ `conflicts` de `GET /api/changes/schedule` et le refus
  d'autoriser un changement en conflit (CHG-22) rendent le CI d'un autre périmètre comme les CI reliés du calendrier
  (`cis`) : identifiant 0, référence vide, « CI d'un autre périmètre » ; le conflit reste compté. Le refus cite
  « (CI d'un autre périmètre) ». La fiche du changement le nomme ainsi, sans lien ; le calendrier, sans lien déjà,
  reçoit le même texte.
- **Pourquoi** : PER-08 — les conflits masquaient le changement d'un autre périmètre (CHG-22, 2026-12-30), pas le CI.
- **Fichiers** : `ChangesController.cs`, `ChangeDetail.jsx`, les tests.
- **Documentation** : CHG-09 et CHG-22 (`habilitation-des-changements.md`).
- **Vérifié** : `PerimeterHistoryTests.PER_08_CHG_09_CHG_22_un_conflit_ne_decrit_pas_le_CI_d_un_autre_perimetre` —
  deux changements du Siège reliés à un CI de l'Usine sur le même créneau : pour un User du Siège, la route des
  conflits, le calendrier et le refus de CHG-22 comptent le conflit sans la référence ni le titre du CI ; l'Admin les
  lit. Rouge sur `main` (`ciId` rendu), vert avec le changement. `ChangeDetail.test.jsx` : le CI d'un autre périmètre
  est nommé sans lien, celui du périmètre garde le sien.
- **Commit** : conflits de calendrier sans description du CI d'un autre périmètre (PER-08).
