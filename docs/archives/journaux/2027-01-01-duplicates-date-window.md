# 2027-01-01 — Doublons : une seule lecture par registre, au fil de l'eau (#997)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  - `backend/Core/Administration/Duplicates.cs` : chaque registre est lu une fois, trié du plus récent au plus ancien, et comparé au fil de la lecture ; seuls restent en mémoire les 7 derniers jours lus et les 200 meilleures paires ; la lecture s'arrête dès qu'aucune paire plus récente n'est possible.
  - `tests/Tafarina.Api.Tests/AdminDuplicatesTests.cs` : une lecture par registre, fenêtre de 7 jours, et 200 paires les plus récentes même quand les dates ne suivent pas les numéros.
- **Pourquoi** : borner la mémoire de `GET /api/admin/duplicates` sur des historiques volumineux, à résultat égal (#997). Un parcours par tranches de 30 jours a été écarté : `CreatedAt` n'a pas d'index sur ces registres, et chaque tranche relisait la table entière.
- **Vérifié** : `python3 scripts/changelog.py`, `python3 scripts/check-docs.py`, `python3 scripts/check-hygiene.py`. Compilation .NET et tests à confirmer par la CI GitHub de la PR.
- **Commit** : lecture unique et au fil de l'eau dans `Duplicates.FindAsync()` (#997).
