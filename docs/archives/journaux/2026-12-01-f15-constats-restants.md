# 2026-12-01 — F15 : constats restants ouverts en issues

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : les 30 constats de l'audit du 2026-11-30 restés hors des étapes de F15 sont revus
  sur `main` après l'étape 7. 25 sont toujours vrais : regroupés par page ou par thème en onze
  issues, [#472](https://github.com/chrraj7/S-Aloha/issues/472) à
  [#482](https://github.com/chrraj7/S-Aloha/issues/482), avec deux défauts vus aux captures
  (compteur de l'onglet des actions correctives écrit dans son libellé, colonne RTO / RPO de
  l'inventaire coupée). Quatre sont réglés par les étapes 5 et 6 (35, 54, 69, 80). Le 86 (la page
  de connexion présente les trois fonctionnalités assistées même coupées) est tranché par le
  mainteneur : assumé, c'est une page de présentation.
- **Pourquoi** : le plan d'action prévoyait de les ouvrir en issues à la fin du chantier ; les
  plus simples, de gravité basse, portent `good first issue`.
- **Comment** : chaque constat relu dans le code (`fichier:ligne` à jour de `main`) avant
  l'ouverture de son issue ; chaque issue rappelle ce qu'une PR doit porter (test qui échoue
  sans la correction, documentation dans la même PR, numéros de constat).
- **Documentation** : `docs/plan-action.md` (§ Contenu des pages, constats restants)
- **Commit** : F15, constats restants
