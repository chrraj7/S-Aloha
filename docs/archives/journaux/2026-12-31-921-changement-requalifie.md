# 2026-12-31 — Demandes : le changement requalifié a pour demandeur l'auteur de la demande (REQ-12)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : le changement créé par la requalification d'une demande (REQ-12) prend pour créateur, donc pour
  demandeur (CHG-21), l'auteur de la demande (`CreatedBy`, `CreatedByDisplayName`) ; sa description dit
  « Requalifié depuis REQ-… par <qui requalifie> : <motif> ».
- **Pourquoi** : décision du mainteneur du 2026-12-30, option A de #921. Le créateur était celui qui requalifie :
  requalifiée par un gestionnaire, la personne qui portait le besoin n'apprenait ni l'autorisation ni le rejet ni
  son motif (CHG-17, CHG-24), et ce gestionnaire ne pouvait plus autoriser le changement (CHG-21). Pendant de #766
  pour l'incident.
- **Fichiers** : `backend/Modules/ServiceRequestManagement/Controllers/ServiceRequestsController.cs`,
  `tests/Tafarina.Api.Tests/RequestContestTests.cs`.
- **Documentation** : `docs/reference/processus/gestion-des-demandes.md` (REQ-12 et son scénario).
- **Vérifié** : `REQ_12_le_changement_requalifie_a_pour_demandeur_l_auteur_de_la_demande` échoue sur `main` (créateur
  `req12c.chefa`) et passe avec la correction : notifications « Changement autorisé » et « Changement rejeté » à
  l'auteur, motif du rejet lu par lui, autorisation par le gestionnaire qui a requalifié, refus (400) pour un
  gestionnaire auteur de la demande requalifiée par un autre.
- **Reste** : rien ; les changements déjà requalifiés gardent leur créateur (aucune migration de données).
- **Commit** : correction de #921, demandeur du changement requalifié (REQ-12).
