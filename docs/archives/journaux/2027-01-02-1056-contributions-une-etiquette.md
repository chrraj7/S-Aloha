# 2027-01-02 — Contributions : une étiquette par appel, `a-verifier` en dernier (#1056)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : le job « Étiquettes du circuit » de `.github/workflows/contributions.yml` pose `contribution-externe`,
  la classe de risque puis `a-verifier`, chacune dans son propre appel, au lieu d'un seul appel pour les trois.
- **Pourquoi** : #1056 — un appel qui pose plusieurs étiquettes émet un événement `labeled` par étiquette, chacun
  avec toutes les étiquettes de la PR : tout automatisme abonné à `a-verifier` partait trois fois sur la même
  tête (#533, trois `labeled` à 2026-12-08T06:37:26Z). Les autres workflows qui étiquettent posent déjà une
  étiquette par appel.
- **Fichiers** : `.github/workflows/contributions.yml` (outillage : la PR attend l'accord du mainteneur).
- **Documentation** : `architecture.md`, paragraphe des PR venues d'un fork.
- **Vérifié** : le script de l'étape, extrait du workflow, rejoué avec un `gh` simulé qui journalise ses appels
  (PR ouverte, classe `risque-code`). Version de `main` : un `POST …/labels` portant les trois étiquettes. Cette
  branche : trois `POST`, dans l'ordre `contribution-externe`, `risque-code`, `a-verifier`.
- **Commit** : correction de #1056.
