# 2026-12-01 — F15 : deux corrections vues aux captures (onglets de la fiche, aide à la saisie)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** (1) : règle de base `[hidden] { display: none !important; }` dans `styles.css`. Sur une
  fiche qui a une colonne de contexte (cas similaires d'un problème, suggestions du tri d'un
  incident…), les blocs de l'onglet Informations se masquent de nouveau quand un autre onglet
  est ouvert.
- **Quoi** (2) : dans la déclaration d'un incident en deux colonnes (étape 3c), les suggestions
  du tri (catégorie, service, impact) passent en tête de la colonne « Aide à la saisie », avant
  les cas similaires.
- **Pourquoi** (1) : vu sur l'environnement d'essai en refaisant les captures (#455). Depuis la
  fiche cible (étape 6), l'onglet Informations reste monté et se masque par l'attribut
  `hidden`, mais la grille `.record-layout.has-aside { display: grid }` l'emportait sur lui :
  « Analyse de cause racine » ou « Actions correctives » d'un problème affichaient d'abord
  la description, la classification et les cas similaires, et l'onglet demandé en dessous.
- **Pourquoi** (2) : vu sur la même capture du tri assisté à la saisie : trois cas similaires
  et leur résolution repoussaient les suggestions à 1 400 px du haut de la page, loin des
  champs qu'elles remplissent, contre l'intention du constat 51.
- **Preuve** : `RecordDetail.cible.test.jsx` (constat 50 : informations masquées sur un autre
  onglet, et règle présente dans la feuille), rouge sans la règle. jsdom masque tout élément
  `hidden` quel que soit le CSS (`grid` puis `none` sur un essai jetable) : le défaut se
  vérifie dans Chromium, où le même bloc `hidden` rendait `grid` avec la feuille de `main` et
  `none` avec la règle. `RecordList.f15.test.jsx` (constats 16, 51) : ordre de la colonne
  d'aide, rouge avant le changement. Suite Vitest complète (367) et construction vertes.
- **Fichiers** : `frontend/src/styles.css`, `frontend/src/core/components/RecordList.jsx`,
  `RecordDetail.cible.test.jsx`, `RecordList.f15.test.jsx`
- **Documentation** : `docs/reference/frontend.md` (§ Routes, registre commun ; § Navigation cible, saisie protégée)
- **Commit** : corrections des étapes 3c et 6 de F15
