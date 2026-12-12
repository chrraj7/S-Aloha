# 2026-12-12 — Tableau commun : registre commun et console

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : le registre commun (les onze registres) et le tableau des relances de la console
  passent par `DataTable`, enrichi pour eux : `busy` (attribut `aria-busy` et lignes d'attente
  pendant le chargement), `rowHeader` (la cellule qui nomme la ligne, `<th scope="row">`), `wrap`
  qui accepte la classe d'un cadre. Dans la carte d'un téléphone, le titre ouvre la carte ; il ne
  descend sous la première ligne que si la ligne porte une référence ou un statut ; une suite de
  références passe à la ligne au lieu d'être coupée.
- **Console, grand écran** : le motif d'une relance, en-tête de ligne, héritait du style des
  en-têtes de colonne (petites capitales grises sur fond teinté). Il se lit maintenant comme une
  cellule. Défaut antérieur à la migration, corrigé au passage.
- **Pourquoi** : priorité donnée par le mainteneur (« commence par le registre commun et la
  console »), les deux tableaux les plus vus. Sur téléphone, le tableau des relances débordait
  de son cadre.
- **Vérifié** sur le laboratoire à 1 440 et 390 px : quatre registres et la console, aucune
  erreur de page, aucun tableau plus large que son cadre ; registres inchangés à l'écran.
