# 2027-01-01 — Champ de l'annuaire : choix au clavier et annuaire injoignable (#941)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  - `frontend/src/core/components/DirectoryPicker.jsx` : motif ARIA « combobox » (`role="combobox"`, `listbox`, `option`, `aria-activedescendant`) ; flèches (en boucle ; sans option active, Flèche bas mène à la première, Flèche haut à la dernière), Entrée (sans envoyer le formulaire), Échap (ferme la liste, pas la boîte : `preventDefault`, que `closesBox` respecte) ; message « Aucun résultat dans l'annuaire » (`status`) distinct de « Annuaire injoignable » (`alert`).
  - `frontend/src/styles.css` : option active marquée comme au survol, espacement du message.
  - `frontend/src/core/components/DirectoryPicker.test.jsx` : quatre tests, rouges sur `main`.
  - `docs/reference/frontend.md` § Design, accessibilité de la coque.
- **Pourquoi** : les résultats étaient des `<div onClick>` sans rôle ni foyer (WCAG 2.1.1), et `catch { setResults([]) }` faisait d'une panne de l'annuaire un « aucun résultat » — issue #941.
- **Vérifié** : `npx vitest run` (725 verts), `npx vite build`, `scripts/check-docs.py`, `scripts/check-hygiene.py`.
- **Commit** : correction de #941.
