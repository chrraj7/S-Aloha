# 2026-12-12 — État vide d'un registre : un titre par défaut

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `RecordList` donne « Aucun enregistrement » pour titre à l'état vide quand la
  configuration n'a pas d'`empty`, ou un `empty` objet sans titre ; l'explication éventuelle est
  gardée.
- **Pourquoi** : réserve de la vérification de #633 (cas voisin examiné) : sans `empty`, le rendu
  de l'état vide lisait `title` sur une valeur absente et la page échouait. Aucun registre livré
  n'était dans ce cas ; un module ajouté plus tard pouvait l'être.
