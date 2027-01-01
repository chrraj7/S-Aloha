### Corrigé

- **Fiches** : deux personnes qui modifient la même fiche ne s'effacent plus en silence. L'interface renvoie la version lue ; si la fiche a changé entre-temps, la modification est refusée avec « … a été modifié depuis votre lecture : rechargez la fiche, puis reprenez votre saisie. », et la saisie reste à l'écran. Les autres clients de l'API (mobile, outil MCP) ne l'envoient pas encore et passent comme avant.
- **Demandes** : une requalification envoyée plusieurs fois en même temps ne crée plus qu'un seul changement ou incident (REQ-12).
