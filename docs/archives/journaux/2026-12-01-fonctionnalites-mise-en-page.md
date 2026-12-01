# 2026-12-01 — Fonctionnalités optionnelles : tableau des états et cases de réglage (F15)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : sur Administration › Fonctionnalités optionnelles, le tableau des états n'est plus
  enveloppé d'une carte et laisse 16 px avant la carte du modèle de langage ; les cases à cocher
  des réglages du tri assisté (« Suggestions proposées ») et de la CMDB assistée (« Tâches
  proposées aux gestionnaires ») sont sur une ligne, chacune à côté de son libellé, sans le
  cadre du navigateur autour du groupe.
- **Pourquoi** : signalé par le mainteneur sur l'environnement d'essai. Le tableau de l'étape 5c
  (constat 79) portait son cadre dans une carte de 20 px de marge : un cadre dans un cadre,
  collé à la carte suivante. Les libellés des cases, sans la classe `check`, prenaient le style
  d'un libellé de champ (bloc) et la case celui d'un champ (pleine largeur) : chaque case
  s'affichait au milieu de la carte, au-dessus de son texte.
- **Preuve** : `OptionalFeatures.f15.test.jsx` (tableau hors d'une carte),
  `AssistedCmdbSettings.test.jsx` et `TriageSettings.test.jsx` (cases dans un libellé `.check`),
  rouges sans la correction. Rendu vérifié dans Chromium sur la page de l'environnement d'essai,
  avec la feuille et le balisage corrigés. Suite Vitest complète (366) et construction vertes.
- **Fichiers** : `frontend/src/core/pages/admin/OptionalFeatures.jsx`, `AssistedCmdbSettings.jsx`,
  `TriageSettings.jsx` et leurs tests, `frontend/src/styles.css`
- **Documentation** : `docs/reference/frontend.md` (§ Navigation cible, Administration)
- **Commit** : correction de l'étape 5c de F15
