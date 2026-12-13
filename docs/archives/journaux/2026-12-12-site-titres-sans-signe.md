# 2026-12-12 — Documentation site: no more "¶" sign next to the headings

<sub>[← Archives](../readme.md)</sub>

- **Finding** (maintainer): a "¶" sign was displayed next to the section headings of the
  site, on hover and on the section targeted by the address (`…#conséquences`).
- **Cause**: the headings' permanent link (`toc.permalink`), enabled with the site's
  overhaul.
- **Fix**: `permalink: false` in `mkdocs.yml`. The heading anchors do not change: links to a
  section stay valid, and the page's table of contents provides them.
- **Verified on the test node**: build without errors, 69 pages, internal links and
  anchors checked, none dead; no permanent link left in the built pages.
