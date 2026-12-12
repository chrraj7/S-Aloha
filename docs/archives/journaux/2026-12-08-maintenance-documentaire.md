# 2026-12-08 — Maintenance documentaire hebdomadaire

<sub>[← Archives](../readme.md)</sub>

Passe unique, hors du créneau du lundi, demandée par le mainteneur le 2026-12-08.

## Mise en avant de la rédaction assistée : décision reportée

- **Quoi** : la ligne « 5. Mise en avant » du tableau des étapes de la rédaction assistée (F17) porte la décision du mainteneur du 2026-12-08 : pas de mise en avant. La rédaction assistée ne rejoint pas le tri assisté, la CMDB assistée et le serveur MCP en tête des présentations.
- **Pourquoi** : la ligne disait « à décider à la livraison » ; la décision est prise.
- **Fichiers** : `docs/action-plan.md`.
- **Documentation** : aucune page d'entrée ne change : `README.md`, `docs/reference/product.md` et `docs/sponsoring.md` gardent les trois fonctionnalités en tête ; la rédaction assistée n'y figure qu'à la feuille de route du README, comme chantier en cours.
- **Commit** : décision du mainteneur du 2026-12-08, étape 5 de F17.

## Changements du 2026-12-08 relus contre le code

- **Quoi** : les quatre étapes de la rédaction assistée fusionnées le 2026-12-08 (#534, #535, #537, #538) portaient déjà leur documentation et leur journal. Relevé : les routes de `docs/reference/assisted-drafting.md` § API existent (`backend/Core/Features/AssistedDrafting.cs`, `AssistedDraftingMetrics.cs`, `KnowledgeController.cs:142`), la ligne F17 du README et du plan disent la même chose (API, conteneur, interface et mesure faits, calibrage à faire). #533 (Évaluations) est ouverte, #536 (`main` rouge sur DCO après #534) est fermée le 2026-12-08 : rien à reporter.
- **Pourquoi** : contrôle de la journée, sans correction nécessaire.
- **Fichiers** : aucun.
- **Documentation** : aucune.
- **Commit** : #533 à #538.

## Écarts relevés, laissés au mainteneur

- **Quoi** : deux règles de la rédaction assistée sont marquées ✅ alors que des défauts ouverts le 2026-12-09 les contredisent : RED-05, le rattachement d'enfants n'est jamais tracé au journal d'audit ([#539](https://github.com/chrraj7/S-Aloha/issues/539)) ; RED-07, une date ou une heure fausse écrite à un chiffre passe le contrôle des faits ([#540](https://github.com/chrraj7/S-Aloha/issues/540)).
- **Pourquoi** : une règle ✅ non retrouvée dans le code se signale, elle ne se corrige pas en silence ; les deux issues portent `a-corriger`, la marque se juge à leur correction.
- **Fichiers** : aucun.
- **Documentation** : aucune.
- **Commit** : #539, #540.

## Plan d'action recalé

Issues citées par le plan et encore ouvertes, comme le plan les présente : #478, #502, #503, #504, #527 à #531, PR #519. Les autres issues citées sont fermées et présentées comme telles.
