# 2026-12-12 — Valeurs et états vides justes

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  1. `numberFr` dans `core/fields.js` ; les champs `number` d'une fiche et les durées des mesures
     passent par lui ;
  2. une case à cocher décochée s'affiche « <question> : non » ;
  3. le registre commun distingue le registre vide du filtre sans résultat (« Rien ne correspond
     à ces filtres », bouton « Effacer les filtres ») ;
  4. `Loading` sur Santé, Utilisateurs, Doublons et Fonctionnalités optionnelles ;
  5. statuts en badge : liens d'une fiche, déclarations d'un incident, modèles de changement
     standard, périmètres, criticités de la résilience (même ton que l'inventaire) ;
  6. résilience : ce qui manque à une fiche de reconstruction en mots courts (« Durée »,
     « Procédure », « Test »), le détail au survol et pour les lecteurs d'écran ;
  7. projet : « Motif d'abandon » seulement pour un projet abandonné, et à l'étape « Abandonner » ;
  8. recherche : « mêmes mots », « même sujet », « mêmes mots, même sujet » au lieu de « mots et
     sens ».
- **Pourquoi** : audit de design du 2026-12-11, lot 5 (A15, A16, A17, A18, A35, A42, A47). Une
  fiche de projet écrivait « Budget 250000 » sous un en-tête « 250 000 » ; « Gravité : Non » ne
  disait pas la question ; une recherche sans résultat répondait « Aucun incident enregistré »
  dans un registre de 41 incidents.
- **Vérifié** sur le laboratoire : budget « 90 000 », durées « 29,0 s » et « 8,7 s », « Incident de
  sécurité (cyber) : non », recherche sans résultat puis « Effacer les filtres » (25 lignes
  reviennent), résilience et périmètres en badges ; aucune erreur de page.
- **Non fait** : un composant d'état vide commun à toutes les listes (titre, explication,
  action) ; seul le registre commun est traité ici.
