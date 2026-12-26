# 2026-12-26 — Le README et le guide de contribution en français seul

- **Quoi** : la section « English » du README, présentation de S-Aloha en anglais, est retirée, avec son
  lien dans la barre de navigation en tête. Le README est en français seul.
- **Et** : le guide de contribution (`CONTRIBUTING.md`) perd son encadré en anglais ; issues, pull
  requests et commits s'écrivent en français, l'anglais n'y est plus accepté.
- **Pourquoi** : décisions du mainteneur du 2026-12-26, dans la suite du retrait de l'édition anglaise
  du 2026-12-25 (#830) : S-Aloha reste en français. Elles reviennent sur le choix d'un README bilingue
  du 2026-10-06.
- **Vérifié** : plus aucune mention de la section ni de l'ancre `#english` dans le dépôt, ni dans les README
  du profil et de S-Aloha Mobile ; plus aucune acceptation de l'anglais dans le guide de contribution, qui
  dit toujours en français la signature DCO et la fusion par rebase ; `scripts/check-docs.py` et
  `scripts/changelog.py` sans erreur.
