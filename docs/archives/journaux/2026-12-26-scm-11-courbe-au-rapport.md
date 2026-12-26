# 2026-12-26 — Continuité : la courbe de rétablissement au rapport d'exercice (SCM-11)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : après une conduite, le rapport d'exercice imprimable (`/continuity/exercises/{id}/report`) porte la
  **courbe de rétablissement** (SCM-25) : la part des services visés repris, pondérée par leur criticité, à T0 puis à
  chaque reprise prononcée, en heures depuis T0 (« T0 + 5,5 h »), avec sa vue en tableau. Elle est lue de
  `GET /api/continuity-exercises/{id}/conduct`, que l'API fige à la fin de l'opération ; aucune route nouvelle. Sans
  reprise prononcée, le rapport le dit ; sans conduite, il n'a ni la courbe ni l'appel. SCM-11 passe à ✅ (les écarts
  de SCM-20, cités comme reliquat, y étaient depuis l'étape 5a) ; comptes du plan d'action et du référentiel mis à
  jour (545 ✅, 3 🔜).
- **Pourquoi** : la courbe était le reliquat de SCM-11 ; un auditeur qui lit le rapport voit ainsi comment le service
  rendu a remonté pendant l'opération, et pas seulement le temps de reprise final de chaque service.
- **Vérifié** : tests d'interface `ExerciseReport.test.jsx` (« SCM-11, SCM-25 : après une conduite, le rapport porte la
  courbe de rétablissement, depuis T0 » ; « conduite sans reprise prononcée, le rapport le dit ; sans conduite, ni
  courbe ni lecture du tableau de conduite »), rouges sur `main` 9bfa5df, verts avec le changement ; tests du module
  (77) verts ; `npx vite build` ; `python3 scripts/check-docs.py` sans erreur.
- **Commit** : SCM-11, courbe de rétablissement au rapport d'exercice.
