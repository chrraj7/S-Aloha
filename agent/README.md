# S-Aloha inventory agent

A lightweight service that sends the inventory of a Windows x64 or Linux x64 workstation to S-Aloha (staging
area), over outbound HTTPS, on the organisation's network. No user data.
Full documentation (architecture, flows, data collected, security, troubleshooting):
https://github.com/chrraj7/S-Aloha/blob/pub/en/docs/reference/inventory-agent.md

## Verify the archive

```bash
sha256sum -c SHA256SUMS --ignore-missing
gh attestation verify saloha-agent-<version>-linux-x64.tar.gz --repo chrraj7/S-Aloha
```

## Install

You need S-Aloha's HTTPS address and an enrolment token (Configuration › Discovery ›
Inventory agents, manager of the perimeter).

Linux, as root, in the archive's folder:

```bash
sudo ./install.sh --server https://saloha.example.org --token sae_... [--ca /path/authority.pem]
journalctl -u saloha-agent -f
```

Windows, in PowerShell as administrator, in the archive's folder:

```powershell
.\install.ps1 -Server https://saloha.example.org -Token sae_... [-CaFile C:\path\authority.pem]
```

`saloha-agent inventory` shows the report that would be sent, without sending anything;
`saloha-agent once` runs one cycle and returns 0 if the report is submitted.

Licence: AGPL-3.0 (LICENSE file).
