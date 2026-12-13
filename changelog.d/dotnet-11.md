### Modifié

- **Move to .NET 11**: API, `features` and `mcp` containers, inventory agent and tests on
  `net11.0`; EF Core, JwtBearer and the Microsoft libraries at 11.0.1, Npgsql EF 11.0.0,
  Swashbuckle 11.0, MailKit 5.1; images `sdk:11.0` and `aspnet:11.0`. .NET 11 is supported
  until November 2028, like .NET 10.
- **Frontend**: build on Node.js 26 (LTS); React Flow 13.1, Vite 8.4.2, jsdom 31.

### Mise à jour

- **Images**: rebuild or pull the images (`docker compose build --pull`); no setting
  and no database migration to plan. Building from source requires the .NET 11 SDK, and
  `dotnet-ef` version 11 to create a migration.
