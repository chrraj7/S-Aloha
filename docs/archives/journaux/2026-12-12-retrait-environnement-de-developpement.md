# 2026-12-12 — Development environment removed

<sub>[← Archives](../readme.md)</sub>

- **Maintainer's decision**: Codespaces is no longer useful to the project.
- **Removed**: `.devcontainer/devcontainer.json`, added that same morning, and its mention in
  `CONTRIBUTING.md`. The configuration had never been built: the last prebuilds, earlier than
  its arrival, had failed when uploading their image.
- **Outside the code**: the prebuild is deleted in the repository settings.
