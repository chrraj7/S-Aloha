# 2026-12-12 — État vide commun

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  1. `core/components/EmptyState.jsx` : titre, explication, action ; `plain` sans cadre de carte ;
  2. registre commun : une liste vide n'est plus une ligne grise dans le tableau. Registre vide :
     son titre (`empty`, chaîne ou `{ title, text }`) et le bouton de création si le rôle le
     permet, la barre ne montrant alors ni second bouton ni ordre ; filtre sans résultat :
     « Rien ne correspond à ces filtres » et « Effacer les filtres » ;
  3. les trois cartes d'état vide écrites à la main (sas, découverte, doublons) passent par le
     composant ;
  4. catalogue de demandes vide : « Gérer le catalogue » pour le gestionnaire (bouton plein, celui
     de l'en-tête masqué), « Faire une demande libre » pour tous ; recherche sans résultat :
     un état vide avec la demande libre ;
  5. modèles de changement standard et actions correctives d'un problème : un état vide qui
     explique et porte le seul bouton de création ;
  6. déclarations réglementaires : l'état vide dit qu'une déclaration se crée depuis l'incident.
- **Pourquoi** : audit de design du 2026-12-11, lot 5 (A16), reliquat : l'état vide avait trois
  formes (carte, ligne de tableau, phrase nue) et deux d'entre elles ne menaient nulle part.
- **Non changé** : les tableaux secondaires des fiches et des réglages gardent leur ligne
  « Aucun… » ; l'API.
