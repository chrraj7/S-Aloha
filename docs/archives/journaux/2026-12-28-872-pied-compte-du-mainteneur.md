# 2026-12-28 — #872 : le pied de page automatique est de nouveau retiré

<sub>[← Archives](../readme.md)</sub>

## Nommer le compte dont les textes sont nettoyés

- **Quoi** : `scripts/retirer-pied.py` lit le compte à nettoyer dans la variable `AUTEUR`, que `commentaires.yml` pose au compte du mainteneur ; à défaut, il garde le propriétaire du dépôt. Contrôle partagé CTL-2 en version 2.
- **Pourquoi** : le script ne touche que les textes du propriétaire du dépôt (décision du 2026-12-07). Depuis le passage à l'organisation `tafarina-project`, le 2026-12-28, le propriétaire n'est plus l'auteur d'aucun texte : le workflow tournait et répondait « Rien à retirer » (#872).
- **Fichiers** : `scripts/retirer-pied.py`, `.github/workflows/commentaires.yml`.
- **Essai** : `--essai` sur un dépôt de l'organisation qui porte des pieds : aucun texte nommé sans `AUTEUR`, les textes nommés avec `AUTEUR`.
- **Limite** : la même correction est à porter dans le dépôt mobile (`scripts/remove-footer.py`, `comments.yml`), où le workflow compare en plus l'acteur au propriétaire du dépôt.
- **Commit** : #872.
