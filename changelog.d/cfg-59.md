### Sécurité

- **Agent d'inventaire** : un poste qui s'enrôle sous un nom déjà connu du périmètre (un agent en place, ou un CI d'équipement de la CMDB) attend l'accord d'un gestionnaire ; ses rapports sont différés (429) et rien n'entre au sas d'ici là, et l'agent en place reste actif. Un gestionnaire accorde une ou plusieurs identités en attente par `POST /api/discovery/agents/approve`, ou les refuse en les révoquant ; l'accord dans la page des agents suit. Un nom inconnu du périmètre s'enrôle comme avant (CFG-59).
