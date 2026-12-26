# 2026-12-25 — Site construit depuis main seul

- **Quoi** : `pages.yml` ne se déclenche plus que sur `main`, n'extrait plus d'autre branche et perd sa
  tâche de redéclenchement ; `mkdocs.yml` perd son sélecteur de langue ; le README et l'index de la
  documentation ne citent plus que le site construit depuis `main`. Le message de remerciement posté sur
  une contribution fusionnée (`contributions.yml`) est en français seul.
- **Pourquoi** : décision du mainteneur du 2026-12-25 : S-Aloha est publié en français seul.
- **Vérifié** : `scripts/check-docs.py` et `scripts/changelog.py` sans erreur ; workflows relus et lus comme
  YAML valide.
