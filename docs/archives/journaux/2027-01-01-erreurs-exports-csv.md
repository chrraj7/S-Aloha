# 2027-01-01 — Interface : remonter les erreurs des exports CSV et actions secondaires (#993)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  - `Exercises.jsx`, `ExercisePlan.jsx`, `Programme.jsx`, `ReconstructionCapacity.jsx` : un échec d'export CSV affiche désormais une erreur explicite (`Notice` / `role="alert"`) au lieu d'être avalé par `.catch(() => {})`.
  - `NotificationBell.jsx` : un échec de « Tout marquer lu » affiche un message d'erreur (`role="alert"`) dans le panneau des notifications (le rafraîchissement périodique silencieux en arrière-plan reste inchangé).
  - `AssistedCmdb.jsx` : un échec de lecture de la mesure administrateur affiche `Mesure des propositions indisponible`.
  - `RecordList.jsx` : un échec de `config.createDefaults()` remonte l'erreur sans bloquer la saisie.
  - Tests vitest ajoutés dans `Programme.test.jsx` et `NotificationBell.test.jsx`.
- **Pourquoi** : informer l'utilisateur lorsqu'une action échoue (session expirée, 403, erreur réseau ou serveur) — issue #993.
- **Vérifié** : `python3 scripts/check-docs.py`, `python3 scripts/check-hygiene.py`. Suite vitest et build Vite à confirmer par la CI GitHub de la PR.
- **Commit** : remontée des erreurs sur exports CSV et actions secondaires (#993).
