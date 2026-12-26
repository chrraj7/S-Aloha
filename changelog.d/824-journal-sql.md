### Corrigé

- **Journal** : l'API n'écrit plus chaque commande SQL au niveau Information (catégorie `Microsoft.EntityFrameworkCore.Database.Command` à `Warning`) ; une indexation en écrivait des dizaines par seconde. Une commande en erreur reste écrite (#824).
