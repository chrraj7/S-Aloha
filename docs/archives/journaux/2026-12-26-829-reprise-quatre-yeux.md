# 2026-12-26 — Continuité : à quatre yeux, l'organisateur lit que la reprise se prononce par un autre

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `GET /api/continuity-exercises/{id}/conduct` dit `exercise.organizerBarredFromRecovery` (le lecteur est
  l'organisateur et le réglage « Reprise d'un service à quatre yeux » est coché) ; la page de conduite
  (`ExerciseConduct.jsx`) remplace alors « Prononcer la reprise » par « À quatre yeux : la reprise se prononce par un
  autre que l'organisateur », « Non repris » restant offert. La règle d'API ne change pas (SCM-14, SCM-27).
- **Pourquoi** : issue #829, point 1. L'organisateur ouvrait le formulaire, saisissait la perte de données et le
  commentaire, et le refus n'arrivait qu'à la validation.
- **Vérifié** : test d'API `ContinuityExercisesTests.SCM_14_SCM_17_SCM_20_quatre_yeux_durees_a_revoir_et_ecarts_mesures`
  (vrai pour l'organisateur, faux pour un autre gestionnaire et une fois le réglage décoché ; rouge sur `main`, champ
  absent) ; test d'interface « #829 : à quatre yeux, l'organisateur lit… » (`ExerciseConduct.test.jsx`, rouge sur
  `main`) ; suite d'API 630 verts et les 10 échecs connus SSH et SNMP de l'environnement ; `npx vitest run` (679
  verts), `npx vite build`, `python3 scripts/check-docs.py` sans erreur.
- **Commit** : correction de #829 (point 1).
