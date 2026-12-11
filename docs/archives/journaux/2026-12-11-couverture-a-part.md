# 2026-12-11 — CI : la couverture dans un job à part

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : le job **API** de la CI lance ses tests sans instrumentation ; un nouveau job
  **Couverture (.NET)** rejoue les mêmes tests (API, conteneurs `features` et `mcp`, agent
  d'inventaire) instrumentés par coverlet, en parallèle, et publie comme avant le résumé des taux
  et le rapport `couverture-api` (14 jours), migrations exclues, sans seuil (Q5).
- **Pourquoi** : revue des workflows du même jour ; l'historique de la CI montre que
  l'instrumentation ajoute un temps fixe avant le premier test : 2 à 3 s avant son arrivée le
  2026-11-03 (#235), 20 à 30 s juste après, environ 50 s aujourd'hui, sur le chemin critique de
  chaque PR. Décision du mainteneur : la garder visible sur chaque PR, hors du chemin critique.
- **Vérifié** : actionlint et zizmor ; aucun test ni contrôle retiré, le job API exigé rejoue
  toujours tous les tests. Les durées se relisent sur la CI de la PR.
- **Documentation** : `docs/reference/architecture.md` (§ 9, Tests ; Intégration continue)
- **Commit** : CI, couverture dans un job à part
