# 2026-12-12 — Dette de style, cinquième passe : accord, périmètre, synthèse, incident

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  1. `AgreementDetail.jsx` (11 styles en ligne), `PerimeterDetail.jsx` (11), `Synthesis.jsx` (8, il en
     reste un : la longueur calculée d'une barre) et `IncidentDetail.jsx` (8) passent à des classes
     aux mêmes valeurs : utilitaires `.gap-below-sm` et `.page-back` ; classes de composant pour les
     revues et le respect mesuré d'un accord (`.sla-measure.is-below`), les actions et affectations
     d'un périmètre, les écarts d'une synthèse et le tableau des déclarations d'un incident ;
  2. `core/coherence.f15.test.js` : plafond abaissé à 230 styles en ligne au total (226 mesurés) ;
     le plafond par fichier reste à 15 (l'actif du sas).
- **Vérification** : captures pleine page dans les deux thèmes sur une pile d'essai avant et après —
  trois accords, le périmètre par défaut, les synthèses de deux évaluations, cinq incidents (dont
  deux majeurs) ; les 22 comparaisons sont identiques au pixel près. Les attributs autres que
  `style` (rôles, libellés, identifiants, gestionnaires) sont comparés avant et après, ici et sur
  les trois passes déjà fusionnées : aucun n'est perdu (un `role="alert"` retiré par erreur
  pendant la passe a été rétabli avant le commit).
- **Mis de côté** : la fiche d'un changement (12), dont la démonstration n'affiche presque aucun
  des éléments concernés (ni conflit, ni CI relié, ni comité), et l'actif du sas (15).
- **Pourquoi** : audit de design du 2026-12-11, lot 8 (A27), suite de #641.
