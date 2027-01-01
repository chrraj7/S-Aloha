# 2027-01-01 — Notifications : cibler en SQL les actions « marquer lu » et « tout marquer lu » (#994)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  - `backend/Core/Notifications/NotificationsController.cs` : `Read(long id)` lit d'abord uniquement `(TargetType, TargetId, Event)` pour l'identifiant demandé puis sélectionne côté SQL les seuls identifiants non lus du même événement ; `ReadAll()` filtre les non lues côté SQL (`!db.NotificationReads.Any(...)`) et enregistre les lectures par lots de 500.
  - `tests/Tafarina.Api.Tests/NotificationsTests.cs` : test `SOC_21_read_all_est_idempotent_et_ne_cree_pas_de_doublon`.
- **Pourquoi** : supprimer les allocations mémoire et les requêtes `IN (...)` surdimensionnées sur 30 jours d'historique — issue #994.
- **Vérifié** : `python3 scripts/changelog.py`, `python3 scripts/check-docs.py`, `python3 scripts/check-hygiene.py`. Compilation .NET et tests à confirmer par la CI GitHub de la PR.
- **Commit** : filtrage SQL pour `read` et `read-all` des notifications (#994).
