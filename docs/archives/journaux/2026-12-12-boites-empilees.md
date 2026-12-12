# 2026-12-12 — Deux boîtes empilées : le clavier et Échap à celle du dessus

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `useFocusTrap` tient la liste des boîtes ouvertes ; seul le piège de la dernière
  ouverte agit. `closesBox(e, ref)` dit si un appui sur Échap ferme une boîte : elle doit être
  celle du dessus, et la touche ne doit pas avoir déjà servi. Les boîtes de confirmation, de
  suppression et d'étape passent par lui.
- **Pourquoi** : cas signalé à la vérification de la PR des pièges de focus (deux pièges actifs
  se disputeraient le clavier). En le rejouant sur le laboratoire, un second défaut du même cas
  est apparu : Échap fermait à la fois la palette et la boîte d'étape qu'elle couvrait.
- **Vérifié** sur le laboratoire, palette ouverte par Ctrl K sur une boîte d'étape : 20
  tabulations sur 20 dans la palette ; Échap ferme la palette et laisse la boîte d'étape ; 20
  tabulations sur 20 dans la boîte d'étape ensuite.
