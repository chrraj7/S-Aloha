### Mise à jour

- **Code** : les projets, les dossiers et les espaces de noms `SAloha.*` deviennent `Tafarina.*` (`backend/Tafarina.Api.csproj`, `features/Tafarina.Features`, `features/Tafarina.Mcp`, `tests/Tafarina.*.Tests`). Sans effet sur une installation par les images. Qui lance l'API par sa bibliothèque écrit désormais `dotnet Tafarina.Api.dll --migrate` ; qui construit depuis les sources adapte ses chemins.
