# 2026-12-01 — Fiche : les informations se masquent sur les autres onglets (F15)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : règle de base `[hidden] { display: none !important; }` dans `styles.css`. Sur une
  fiche qui a une colonne de contexte (cas similaires d'un problème, suggestions du tri d'un
  incident…), les blocs de l'onglet Informations se masquent de nouveau quand un autre onglet
  est ouvert.
- **Pourquoi** : vu sur l'environnement d'essai en refaisant les captures (#455). Depuis la
  fiche cible (étape 6), l'onglet Informations reste monté et se masque par l'attribut
  `hidden`, mais la grille `.record-layout.has-aside { display: grid }` l'emportait sur lui :
  « Analyse de cause racine » ou « Actions correctives » d'un problème affichaient d'abord
  la description, la classification et les cas similaires, et l'onglet demandé en dessous.
- **Preuve** : `RecordDetail.cible.test.jsx` (constat 50 : informations masquées sur un autre
  onglet, et règle présente dans la feuille), rouge sans la règle. jsdom masque tout élément
  `hidden` quel que soit le CSS (`grid` puis `none` sur un essai jetable) : le défaut se
  vérifie dans Chromium, où le même bloc `hidden` rendait `grid` avec la feuille de `main` et
  `none` avec la règle. Suite Vitest complète (367) et construction vertes.
- **Fichiers** : `frontend/src/styles.css`,
  `frontend/src/core/components/RecordDetail.cible.test.jsx`
- **Documentation** : `docs/reference/frontend.md` (§ Fiche cible, saisie qui survit)
- **Commit** : correction de l'étape 6 de F15
