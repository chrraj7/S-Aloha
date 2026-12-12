# 2026-12-12 — Dette de style, deuxième passe : fiche d'un problème, découverte du réseau

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  1. `ProblemDetail.jsx` (24 styles en ligne, plus un style calculé) et `DiscoverySettings.jsx` (21) passent à des classes
     aux mêmes valeurs : utilitaires communs en fin de `styles.css` (`.secondary`, `.push-right`,
     `.gap-above`, `.gap-below`, `.card-hint`, `.tab-intro`, `.field-date`, `.text-danger`) et
     classes de composant (analyses et actions correctives d'un problème ; tâches, fins de
     support, agents et constructeurs de la découverte) ; l'échéance en retard d'une action passe
     par `.action-due.is-late` ; un `style` qui répétait `.setup-form` est retiré ;
  2. `core/coherence.f15.test.js` : plafonds abaissés à 335 styles en ligne au total (333
     mesurés) et 21 par fichier.
- **Vérification** : captures pleine page des deux pages, dans les deux thèmes, sur une pile
  d'essai construite avant puis après (8 vues chacune : onglets, formulaires ouverts, états
  vides) ; identiques au pixel près, à un pixel près sur une vue dont deux séries « avant »
  diffèrent déjà de ce pixel.
- **Pourquoi** : audit de design du 2026-12-11, lot 8 (A27), passes après la première (#629).
- **Reste** : fiche d’un CI (21) et référentiel NIS 2 (20), questionnaire (17), actif du sas
  (15), puis les autres ; tailles en pixels de `styles.css`.
