# 2026-12-11 — Tests d'API en collections parallèles

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : les 106 classes de la collection unique « api » sont réparties en collections par
  domaine, chacune avec sa base et son API (sa propre `ApiFixture`), que xUnit mène en même temps :
  `api` (socle, administration, droits ; par défaut, 35 classes), `api-cmdb` (16),
  `api-fonctionnalites` (21), `api-pratiques` (31). `api-seul` (3 classes) passe seule, après les
  autres : `AdminUsersTests`, `SearchTests` et `InternalTriageReadsTests` coupent l'annuaire ou le
  service d'embeddings factices par un indicateur statique, que toutes les API liraient. Les deux
  classes qui remettent à zéro le compteur statique d'enrôlement des agents (`AgentEnrollGuard`)
  restent ensemble dans `api-cmdb`. Le modèle standard de `ChangeTestData`, gardé en statique
  « une fois pour la base », se garde désormais par fixture.
- **Pourquoi** : revue des workflows du même jour ; l'étape « Tests » du job API est le chemin
  critique de la CI (196 s en médiane sur 20 exécutions), et les 558 tests passaient l'un après
  l'autre dans une seule collection.
- **Vérifié** : durées par classe mesurées en local (219 s pour la collection « api ») pour
  équilibrer les domaines (75 s au plus) ; un premier essai a fait échouer deux tests de
  `ImpactAndConflictTests` (identifiant du modèle standard d'une autre base), corrigé ; puis trois
  passes complètes au vert, 558 tests, 144 à 147 s contre 226 à 228 s en série sur la même
  machine. En CI (4 cœurs), l'étape « Tests » passe de 196 s (médiane) à 170 s : les tests
  eux-mêmes durent 67 s au lieu de 79 à 100 s, mais l'instrumentation de la couverture (coverlet)
  ajoute environ 50 s fixes avant le premier test (2 à 3 s avant son arrivée le 2026-11-03, 20 à
  30 s juste après).
- **Documentation** : `docs/reference/architecture.md` (§ 9, Tests)
- **Commit** : Tests d'API en collections parallèles
