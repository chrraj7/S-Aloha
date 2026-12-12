# 2026-12-12 — Dette de style, huitième passe : actif du sas, fiche d'un changement

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  1. `StagingAsset.jsx` (15 styles en ligne) et `ChangeDetail.jsx` (12, il en reste un : le retrait
     calculé de la vue d'impact) passent à des classes aux mêmes valeurs : utilitaires `.text-xs` et
     `.form-heading.flush-top` ; classes de composant pour le rapprochement, les formulaires et les
     logiciels d'un actif, les conflits et le comité d'un changement ;
  2. `core/coherence.f15.test.js` : plafonds abaissés à 145 styles en ligne au total (142 mesurés) et
     5 par fichier.
- **Vérification** : les deux fiches n'avaient pas de données dans la démonstration ; sur décision du
  mainteneur, des données d'essai ont été chargées sur la pile d'essai (base sauvegardée avant) : cinq
  actifs fictifs dans le sas, des CI reliés à deux changements qui se chevauchent, un changement à
  risque élevé. Captures pleine page dans les deux thèmes avant et après — cinq actifs (dont un en
  conflit et un rapproché), les formulaires « Créer le CI » et « Rapprocher d'un autre CI », quatre
  changements (fiche, conflits, impact, comité) ; les 28 comparaisons sont identiques au pixel près, après une
  correction : la liste des conflits, devenue une liste à classe, perdait le retrait que la feuille de style donne aux
  listes sans classe (`:where(ul, ol):where(:not([class]), .small)`) ; sa classe le reprend ; attributs
  autres que `style` comparés, aucun perdu. Non visibles : logiciels installés d'un actif et
  propositions de la CMDB assistée sur un actif (aucune dans les données d'essai).
- **Pourquoi** : audit de design du 2026-12-11, lot 8 (A27), suite de #644.
