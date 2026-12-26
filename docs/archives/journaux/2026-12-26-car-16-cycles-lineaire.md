# 2026-12-26 — Résilience et continuité : détection linéaire des cycles de dépendances (CAR-16, SCM-12)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : dans `Resilience.Plan` (CAR-16) et `Resilience.ExecutionPlanAsync` (SCM-12), la recherche des CI qui
  appartiennent à un cycle passe par une fonction partagée `Resilience.CycleNodes` fondée sur l'algorithme de Tarjan
  itératif (composantes fortement connexes). Un CI revient sur lui-même si et seulement si sa composante compte au
  moins deux nœuds (ou une boucle directe). Les résultats de CAR-16 et SCM-12 ne changent pas.
- **Pourquoi** : après le retrait des CI sans prérequis par Kahn, le calcul lançait un parcours complet depuis chaque
  CI restant (quadratique). Sur une grande carte contenant beaucoup de cycles et de dépendances aval, le calcul du
  plan de reconstruction prenait plusieurs dizaines de secondes.
- **Vérifié** : test `ResilienceTests.CAR_16_CycleNodes_trouve_uniquement_les_CI_d_un_cycle_en_temps_lineaire`
  (cycles de taille 2 et 3, boucle directe, chaînes amont et aval, puis cycle de 10 000 CI avec chaîne aval de
  2 000 CI). Équivalence vérifiée sur 500 graphes aléatoires contre l'ancien parcours.
- **Commit** : détection des cycles en temps linéaire (CAR-16, SCM-12).
