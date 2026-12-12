# 2026-12-12 — Fiches : le bouton principal est le premier pas qui avance

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : chaque pratique déclare l'intention de ses étapes qui n'avancent pas
  (`stepIntent` : `arrête` ou `recule`). Sur une fiche, le bouton plein est le premier pas qui
  avance, placé en tête ; les autres sont en contour ; sans pas qui avance, aucun bouton plein.
- **Pourquoi** : audit de design du 2026-12-11 (A12). Le bouton plein était la première étape
  dans l'ordre du cycle : « Retirer » sur un service en service, « Suspendre » sur un projet en
  cours, « Archiver » sur un article publié, « Mettre en attente » avant « Résoudre » sur un
  incident en cours, « Repasser en brouillon » avant « Valider » sur une évaluation.
- **Décision du mainteneur** (issue 591, classement validé le 2026-12-12) : arrêtent — rejeter,
  annuler, abandonner, retirer, mettre hors service, mettre en attente, suspendre, marquer
  expiré, archiver, déclarer non requise, clore un problème nouveau, clôturer un projet en
  cours ; reculent — rouvrir, contester, repasser en brouillon, en proposition, en conception ou
  en planifié, revenir au cadrage. Options écartées : aucun bouton plein nulle part ; l'ordre du
  cycle gardé avec les arrêts en rouge.
- **Ce qui change à l'écran** : incident en cours « Résoudre », incident résolu « Clore »,
  demande satisfaite « Confirmer la clôture », évaluation en cours « Valider » ; plus de bouton
  plein sur un CI ou un service en service, un accord en vigueur, un article publié, un projet
  en cours, une évaluation validée, une amélioration abandonnée, un problème clos.
- **Vérifié** : un test par pratique (25 statuts) sur le graphe servi par l'API.
