# Agent d'inventaire S-Aloha

Service léger qui envoie l'inventaire d'un poste Windows x64 ou Linux x64 à S-Aloha (sas de
staging), en HTTPS sortant, sur le réseau de l'organisation. Aucune donnée d'utilisateur.
Documentation complète (architecture, flux, données collectées, sécurité, dépannage) :
https://github.com/chrraj7/S-Aloha/blob/main/docs/reference/agent-d-inventaire.md

## Vérifier l'archive

```bash
sha256sum -c SHA256SUMS --ignore-missing
gh attestation verify saloha-agent-<version>-linux-x64.tar.gz --repo chrraj7/S-Aloha
```

## Installer

Il faut l'adresse HTTPS de S-Aloha et un jeton d'enrôlement (Configuration › Découverte ›
Agents d'inventaire, gestionnaire du périmètre).

Linux, en root, dans le dossier de l'archive :

```bash
sudo ./install.sh --server https://saloha.exemple.org --token sae_... [--ca /chemin/autorite.pem]
journalctl -u saloha-agent -f
```

Windows, dans PowerShell en administrateur, dans le dossier de l'archive :

```powershell
.\install.ps1 -Server https://saloha.exemple.org -Token sae_... [-CaFile C:\chemin\autorite.pem]
```

`saloha-agent inventory` affiche le rapport qui serait envoyé, sans rien envoyer ;
`saloha-agent once` fait un cycle et rend 0 si le rapport est déposé.

Licence : AGPL-3.0 (fichier LICENSE).
