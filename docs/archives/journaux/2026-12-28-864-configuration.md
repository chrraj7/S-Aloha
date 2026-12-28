# 2026-12-28 — #864 : la configuration porte le nom de Tafarina

<sub>[← Archives](../readme.md)</sub>

## Compose, base, annuaire, variables, mesures

- **Quoi** : projet compose `tafarina`, base et utilisateur `tafarina`, groupes `GRP-TAFARINA-*`, compte `svc-tafarina`, domaine de démonstration `TAFARINA.LAN`, variables `TAFARINA_*`, source `Tafarina` et mesures `tafarina.*` ; la recette et le jeu de démonstration suivent.
- **Pourquoi** : quatrième lot de l'ADR-0033 (#864). C'est le lot qui casse une installation existante : il se livre avec son guide.
- **Aide à la migration** : les anciennes variables `S_ALOHA_VERSION`, `S_ALOHA_HOST` et `S_ALOHA_TLS` restent lues quand les nouvelles sont absentes, pour qu'une version figée ne passe pas à `latest` et qu'un HTTPS réglé ne retombe pas sur `localhost`.
- **Fichiers** : `docker-compose.yml`, `docker-compose.demo.yml`, `docker-compose.https.yml`, `https/Caddyfile`, `backend/appsettings.json`, `backend/Core/Observability/Telemetry.cs`, `demo/`, `scripts/recette.py`, `.github/workflows/ci.yml`, tests.
- **Documentation** : `exploitation.md` (guide de migration vers la 2.0.0, exemples), `architecture.md`, `base-de-donnees.md` ; note `changelog.d/864-configuration.md`.
- **Limite** : le compose lit encore les images `ghcr.io/chrraj7/s-aloha-*`, les seules publiées ; les nouveaux noms y entrent avec la publication de la 2.0.0. L'agent d'inventaire et le code `SAloha.*` gardent leur nom : lots suivants.
- **Commit** : #864, configuration.
