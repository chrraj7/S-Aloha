# 2026-12-11 — Barres d'onglets à la ligne, en-tête de fiche sur téléphone

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  1. toute barre d'onglets (`.tabs`) passe à la ligne au lieu de défiler en largeur ; le bord
     estompé et le recentrage posés le jour même pour le reporting n'ont plus d'objet et sont
     retirés de `Tabs.jsx` ;
  2. le nom lu d'un onglet de fiche sépare le libellé de son compte (« Liens 6 », plus
     « Liens6 ») ;
  3. les mentions de l'en-tête d'une fiche (`.meta-item`) ne sont insécables qu'au-dessus de
     640 px.
- **Pourquoi** : audit de design du jour. À 1 024 px, huit barres d'onglets dépassaient de leur
  place (fiche de projet 922 px pour 664 visibles, service 896, problème 872 à 893, découverte
  du réseau 865…) et « Historique » ou « Pièces jointes » sortaient de l'écran ; sur téléphone,
  toutes les fiches. L'anneau de focus d'un onglet était rogné par le cadre qui défilait. Sur
  téléphone, la fiche d'un changement faisait 541 px de large pour 390 : une mention
  d'autorisation insécable poussait toute la page.
- **Choix** : passage à la ligne, comme pour le reporting, plutôt qu'un regroupement des onglets
  communs sous un bouton (un clic de plus, motif d'accessibilité à étendre).
- **Hors de ce changement** : les colonnes de la console, les cadres de tableaux et le menu
  « Plus » sur écran étroit sont traités à part, le même jour.
