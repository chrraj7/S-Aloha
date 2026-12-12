# 2026-11-30 — F15 étape 2a : console plafonnée, pannes probables, propositions de la CMDB assistée

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : étape 2a du chantier F15 (#450), côté API. `GET /api/console` accepte `limit` (1 à
  50) : chaque liste, personnelle ou de pilotage, garde ses premières lignes et son total part
  dans `totals` (« mes actions » en retard et en cours séparément) ; sans `limit`, la réponse est
  entière. Nouveaux blocs de pilotage, fonctionnalités activées : `probableOutages` (« Urgent »,
  une ligne par panne probable ouverte, qui mène au parent proposé) et `assistedCmdb`
  (« Décisions », propositions ouvertes par tâche). Un incident de « mes incidents » n'est plus
  recompté dans ceux des périmètres gérés.
- **Pourquoi** : constats 1 (haute), 2 (haute) et 4 de
  l'[audit du contenu des pages](../audit-contenus-2026-11-30.md) : les fonctionnalités
  assistées manquaient à la console, des listes sans plafond la noyaient, et la tuile Urgent
  comptait deux fois un même incident. Le plafond est facultatif parce que le serveur MCP (outil
  `my_work`) et l'application mobile lisent la console entière.
- **Preuve** : `ConsoleF15Tests` (liste plafonnée à 5 avec son total de 7, réponse entière sans
  `limit` ; incident compté une seule fois ; pannes probables et propositions absentes puis
  présentes selon les fonctionnalités) ; suite des tests d'API.
- **Fichiers** : `backend/Core/Pilotage/ConsoleController.cs`,
  `tests/SAloha.Api.Tests/ConsoleF15Tests.cs`
- **Documentation** : `docs/reference/business-rules.md` (§ 2), `docs/reference/architecture.md`
  (route), plan d'action (étape 1 faite, 2a)
- **Commit** : F15 étape 2a
