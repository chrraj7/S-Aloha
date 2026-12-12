# 2026-12-11 — Accessibilité de la coque : focus des boîtes, titre d'onglet, barre mobile

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  1. **piège de focus** commun (`core/useFocusTrap.js`) pour les boîtes de confirmation, de
     suppression, d'étape et de changement de périmètre, la palette « Aller à » et le tiroir de
     navigation ;
  2. **titre de l'onglet du navigateur** : le titre de la page ouverte, lu dans son `h1`, devant
     le nom de l'organisation ; « Ma console » pour la console, dont le titre est une salutation ;
  3. le menu **« ⋯ Plus »** d'une fiche se ferme par Échap (le focus revient à son bouton) ou
     par un clic ailleurs ;
  4. **barre mobile** : boutons de 44 × 44 px, icônes inchangées ;
  5. `prefers-reduced-motion` : animations et transitions coupées.
- **Pourquoi** : audit de design du jour. Boîte d'étape ouverte, vingt tabulations : le focus
  était hors de la boîte 19 fois sur 20, alors qu'elle s'annonce modale. L'onglet du navigateur
  s'appelait « S-Aloha » sur toutes les pages : plusieurs fiches ouvertes ne se distinguaient
  pas, ni dans l'historique. Le menu qui porte « Supprimer… » restait ouvert par-dessus la
  fiche. Les boutons de la barre mobile faisaient 15 à 18 px, la déconnexion collée à la cloche.
- **Choix** : un crochet de piège de focus plutôt que l'élément `<dialog>` (les boîtes gardent
  leur structure et leurs tests) ; le titre lu dans le `h1` par la coque plutôt qu'un appel dans
  chaque page (une cinquantaine), ce qui couvre aussi les pages à venir.
- **Vérifié** sur le laboratoire, sans rien y écrire : boîte d'étape, 20 tabulations sur 20 dans
  la boîte ; tiroir, 40 sur 40 ; menu « Plus » fermé après Échap et après un clic ailleurs ;
  quatre boutons de 44 × 44 px à 390 px, sans débordement ; titres d'onglet de six pages.
