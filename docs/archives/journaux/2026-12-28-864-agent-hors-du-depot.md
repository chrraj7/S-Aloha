# 2026-12-28 — #864 : l'agent d'inventaire a son dépôt

<sub>[← Archives](../readme.md)</sub>

## Le code de l'agent quitte ce dépôt

- **Quoi** : le dossier `agent/`, ses tests, son workflow et son script de publication sont retirés ; ils vivent dans [tafarina-agents](https://github.com/tafarina-project/tafarina-agents), avec leur historique. La CI ne joue plus ses tests et CodeQL ne le compile plus.
- **Pourquoi** : décision du mainteneur du 2026-12-28 : les agents se développent dans un autre dépôt de l'organisation.
- **Ce qui reste** : le côté serveur (enrôlement, réception des rapports, suivi des agents) et ses tests ; la page qui décrit l'agent, ses flux, ce qu'il collecte et sa sécurité.
- **Perte assumée** : le test qui jouait le vrai agent contre la vraie API n'a plus sa place ici, faute du code de l'agent. Le contrat des deux routes reste couvert par les tests de l'API ; un test du même contrat est à écrire dans le dépôt de l'agent, contre une image publiée.
- **Fichiers** : `agent/`, `tests/SAloha.Agent.Tests/`, `tests/SAloha.Api.Tests/AgentEndToEndTests.cs`, `.github/workflows/agent.yml`, `ci.yml`, `codeql.yml`, `scripts/publier-agent.sh`.
- **Documentation** : `agent-d-inventaire.md`, `architecture.md`, `exploitation.md`, pratique de la configuration (CFG-64), `CONTRIBUTING.md` ; ADR-0026 et ADR-0033 mises à jour ; note `changelog.d/864-agent-hors-du-depot.md`.
- **Commit** : #864, agent hors du dépôt.
