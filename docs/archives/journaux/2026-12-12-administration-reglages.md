# 2026-12-12 — Administration : un seul « Enregistrer », bouton de fichier commun, périmètres

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  1. Organisation : un seul bouton « Enregistrer », collé en bas de la page, inactif sans
     modification ; il n'envoie que la carte modifiée (identité, heure) et dit laquelle ; un
     refus de l'API reste affiché dans sa carte ; les logos gardent leur application immédiate,
     écrite dans leur texte d'aide ;
  2. `core/components/FileButton.jsx` : le bouton qui ouvre un champ fichier caché, repris par
     l'import du référentiel NIS 2, l'import de CI et les logos, à la place du champ natif ;
  3. référentiel NIS 2 : textes d'aide ramenés à 70 caractères par ligne ;
  4. périmètres : le champ d'affectation porte un nom ; la ligne d'un périmètre supprimé est
     grisée par une classe, sans l'opacité qui éteignait aussi « Restaurer ».
- **Pourquoi** : audit de design du 2026-12-11, lot 11 (A50, A52, A53). Trois façons
  d'enregistrer cohabitaient sur la page Organisation ; trois champs fichier natifs dérogeaient
  au principe écrit ; un champ n'avait pas de nom accessible.
- **Non changé** : l'API de l'organisation (deux envois partiels, comme avant), les règles ORG.
