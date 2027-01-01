# 2027-01-01 — Doublons : parcours SQL par tranches avec chevauchement de 7 jours (#997)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  - `backend/Core/Administration/Duplicates.cs` : remplacement du chargement intégral de chaque registre par un parcours décroissant en tranches de 30 jours avec chevauchement de 7 jours (`Window`), déduplication par `HashSet` et arrêt anticipé dès que les 200 paires les plus récentes d'un registre sont garanties.
  - `tests/Tafarina.Api.Tests/AdminDuplicatesTests.cs` : test `ADM_40_tranches_avec_chevauchement_respectent_la_fenetre_sans_doublon`.
- **Pourquoi** : borner la mémoire consommée par `GET /api/admin/duplicates` sur des historiques volumineux sans modifier la fenêtre de 7 jours — issue #997.
- **Vérifié** : `python3 scripts/changelog.py`, `python3 scripts/check-docs.py`, `python3 scripts/check-hygiene.py`. Compilation .NET et tests à confirmer par la CI GitHub de la PR.
- **Commit** : parcours par tranches de date dans `Duplicates.FindAsync()` (#997).
