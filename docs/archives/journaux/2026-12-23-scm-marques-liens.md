# 2026-12-23 — Continuité des services : neuf marques « à venir » de liens devenues fausses

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : dans les tableaux des liens avec les autres pratiques (§ 7), les liens de la continuité des services
  servis depuis les étapes 2 à 6 du chantier F20 sont marqués ✅ (2026-12-21) au lieu de 🔜 : Exercice → Service,
  Exercice → CI, Incident majeur → Activation réelle, Exercice → Amélioration, Exercice → Problème, Changement
  (référence de la continuité) ; Incident majeur → Activation réelle (incidents) ; Article → Préparation
  (connaissances) ; Service → Continuité (niveaux de service) ; Changement → Service (changements). Dans la
  référence NIS 2, le lien Continuité → Évaluation est ✅ pour l'état de la capacité dans la preuve de la
  résilience et reste 🔜 pour les scores affichés au poste de pilotage, comme dans la référence de la continuité.
- **Pourquoi** : chaque règle citée par ces liens est ✅ dans sa référence (SCM-03, SCM-06, SCM-07, SCM-12,
  SCM-14, SCM-16, SCM-17, SCM-20, SCM-21, SCM-24, SCM-34, SCM-37, SCM-41, CSI-10, KB-17, INC-12, CHG-16, CAR-15,
  CAR-17), et le lien lui-même est servi : `POST /api/incidents/{id}/activation` (ouvert depuis
  `IncidentDetail.jsx`), `POST …/findings/{findingId}/improvement` (source « Exercice »), les écarts et la dernière
  épreuve sur la fiche du service (`ServiceProof.jsx` dans `ServiceDetail.jsx`), les durées à revoir sur la fiche
  de reconstruction du CI (`Reconstruction.jsx`), `GET /api/services/{id}/continuity-proof` et
  `POST …/proof-confirmation`, `GET /api/continuity/preparation`. SCM-30 reste 🔜 en partie (scores déclarés).
- **Vérifié** : `grep` des routes et des composants ci-dessus dans `backend/` et `frontend/src/` ; l'édition
  anglaise ne porte pas ces références ; `python3 scripts/check-docs.py` sans erreur. Aucun code touché.
- **Commit** : marques fausses des liens de la continuité des services, F20 (plan d'action, point 3).
