# 2026-12-11 — Composants critiques : les applications touchées suivent les périmètres (CAR-14, CAR-08)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `GET /api/configuration-items/critical` nomme chaque application Vitale touchée par un composant
  critique selon les périmètres de l'utilisateur, comme les autres sorties de la résilience (`Resilience.Name`) :
  sa référence et son titre s'il la voit, « CI d'un autre périmètre » sinon. Elle compte toujours dans le calcul :
  le composant reste critique et sa criticité la plus haute reste « Vitale » (CAR-08). Deux applications masquées
  donnent deux entrées, pour que la liste « Touche » garde le bon compte.
- **Pourquoi** : CAR-14 se lit « dans les périmètres de l'utilisateur », et CAR-08 veut un CI d'un autre périmètre
  sans référence, titre ni lien.
- **Test** : `ResilienceTests.CAR_14_une_application_Vitale_d_un_autre_perimetre_figure_sans_etre_nommee`.
- **Documentation** : aucune règle ne change (CAR-08 et CAR-14 décrivent déjà ce comportement).
- **Commit** : CAR-14, périmètres des applications touchées
