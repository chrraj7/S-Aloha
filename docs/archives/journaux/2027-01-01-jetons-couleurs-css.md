# 2027-01-01 — Design et thèmes : remplacer les couleurs hexadécimales hors jetons dans `styles.css` (#996)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  - `frontend/src/styles.css` : ajout dans `:root` des jetons nommés couvrant le rail/panneau latéral, la barre d'actions groupées, les pastilles de notification, la page de connexion et les aperçus de thème (`--text-on-brand`, `--focus-ring-nav`, `--nav-ink-strong`, `--nav-ink-muted`, `--nav-accent-admin`, `--nav-title-teal`, `--nav-title-violet`, `--nav-badge-ink`, `--nav-error-ink`, `--bulk-bar-ghost`, `--notif-badge-bg`, `--notif-badge-ink`, `--org-preview-*`).
  - Réutilisation des jetons existants `--brand-teal`, `--text-on-nav`, `--text-primary` et `--accent-teal`.
  - Toutes les valeurs hexadécimales hors des blocs `:root` et `.dark` sont remplacées par `var(--...)` à valeurs strictement identiques (aucun changement de rendu ni de contraste).
- **Pourquoi** : respecter l'architecture à jetons CSS (ADR-0005) et faciliter la maintenance des thèmes — issue #996.
- **Vérifié** : contrôle automatisé confirmant zéro couleur hexadécimale hors `:root` et `.dark`, `python3 scripts/check-docs.py`, `python3 scripts/check-hygiene.py`. Build Vite et tests vitest à confirmer par la CI GitHub de la PR.
- **Commit** : remplacement des couleurs hexadécimales hors jetons dans `styles.css` (#996).
