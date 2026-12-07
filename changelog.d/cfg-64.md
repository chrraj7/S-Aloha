### Ajouté

- **Agent d'inventaire publié avec chaque version** : la release porte ses archives Windows x64
  (`saloha-agent.exe`, `install.ps1`) et Linux x64 (binaire, `install.sh`, unité systemd),
  `SHA256SUMS` et une attestation de provenance de la CI, vérifiable par
  `gh attestation verify` ; ni signature de code ni mise à jour automatique (CFG-64).
