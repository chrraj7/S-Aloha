# 2026-12-12 — Sas : « Actif suivant » pendant un chargement

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : sur la fiche d'un actif du sas, « Actif suivant → » choisit le premier actif de la file « À traiter »
  autre que celui de l'adresse, et non plus celui affiché. Pendant le chargement de l'actif suivant, la page montre
  encore le précédent : un second clic ramenait à l'actif en cours de chargement.
- **Pourquoi** : la CI de `main` a échoué sur 9868e23 (#656) sur le test du constat 67, qui cliquait une seconde fois
  sans attendre la fiche suivante : l'issue dépendait de la vitesse de la machine. Un test nouveau retient la fiche de
  l'actif suivant pour reproduire le cas ; il échoue sans le correctif.
- **Non changé** : la file et son ordre, la page du sas.
