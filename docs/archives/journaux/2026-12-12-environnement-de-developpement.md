# 2026-12-12 — Development environment (Codespaces, Dev Containers)

<sub>[← Archives](../readme.md)</sub>

- **Finding**: a Codespaces prebuild had been configured on the repository since the morning,
  on every push to `main` and in two regions, while the repository had no
  `devcontainer.json`. It therefore prebuilt the generic default image, without the project's
  tools or dependencies: eleven runs of about twenty-two minutes in the day, for an
  environment where `dotnet test` did not run (no .NET 11).
- **Added**: `.devcontainer/devcontainer.json`, at the CI versions (.NET 11, Node 26,
  Python 3) with Docker for demonstration mode and the API tests. The dependencies
  (`dotnet restore` of the three test projects, `npm ci` of the interface) are restored
  during the prebuild; ports 80 (demonstration mode) and 5173 (vite) are forwarded.
- **Left to the maintainer** (repository setting, outside the code): trigger the prebuild
  only on a configuration change, or schedule it, rather than on every push.
- **Not verified here**: the configuration could not be built before merging (no
  Docker on the test node); the first prebuild after merging proves it.
- `CONTRIBUTING.md` mentions the environment.
