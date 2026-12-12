# 2026-12-12 — Dette de style, septième passe : CMDB assistée, carte, modèle de langage, recherche

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  1. `AssistedCmdb.jsx` (7 styles en ligne), `CmdbMapPanel.jsx` (6), `LanguageModelSettings.jsx` (6) et
     `KnowledgeSearch.jsx` (6) passent à des classes aux mêmes valeurs : utilitaire `.auto-width` (case
     à cocher d'une colonne « Choisir ») et `label.inline-check` repris ; classes de composant pour la
     convention de nommage, les outils et la légende de la carte, l'usage du modèle et « Chercher
     d'abord » ; `Notice` reçoit sa marge par `className` ;
  2. `core/coherence.f15.test.js` : plafond abaissé à 170 styles en ligne au total (168 mesurés).
- **Vérification** : captures pleine page dans les deux thèmes sur une pile d'essai avant et après —
  CMDB assistée (avec le lancement d'une analyse ouvert), convention de nommage, cartographie (carte
  entière, carte d'un CI, vue tableau, carte d'un service), fonctionnalités optionnelles et réglages du
  modèle, base de connaissances avant et après une recherche « Chercher d'abord » ; les 20
  comparaisons sont identiques au pixel près ; attributs autres que `style` comparés, aucun perdu. Non visibles faute de
  données : la liste des écarts de continuité d'une carte, la table d'usage du modèle si vide.
- **Pourquoi** : audit de design du 2026-12-11, lot 8 (A27), suite de #643.
