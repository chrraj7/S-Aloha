# 2026-12-13 — English edition: images, site and CodeQL (batch 9b)

<sub>[← Archives](../readme.md)</sub>

- **What**:
  1. CI runs on a push to `pub/en` too, and its *Images edge* job publishes `edge-en` there (version
     `0.0.0-edge-en`), one publication at a time per branch, only if the commit is still the head of its branch
     (read through `git/ref/heads/…`, which accepts the slash of `pub/en`);
  2. CodeQL analyses the pull requests to `pub/en` and the pushes to it;
  3. Pages: one site for both editions. The deployment environment accepts `main` only: a push to `pub/en`
     asks `main` to rebuild (`gh workflow run`, allowed to the workflow token), and the build from `main` puts
     the French edition at the root and the English one, checked out from `pub/en`, under `/en/`. A failure of the
     English build is shown but never blocks the French site. `mkdocs.yml` of this edition: `site_url` under
     `/en/`, language switch (`extra.alternate`); the site hook links to the files of `pub/en`;
  4. README, operations, architecture, security and the site's home page give `edge-en` and the address of the
     English site.
- **Why**: decisions of the maintainer of 2026-12-13 (images `edge-en`, site under `/en/`, CodeQL on `pub/en`).
- **Follows**: the same `pages.yml` goes to `main` by its own pull request; until it is merged, a push to
  `pub/en` rebuilds the French site only. Once CodeQL has run on `pub/en`, its rule joins the
  "pub/en : CI exigée" ruleset.
- **Not verified here**: the site build (no `mkdocs` on the workstation, the lab node did not answer); the
  first run on `main` proves it.
