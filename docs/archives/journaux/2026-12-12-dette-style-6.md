# 2026-12-12 — Dette de style, sixième passe : demandes, catalogue, projet, plateforme

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  1. `RequestDetail.jsx` (10 styles en ligne), `RequestCatalog.jsx` (9), `Overview.jsx` (7) et
     `PlatformSettings.jsx` (7) passent à des classes aux mêmes valeurs : utilitaires `.heading-tight`,
     `.heading-spaced` et `label.inline-check` (case à cocher et son libellé sur une ligne, motif
     répété dans plusieurs écrans) ; classes de composant pour la requalification, les tâches et la
     satisfaction d'une demande et les tâches d'un modèle du catalogue ;
  2. `core/coherence.f15.test.js` : plafond abaissé à 195 styles en ligne au total (193 mesurés).
- **Vérification** : captures pleine page dans les deux thèmes sur une pile d'essai avant et après —
  trois demandes et leurs tâches, la gestion du catalogue et son formulaire ouvert avec une tâche,
  quatre projets (dont un hybride et un PRINCE2 avec son business case), les réglages de la
  plateforme ; les 22 comparaisons sont identiques au pixel près ; attributs autres que `style` comparés,
  aucun perdu. Non visible faute de données : l'enquête de satisfaction (aucune demande close).
- **Pourquoi** : audit de design du 2026-12-11, lot 8 (A27), suite de #642.
