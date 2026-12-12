# 2026-12-12 — L'application mobile traite les incidents

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : [S-Aloha Mobile](https://github.com/chrraj7/S-Aloha-mobile) atteint le jalon « Mobile MVP » de sa
  feuille de route, hors essais sur appareil (S-Aloha Mobile#16 et #17). L'accueil devient le registre des
  incidents : recherche par référence ou titre, vues (tous, les miens, majeurs, SLA en risque), filtre de
  statut, appliqués par l'API, une page de 20 à la fois. La fiche montre l'état et le SLA, l'affectation, la
  classification, les heures, la résolution et les commentaires, et propose ce que le graphe des statuts de
  l'API permet : prendre en charge, démarrer, mettre en attente avec son motif, reprendre, résoudre avec la
  résolution et son code, rouvrir avec un motif, clore ; l'ajout d'un commentaire, public ou note de travail.
  L'API n'ayant pas de modification partielle, la fiche est relue juste avant l'écriture et tous les autres
  champs sont renvoyés tels quels. Les heures s'affichent au fuseau de l'organisation, suivies du décalage
  quand l'appareil est ailleurs (ORG-11, ORG-13).
- **Défauts corrigés au passage** dans le client : appels sans délai d'attente, réponse non JSON signalée
  comme une erreur de syntaxe, erreurs 403 et 404 sans message lisible, registre entier téléchargé pour vingt
  lignes, écran de connexion non défilable, connexion envoyée avec un identifiant vide.
- **Vérifié** : contrôles du dépôt mobile verts (types, 35 tests unitaires, dépendances, export) ; client
  exécuté par Node.js contre la pile de démonstration de `main` et, pour la lecture, contre les images
  publiées de la v1.1.1, avec les trois comptes de démonstration ; une modification sans changement de chaque
  incident ouvert ne déplace que la date de mise à jour ; écrans déroulés dans un navigateur sans écran en
  390 × 844. Les écrans n'ont pas été lancés sur un appareil.
- **Suite, le même jour** (S-Aloha Mobile#18 et #19) : déclaration d'un incident (titre, description, impact,
  urgence, marque sécurité, et les services, catégories, canal et périmètre proposés par l'organisation) ;
  affectation à une personne ou à un groupe trouvés dans l'annuaire, le passage à un autre groupe exigeant son
  motif (INC-17) ; modification des champs d'un incident ouvert, où seuls les champs changés sont écrits sur
  la fiche relue juste avant. Éprouvé sur le laboratoire (`main` du 2026-12-09) par le client et par les
  écrans, avec des incidents d'essai supprimés ensuite.
- **Reste** : essais sur iOS et Android ; demandes, problèmes et changements ; notifications push, mode hors
  ligne, publication dans les magasins.
- **Documentation** : `docs/plan-action.md` (état, actions en attente, feuille de route), `docs/reference/produit.md`,
  `README.md`
- **Commit** : L'application mobile traite les incidents
