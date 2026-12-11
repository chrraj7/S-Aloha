# 2026-12-11 — Registres : le formulaire de création ne reste plus ouvert

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : dans le registre commun, le formulaire de création suit l'adresse. Ouvert par
  `?nouveau=1`, il se referme quand l'adresse ne le demande plus ; « Fermer » retire la demande
  de l'adresse. Un filtre posé pendant la saisie garde le formulaire ouvert.
- **Pourquoi** : signalé par le mainteneur (« le formulaire "Déclarer un incident" s'affiche
  toujours devant toutes les fiches »). Le formulaire, haut de 750 px (plus de 1 000 sur
  téléphone), s'ouvre au-dessus de la liste ; une fois ouvert par « + Nouveau » ou par le menu,
  il restait ouvert au retour au registre par le menu, et « Fermer » laissait `?nouveau=1` dans
  l'adresse : il revenait au rechargement et au retour d'une fiche. Tous les registres étaient
  touchés.
- **Vérifié** sur le laboratoire : menu › Registre, « Fermer » puis rechargement, « Fermer »
  puis fiche et retour : le formulaire reste fermé.
- **Non changé** : la place du formulaire, au-dessus de la liste.
