### Modifié

- **Nom dans les courriels et les exports** : l'objet et le pied des courriels, l'auteur des entrées inscrites par le système, le dossier hors ligne, les noms des fichiers exportés et le serveur MCP disent « Tafarina ».

### Mise à jour

- **En-têtes** : `X-S-Aloha`, `X-S-Aloha-Proposal` et `X-S-Aloha-Suggestions` deviennent `X-Tafarina`, `X-Tafarina-Proposal` et `X-Tafarina-Suggestions`. Un script qui écrit dans l'API avec le cookie de session doit envoyer `X-Tafarina: 1` ; l'ancien en-tête reçoit 403.
- **Session** : le cookie s'appelle `tafarina_session` et l'émetteur par défaut des jetons est `Tafarina`. Les sessions ouvertes expirent à la mise à jour : chacun se reconnecte. Une installation qui fixe `Jwt:Issuer` ou `Jwt:Audience` garde ses valeurs.
- **Navigateur** : le thème, le panneau replié, les épinglés et les récents sont repris des anciennes clés au premier chargement.
- **Serveur MCP** : la clé proposée pour la configuration d'un assistant est `tafarina` ; une configuration existante sous `s-aloha` continue de fonctionner.
- **Découverte** : les sondes HTTP s'annoncent `Tafarina-Discovery` ; une règle de pare-feu ou de détection qui nomme `S-Aloha-Discovery` est à adapter.
