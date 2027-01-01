# 2027-01-01 — Interface : découpage du bundle par chargement à la demande (#995)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  - `frontend/src/App.jsx` : conservation des imports statiques pour le socle (`Layout`, `Login`, `Console`, `FeatureGate`, `Loading`) et passage des autres routes (dont `Cartography` / `@xyflow/react`, `Reporting`, administration, continuité, conformité et projets) en `React.lazy` avec un `<Suspense fallback={<div className="app-checking"><Loading page /></div>}>`.
  - Exports nommés `AccessTokensPage` et `NamingConventions` chargés également à la demande.
- **Pourquoi** : réduire la taille du script initial téléchargé et exécuté dès l'écran de connexion — issue #995.
- **Vérifié** : `python3 scripts/changelog.py`, `python3 scripts/check-docs.py`, `python3 scripts/check-hygiene.py`. Build Vite et tests vitest à confirmer par la CI GitHub de la PR.
- **Commit** : chargement à la demande des routes secondaires dans `App.jsx` (#995).
