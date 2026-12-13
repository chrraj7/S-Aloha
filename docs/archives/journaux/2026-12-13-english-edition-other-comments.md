# 2026-12-13 — English edition: the other comments in English (batch 7e)

<sub>[← Archives](../readme.md)</sub>

- **What**: every French comment outside the API, the interface and the tests translated — the `features` container
  (triage, Assisted CMDB, assisted drafting, language model connector), the `mcp` container, the inventory agent and its
  Linux and Windows installers, the demonstration (Samba directory, data loader, triage calibration), the compose files,
  the Caddyfile and `garage.toml`, the Dockerfiles, `.dockerignore`, `.editorconfig`, `.gitignore` and project files,
  the site hooks (`mkdocs-accueil.py`), `publier-agent.sh` and `retirer-pied.py`. About 470 blocks, Python docstrings
  and the PowerShell help included. `https/certs/readme.md`, left in French by batch 6, is translated with the
  certificate names the operations guide uses (`server.pem`, `key.pem`).
- **Kept**: rule identifiers; values that are configuration, not text — the compose profiles `fonctionnalites` and
  `pieces-jointes` keep their names, since renaming them would break existing installations; the pseudonymisation
  tokens quoted as the code writes them (`HOST_3`, `ACCOUNT_2`).
- **Left to other batches**: `scripts/publier-images.sh` (translated by #692), `scripts/changelog.py` and the
  verification scripts (`outillage`, batch 7f), the test projects (batch 7c).
- **Noticed**: `scripts/retirer-pied.py` still prints its messages in French; it is a maintainer's tool run by a workflow,
  left as it is.
- **Verified**: `dotnet build` of the API, `features`, `mcp` and the agent; `py_compile` of the Python scripts,
  `bash -n` of the shell scripts; compose files parsed; only comment and docstring lines differ.
