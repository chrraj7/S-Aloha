# 2026-12-28 — #864 : identifiants du navigateur et de l'API

<sub>[← Archives](../readme.md)</sub>

## En-têtes, session, stockage du navigateur

- **Quoi** : les en-têtes `X-Tafarina*`, le cookie `tafarina_session`, l'émetteur `Tafarina`, les clés `tafarina-*` du navigateur, le nom du serveur MCP et l'agent utilisateur de la découverte remplacent les anciens ; le serveur dit « Tafarina » dans les courriels, les exports et les entrées qu'il inscrit lui-même.
- **Pourquoi** : troisième lot de l'ADR-0033 (#864).
- **Fichiers** : `backend/` (SessionCookie, Proposals, notifications, organisation, plateforme, continuité, découverte, `appsettings.json`), `features/SAloha.Mcp`, `features/SAloha.Features`, `frontend/index.html`, `frontend/nginx.conf`, `frontend/src/`, tests de l'API et de l'interface.
- **Aide à la migration** : le script en tête d'`index.html` reprend une fois les quatre clés gardées sous l'ancien nom, puis les efface ; l'empreinte de ce script dans la CSP est recalculée.
- **Documentation** : `architecture.md`, `securite.md`, `exploitation.md`, `frontend.md`, `fonctionnalites-optionnelles.md`, `redaction-assistee.md`, `tri-assiste-des-tickets.md`, pratique de la continuité ; note `changelog.d/864-identifiants-api.md`.
- **Limite** : l'application mobile envoie encore `X-S-Aloha` ; elle s'authentifie par jeton porteur, que ce contrôle ne concerne pas. La base, le compose, les groupes d'annuaire et le code `SAloha.*` gardent leur nom : lots suivants.
- **Commit** : #864, identifiants du navigateur et de l'API.
