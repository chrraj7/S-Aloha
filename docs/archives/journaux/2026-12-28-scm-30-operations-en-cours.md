# 2026-12-28 — Continuité : les opérations en cours au poste de pilotage (SCM-30)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : le poste de pilotage de la capacité de reconstruction (Pilotage › Capacité de reconstruction,
  `GET /api/continuity/capacity`) montre les **opérations en cours** de son champ, exercices et activations réelles partis
  et non terminés, du plus ancien départ au plus récent : nature, départ, avancement (étapes faites sur celles du plan),
  services repris sur ceux visés, ceux en risque ou dépassés, et reprise projetée, celle du dernier service visé encore à
  reprendre, calculée comme au tableau de conduite (SCM-25) ; « au plus tôt » quand une étape restante n'a pas de durée.
  Chaque opération mène à sa fiche. Gestionnaires : les opérations de leurs périmètres ; Admin : toutes, ou celles du
  périmètre choisi.
- **Pourquoi** : SCM-30 prévoit les opérations en cours au poste de pilotage ; toutes les étapes du chantier F20 sont
  faites, et cette partie restait marquée 🔜. Restent les preuves, les périmètres exercés en crise, les constats sans suite
  et les suites en retard, et le déclaré de la dernière évaluation NIS 2.
- **Vérifié** : test d'API `ContinuityExercisesTests.SCM_30_le_poste_de_pilotage_montre_les_operations_en_cours_de_ses_perimetres`
  (un exercice parti, un autre seulement Préparé : seul le premier figure, avec son avancement qui suit l'étape faite ;
  l'Admin le voit sur l'ensemble, le gestionnaire d'un autre périmètre non), rouge sur `main` (pas de champ
  `operations`), vert avec le changement ; deux tests d'interface dans `ReconstructionCapacity.test.jsx`. Tests de
  l'interface (685) et construction verts ; `python3 scripts/check-docs.py` sans erreur.
- **Commit** : opérations en cours au poste de pilotage de la capacité de reconstruction (SCM-30).
