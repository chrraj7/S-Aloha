# 2026-12-30 — Hyperviseurs : un certificat validé reste exigé (CFG-54)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : un hôte Proxmox VE ou vCenter dont le certificat a été validé par l'autorité est retenu comme tel, renouvellements
  compris ; un certificat non validé s'y présente ensuite comme un certificat changé, que l'Admin accepte ou non. Le nom
  DNS de l'API se retient jusqu'à 255 caractères.
- **Pourquoi** : la confiance au premier contact ne sert qu'aux hôtes sans autorité.
- **Fichiers** : `HypervisorCollectors.cs`, `DiscoveryEntities.cs`, migration `HostKeyDnsNames` (colonne élargie), `HypervisorTests.cs`.
- **Documentation** : CFG-54 et son critère, `base-de-donnees.md`.
- **Vérifié** : deux tests dans `HypervisorTests.cs`.
- **Commit** : certificat validé retenu et exigé ensuite pour les hyperviseurs (CFG-54).
