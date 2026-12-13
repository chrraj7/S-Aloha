# 2026-12-12 — English edition: entry points

- **What**: start of the English edition on the `pub/en` branch, forked from `main` at 8450139 (#652). The
  entry points are translated: README (with a note on the two editions and a "Try it" that builds from the
  branch's sources, since the published images are those of the French edition), CONTRIBUTING (one-way flow:
  features and fixes on `main`, translation fixes on `pub/en`), SECURITY, CODE_OF_CONDUCT (Contributor
  Covenant 2.1 in its English text). The pull request template, the issue forms and `FUNDING.yml` follow in
  a separate pull request, since the Garde-fous check treats `.github/` as verification tooling.
- **Why**: maintainer's decision of 2026-12-12: a separate branch, 100% in English, for international users;
  interface and API, assisted features, documentation and website, code, commits and pull requests.
- **Files**: `README.md`, `CONTRIBUTING.md`, `SECURITY.md`, `CODE_OF_CONDUCT.md`; `docs/reference/product.md` (link
  to the README's new anchor).
- **Documentation**: the pages under `docs/` stay in French until their batch; the README says so.
- **Commit**: English edition, batch 0.
