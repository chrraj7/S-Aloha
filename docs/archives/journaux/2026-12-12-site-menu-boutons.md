# 2026-12-12 — Documentation site: lighter menu, home page buttons, style cache

<sub>[← Archives](../readme.md)</sub>

Continuation of the site's overhaul (PR 622), after the maintainer reviewed a preview.

- **Menu**: the "Decisions" and "Project" tabs are removed (maintainer's choice).
  Home, Discover, ITIL practices, Install and administer, Technical remain. The
  decisions, the action plan and the support page stay published: the home page index
  leads to them.
- **Home page buttons**: "Install", "Discover the product" and "Source code"
  wrapped next to the screenshot, notably at 1024 px wide. They fit on one line: tighter
  buttons, without wrapping, equal columns up to 1220 px; they only fold below 960 px, when
  the showcase switches to one column.
- **Cache**: the site's stylesheet is requested with the fingerprint of its content
  (`site.css?v=…`, set by `scripts/mkdocs-accueil.py`), so that a browser does not keep
  the old one after a publication.
- **Verified on the test node**: build without errors, 69 pages, 6,662 internal links
  and anchors checked, none dead; buttons reread at 965, 1024, 1280, 1920 and
  2560 px wide.
