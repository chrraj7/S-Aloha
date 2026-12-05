### Sécurité

- **Découverte du réseau** : une tâche de scan qui utilise un identifiant du coffre (SNMP, SSH,
  WinRM, Proxmox VE, vCenter, compte de domaine) est créée par l'Admin, seul à en changer le
  type, la cible, le port ou l'identifiant. Un gestionnaire de périmètre pouvait jusqu'ici viser
  un hôte de son choix et y recevoir le secret de l'identifiant ; il garde le lancement, la
  planification, l'activation et les scans sans identifiant (CFG-46).
