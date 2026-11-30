### Ajouté

- **Console** : les gestionnaires y voient les pannes probables du tri assisté (« Urgent ») et les
  propositions de la CMDB assistée à décider, par tâche (« Décisions »), quand ces fonctionnalités
  sont activées.

### Corrigé

- **Console** : un incident en risque dont on est responsable n'est plus compté deux fois.
- **API de la console** : `GET /api/console?limit=` plafonne chaque liste et rend son total ; sans
  `limit`, la réponse reste entière.
