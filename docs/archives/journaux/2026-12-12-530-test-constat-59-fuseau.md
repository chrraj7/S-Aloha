# 2026-12-12 — Interface : le test du constat 59 ne dépend plus du fuseau de la machine

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : le test « constat 59 » de la fiche cible règle le fuseau de l'organisation (`Europe/Paris`) avant de lire
  l'en-tête, et le remet à vide ensuite. Il attendait « Créé par U le 30/11/2026 » pour un instant de 08:00 UTC :
  sans fuseau réglé, l'interface prend celui de la machine, et le jour devenait le 29 à l'ouest de UTC−8.
- **Pourquoi** : la CI tourne en UTC et ne voyait rien ; un contributeur de Tahiti voyait ce test échouer chez lui
  sans avoir rien cassé.
- **Test** : `TZ=Pacific/Tahiti`, `TZ=Pacific/Kiritimati` et `TZ=UTC npx vitest run
  src/core/components/RecordDetail.cible.test.jsx` : 13 tests verts sous les trois. Le test vérifie toujours la même
  chose : chaque élément de l'en-tête d'un seul tenant.
- **Documentation** : aucune, le comportement de l'application ne change pas.
- **Commit** : #530, test du constat 59
