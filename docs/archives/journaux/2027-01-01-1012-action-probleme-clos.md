# 2027-01-01 — Problèmes : pas de création d'action corrective sur un problème clos (#1012)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : l'onglet « Actions correctives » de la fiche d'un problème (`ProblemDetail.jsx`, `ActionsTab`) ne propose
  plus « + Nouvelle action corrective » quand le problème est clos, ni dans l'état vide ni au-dessus de la liste ; une
  note dit à la place qu'un problème clos ne reçoit plus d'action et qu'il faut le rouvrir d'abord. Les boutons des
  actions existantes restent : l'API accepte toujours leur mise à jour.
- **Pourquoi** : #1012 — depuis #940 (PRB-15), `POST /api/problems/{id}/actions` répond 400 sur un problème clos ; la
  fiche offrait encore un formulaire voué au refus.
- **Fichiers** : `ProblemDetail.jsx`, `ProblemActions.test.jsx`.
- **Documentation** : PRB-15 (cellule de statut).
- **Vérifié** : `ProblemActions.test.jsx`, deux cas — problème clos, sans action puis avec une action : aucun bouton de
  création, la note affichée, l'action existante visible ; témoin en analyse, sans action puis avec : un bouton de
  création. Le premier est rouge sur `main`, le témoin vert des deux côtés.
- **Commit** : correction de #1012.
