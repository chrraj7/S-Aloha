# 2026-12-12 — Registres : le formulaire de création prend la place de la liste

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : dans le registre commun, le formulaire de création ne s'ouvre plus au-dessus de la
  liste : pendant la saisie, il la remplace, avec ses filtres ; « ← Retour au registre » rend la
  liste et retire `?nouveau=1` de l'adresse. Le bouton « Fermer » de la barre de filtres
  disparaît. Adresses et liens de création inchangés.
- **Pourquoi** : décision du mainteneur du 2026-12-12, après son signalement de la veille (« le
  formulaire "Déclarer un incident" s'affiche toujours devant toutes les fiches »). Le
  formulaire fait 750 px de haut, plus de 1 000 sur téléphone : la liste disparaissait dessous.
- **Options écartées** : le laisser au-dessus de la liste ; un panneau latéral (trop étroit pour
  douze champs, impossible sur téléphone) ; une page à part (une route par registre et tous les
  liens de création à changer, pour le même résultat à l'écran).
- **Conséquence** : poser un filtre pendant la saisie n'est plus possible ; la règle qui gardait
  alors le formulaire ouvert est retirée avec le cas.
