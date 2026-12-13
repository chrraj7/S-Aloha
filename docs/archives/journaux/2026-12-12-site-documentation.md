# 2026-12-12 — Documentation site: links repaired, showcase, search indexing

<sub>[← Archives](../readme.md)</sub>

- **Finding**: the published site (`https://chrraj7.github.io/S-Aloha/`) responded, but 39
  addresses on it were dead: the links to the archives and the protocol (not published),
  the four screenshots of the reference (excluded folder), and all the links that
  leave `docs/` (`README.md`, `LICENSE`, workflows, scripts). The home page was the index
  of the documentation, without an organised menu; all the pages without a header shared the
  same description; no sharing tags; the home page title repeated the site name.
- **Links**: `scripts/mkdocs-accueil.py` rewrites, at build time, every relative link that
  leaves the site to the repository on GitHub (`blob/main/…`, `tree/main/…` for a folder), and
  a link to a folder of `docs/` to its home page. The files in `docs/` do not
  change: they stay correct on GitHub. The screenshots are published.
- **Menu**: `nav` in `mkdocs.yml`, in six tabs (Discover, ITIL practices, Install and
  administer, Technical, Decisions, Project); a `folder/*` entry expands into all the pages
  of the folder, so that a new ADR enters the menu without touching it.
- **Home page**: a showcase (`docs/assets/site/accueil.html`) precedes the index: tagline,
  screenshot of the console, six cards (assisted triage, assisted CMDB, MCP server, service
  mapping and resilience, ITIL practices, NIS 2), a trial in two commands. The site takes the
  colours and the emblem of the brand (ADR-0021), in a light or dark theme according to the system.
- **Search indexing**: one description per page (its first paragraph when the header does not
  give one), Open Graph tags and a sharing image on every page, `SoftwareApplication`
  structured data on the home page, a single `<h1>` per page, a short site name
  ("Page - S-Aloha"). The README points to the site.
- **Diagrams**: Mermaid blocks are drawn (they came out as code).
- **Verified locally**: `mkdocs build` without warnings; 69 pages, 9,453 internal links
  and anchors checked, none dead; each link rewritten to the repository designates a
  file that exists; home page reread in light, in dark and at phone width.
- **Not handled**: the lower-case address (`/s-aloha`) returns 404, GitHub Pages
  respecting the case of the repository name; declaring the site to search engines is up to
  the maintainer.
