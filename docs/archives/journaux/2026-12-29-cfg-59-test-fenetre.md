# 2026-12-29 — Agents d'inventaire : le test du 429 d'enrôlement ne chevauche plus deux minutes (CFG-59)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `InventoryAgentTests.CFG_59_l_agent_echange_une_fois_le_jeton_contre_son_identite` lance ses dix refus
  d'enrôlement loin de la fin de la minute. S'il reste moins de 10 s avant la minute suivante, il attend qu'elle commence.
  Le code de l'API ne change pas.
- **Pourquoi** : `AgentEnrollGuard` compte les refus par minute d'horloge, comme le veut CFG-59 (« 429 jusqu'à la fin de
  la minute »). Une boucle à cheval sur deux minutes repartait de zéro, et le onzième appel recevait 201 au lieu de 429 :
  le job Couverture (.NET) de `main` a échoué ainsi sur 0106ae9 à 13:01:00 UTC (#908, vert à la relance).
- **Fichiers** : `tests/Tafarina.Api.Tests/InventoryAgentTests.cs`.
- **Documentation** : aucune référence à changer (la règle est inchangée).
- **Vérifié** : boucle forcée à hh:mm:59.995 dans une copie jetable. Sur `main`, le test échoue à l'identique de la CI
  (`Expected: TooManyRequests / Actual: Created`). Avec le changement, il passe, ainsi que les quatre tests de la classe.
- **Commit** : correction de #908, test du 429 d'enrôlement hors de la fin de la minute (CFG-59).
