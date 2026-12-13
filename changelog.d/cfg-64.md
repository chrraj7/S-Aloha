### Ajouté

- **Inventory agent published with each version**: the release carries its Windows x64
  (`saloha-agent.exe`, `install.ps1`) and Linux x64 (binary, `install.sh`, systemd unit) archives,
  `SHA256SUMS` and a provenance attestation from the CI, verifiable with
  `gh attestation verify`; neither code signing nor automatic updates (CFG-64).
