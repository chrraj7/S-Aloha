# 2026-12-28 — Maintenance documentaire hebdomadaire

<sub>[← Archives](../readme.md)</sub>

Passe du lundi. Zone vérifiée : semaine 4 du mois, exploitation, sécurité et `docker-compose.yml` contre les fichiers réels. Dernier passage de la routine : 2026-12-21, soit 49 commits sur `main` depuis (la version 1.3.0 publiée le 2026-12-22, la fin de la continuité des services, l'index de recherche repris au démarrage et reconstruit en place, les listes bornées à 1 000 lignes, le français seul).

## Exploitation et compose relus contre les fichiers

- **Quoi** : le service `embeddings` est à `ollama/ollama:0.40.26` dans `docker-compose.yml:76` depuis #858 ; `exploitation.md` disait encore `0.40.23` (tableau des services et § Recherche), corrigé aux deux endroits. Le § Versions et images s'arrêtait à la v1.2.0 alors que la v1.3.0 est publiée (release du 2026-12-22, `CHANGELOG.md`) : elle y est ajoutée.
- **Pourquoi** : contrôle tournant de la semaine 4. Les 39 clés de configuration lues par le code (`GetValue`, `config["…"]`) figurent toutes dans `docs/reference/` ; les neuf variables du compose (`POSTGRES_PASSWORD`, `JWT_KEY`, `LDAP_BIND_PASSWORD`, `DISCOVERY_VAULT_KEY`, `FEATURES_TOKEN`, `FEATURES_URL`, `MCP_URL`, `GARAGE_RPC_SECRET`, `S_ALOHA_VERSION`) sont dans `exploitation.md` ; les images `pgvector` 0.8.7 et `garage` v2.6.0 concordent ; le niveau `Warning` de `Microsoft.EntityFrameworkCore.Database.Command` (`appsettings.json`, #824) est décrit au § Journal et traces.
- **Fichiers** : `docs/reference/exploitation.md`.
- **Documentation** : `exploitation.md` seul ; `securite.md` ne dépend d'aucun fichier modifié depuis le 2026-12-21 (ni `Program.cs` ni l'authentification).
- **Commit** : contrôle de la semaine 4.

## Application mobile

- **Quoi** : le plan d'action ajoute, à la ligne « Application mobile », la v1.2.0 nommée compatible (S-Aloha-mobile #60, 2026-12-24, 111 contrôles sans échec, pas d'appareil) et les 34 tests d'écran (S-Aloha-mobile #62, 2026-12-26). Aucune fonction ajoutée ni retirée cette semaine (#59 hygiène, #61 alignement Expo, #63 contrôles partagés) : `README.md` § Application mobile et `produit.md` restent justes.
- **Pourquoi** : relecture hebdomadaire du dépôt mobile (`git log --since="8 days ago"`).
- **Fichiers** : `docs/plan-action.md`.
- **Documentation** : le plan d'action.
- **Commit** : relecture du mobile de la semaine.

## Plan d'action recalé sur les issues

- **Quoi** : aucun passage à corriger. Les trois issues ouvertes (#502, #503, #531) sont présentées comme ouvertes ; aucune issue fermée n'est présentée comme ouverte. Une référence nouvelle depuis le 2026-12-21 : la PR #759 (étape 1b, fusionnée le 2026-12-21), citée à raison pour la décision du mainteneur du même jour. Le bloc « Prochaine séance » n'a pas changé : sa date reste celle de sa dernière mise à jour.
- **Pourquoi** : décision du 2026-11-04, le plan est recalé sur l'état des issues à chaque passe.
- **Fichiers** : `docs/plan-action.md` (la ligne du mobile seulement).
- **Documentation** : le plan d'action.
- **Commit** : recalage de la semaine.
- **Issues citées par le plan** : 118 numéros relus. Ouvertes : #502, #503, #531. Fermées, par date de clôture (PR : pull request) :
  - 2026-10-06 : PR #2, PR #4, PR #5, PR #8, PR #9, PR #11, PR #12, PR #13, PR #16, PR #17, PR #18, PR #19, PR #20, PR #31, PR #33, PR #34
  - 2026-10-07 : #26, PR #42
  - 2026-10-08 : PR #47, PR #48, PR #50, PR #51, PR #52
  - 2026-10-10 : PR #53, PR #54
  - 2026-10-12 : #25
  - 2026-10-23 : #124, PR #172
  - 2026-10-26 : #120
  - 2026-11-03 : #121, #122, #123, #125
  - 2026-11-10 : PR #289
  - 2026-11-23 : #363, #364, PR #377, PR #391
  - 2026-11-24 : #126, #280, #362, #365, #366, #367, #368, PR #399, PR #404, PR #406, PR #407, PR #411, PR #415, PR #418, PR #419, PR #421, PR #422, PR #423, #426, PR #434
  - 2026-11-30 : PR #446, #449, PR #456, PR #457, PR #458
  - 2026-12-01 : #448, #455, PR #469, PR #471
  - 2026-12-05 : #472, #473, #474, #475, #476, #477, #479, #480, #481, #482, #485, PR #487, PR #488, PR #489, PR #490, PR #491, PR #492, PR #493, PR #494, PR #495, PR #496, PR #497, PR #499, PR #507, PR #509
  - 2026-12-07 : PR #508, PR #510, PR #515, PR #523, PR #524, PR #525
  - 2026-12-09 : #478, PR #533, PR #544, PR #550
  - 2026-12-10 : PR #554
  - 2026-12-11 : #504, PR #569, PR #570
  - 2026-12-12 : #527, #530, PR #571, PR #579, PR #595, PR #596
  - 2026-12-18 : #735, PR #736
  - 2026-12-21 : PR #759
