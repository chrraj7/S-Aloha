# 2026-12-07 — Contributions externes : leurs trailers admis, leurs textes laissés tels quels

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : le job **Hygiène** ne refuse plus, dans une pull request venue d'un fork, un
  trailer autre que `Signed-off-by` (ligne de co-auteur, par exemple) : il le note
  (`::notice::`). Les termes réservés restent contrôlés partout, et la règle du trailer unique
  reste entière pour les commits du projet. Le script reconnaît le fork dans l'événement GitHub
  (`GITHUB_EVENT_PATH`) ; hors CI, il reste strict. Le retrait du pied de page
  (`commentaires.yml`) ne touche plus qu'aux textes du propriétaire du dépôt : la description
  d'une PR d'un autre auteur, modifiée par le mainteneur, reste telle quelle.
- **Pourquoi** : décision du mainteneur du 2026-12-07 : la règle qui retire ces mentions vaut
  pour les textes et commits du projet, pas pour ceux des contributeurs, qui gardent les leurs.
  Contexte : première contribution venue d'un fork (#508). Le même jour, le workflow
  `contributions.yml`, en échec au démarrage depuis le 2026-12-05 (GitHub bloque désormais par
  défaut `pull_request_target` sur un dépôt public), est autorisé par une politique Actions du
  dépôt.
- **Essais** : dépôt jetable, un commit avec une ligne de co-auteur et `Signed-off-by` : événement
  de fork, code 0, trailer noté ; fork supprimé (`head.repo` vide), code 0 ; PR interne et
  exécution locale sans événement, code 1, trailer refusé ; fork avec un terme réservé dans une
  ligne ajoutée, code 1. Retrait du pied : PR d'un contributeur portant le motif, laissée
  telle quelle ; PR du propriétaire sans motif, rien à faire ; avec motif, appel de l'API.
- **Fichiers** : `scripts/check-hygiene.py`, `scripts/retirer-pied.py`
- **Documentation** : `CONTRIBUTING.md` (§ Preuve et garde-fous, résumé en anglais),
  `docs/reference/architecture.md` (§ Intégration continue)
- **Commit** : Hygiène, contributions externes
