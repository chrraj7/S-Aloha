# 2026-12-30 — Continuité : le déclaré NIS 2 affiché au poste de pilotage (SCM-30)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : le poste de pilotage de la capacité de reconstruction (Pilotage › Capacité de reconstruction) montre, après
  l'organisation, une carte « Déclaré » : une ligne par périmètre du champ, sa dernière évaluation NIS 2 validée vers sa
  fiche, avec sa date de validation, ou « Aucune évaluation validée », et le score de chacune des thématiques
  « Continuité et reprise d'activité », « Gestion de crise » et « Exercices, tests et entraînements », avec ses exigences
  notées sur celles de la thématique ; « non noté » sans réponse notée, « sans exigence » quand la thématique n'en a pas.
  Les scores sont ceux que l'API rend depuis le 2026-12-29 (`declared` de `GET /api/continuity/capacity`).
- **Pourquoi** : dernier élément de SCM-30, « à côté du calculé, le déclaré » ; l'API a été livrée à part pour tenir
  dans dix fichiers. SCM-30 est faite.
- **Fichiers** : `ReconstructionCapacity.jsx`, son test.
- **Documentation** : SCM-30, le lien Continuité → Évaluation NIS 2 et la route du poste de pilotage (dont `preparation`
  et `offlineKit`, servis et non encore décrits) dans la référence de la pratique ; le lien réciproque dans la conformité
  NIS 2 ; `frontend.md` ; le compte des règles (`processus/readme.md`) ; le plan d'action (étape 1 de F20, état des règles).
- **Vérifié** : deux tests d'interface dans `ReconstructionCapacity.test.jsx` (deux périmètres, l'un évalué, un score non
  noté, l'autre sans évaluation validée ; un champ sans aucune évaluation validée), rouges avec la page de `main`, verts
  avec le changement.
- **Commit** : déclaré de la dernière évaluation NIS 2 validée au poste de pilotage, côté page (SCM-30).
