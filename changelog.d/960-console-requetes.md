### Corrigé

- **Console et résilience** : la console, les tests de restauration à refaire et la liste des composants critiques ne relisent plus, pour chaque service, les CI qui l'appuient et les CI retirés : ils les lisent une fois pour tous les services. Le nombre de requêtes à l'ouverture de la console ne croît plus avec le nombre de services. Aucun résultat ne change.
