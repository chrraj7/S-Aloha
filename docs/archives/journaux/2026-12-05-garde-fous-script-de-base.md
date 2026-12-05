# 2026-12-05 — Garde-fous juge une PR avec le script de sa base ; l'outillage classé sensible

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : les deux jobs de `garde-fous.yml` (contrôle et classe de risque) lancent désormais
  `scripts/garde-fous.py` tel qu'il est sur la **base** de la PR (`git show "$BASE:…"`), et non
  celui de sa tête ; `SENSIBLE` comprend tout l'outillage de vérification (`OUTILLAGE`), si bien
  qu'une modification de `scripts/check-*.py`, `preuve.py`, `recette.py`, `garde-fous.py`,
  `changelog.py` ou de la configuration des tests est classée `risque-sensible`.
- **Pourquoi** : le script de la tête jugeait la PR qui le modifiait. Une branche poussée sur le
  dépôt pouvait faire passer Garde-fous au vert sans l'étiquette `outillage` et se classer
  `risque-doc`. Essai local du 2026-12-05 sur un diff piégé (`main` réécrit pour sortir en 0 et
  afficher `risque-doc`) : avec le script de la tête, code 0 et `risque-doc` ; avec celui de la
  base, « outillage de vérification modifié sans l'étiquette `outillage` », code 1,
  `risque-sensible` ; témoin (une ligne de documentation) : code 0, `risque-doc`.
- **Limite** : Preuve et Hygiène gardent le schéma de `pull_request` (le workflow vient de la
  PR) ; leur modification reste soumise à `outillage` par Garde-fous.
- **Fichiers** : `.github/workflows/garde-fous.yml`, `scripts/garde-fous.py`
- **Documentation** : `docs/reference/architecture.md` (§ Intégration continue)
- **Commit** : Garde-fous, script de la base
