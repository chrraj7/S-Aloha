### Modifié

- **Passage à .NET 11** : API, conteneurs `features` et `mcp`, agent d'inventaire et tests en
  `net11.0` ; EF Core, JwtBearer et les bibliothèques Microsoft en 11.0.1, Npgsql EF 11.0.0,
  Swashbuckle 11.0, MailKit 5.1 ; images `sdk:11.0` et `aspnet:11.0`. .NET 11 est maintenu
  jusqu'en novembre 2028, comme .NET 10.
- **Frontend** : construction sur Node.js 26 (LTS) ; React Flow 13.1, Vite 8.4.2, jsdom 31.

### Mise à jour

- **Images** : reconstruire ou tirer les images (`docker compose build --pull`) ; ni réglage
  ni migration de base à prévoir. Construire depuis les sources demande le SDK .NET 11, et
  `dotnet-ef` en version 11 pour créer une migration.
