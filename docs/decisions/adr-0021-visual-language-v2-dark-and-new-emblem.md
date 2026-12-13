# ADR-0021 — Visual language v2: dark by default, new emblem, fonts served by the application

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-10-23
- **Status**: accepted — partly supersedes [ADR-0005](adr-0005-token-based-visual-language-in-native-css.md)
- **Decision-maker**: Leipa

## Context

The visual language of [ADR-0005](adr-0005-token-based-visual-language-in-native-css.md) (Jost,
square corners, light theme by default, "S" mark on a gradient square) gave S-Aloha an
identity, but it looks dated next to the platforms its users
work with, in particular security tools such as OpenCTI, taken as inspiration.
Three concrete limits add to this:

- the font is loaded from Google Fonts: an installation without Internet access loses its
  typography, and the CSP must allow two external domains;
- `--text-tertiary` and, in light mode, the emerald and amber texts stayed below 4.5:1;
- the mark, a handwritten "S" on a square, reads poorly when small and has no variants.

## Decision

Keep the architecture of ADR-0005 (tokens in native CSS in `frontend/src/styles.css`,
`:root` / `.dark` classes, historical aliases, same class names) and change its
language:

- **Dark by default**: the theme script of `index.html` sets `.dark` unless
  the user has chosen light mode (switch remembered). Both themes remain complete.
- **Layered surfaces** in midnight blue (`--bg-app` → `--bg-surface` → `--bg-surface-raised` →
  `--bg-surface-hover`); sidebar on `--bg-nav`, dark in both themes.
- **Colours**: a blue for action (`--accent-blue`), a "lagoon" turquoise for the
  brand (`--accent-teal`, `--brand-teal`), statuses unchanged in meaning; all
  texts at 4.5:1 at least on all surfaces, in both themes; text on a solid
  accent through `--on-accent`; focus ring `--focus-ring`.
- **Softened corners**: `--radius-xs` 3 px to `--radius-lg` 14 px, instead of square corners.
- **Fonts**: Geologica for headings and figures, IBM Plex Sans for text,
  IBM Plex Mono for references. OFL licence, files **served by the application**
  (`frontend/src/assets/fonts`), no more call to Google Fonts; the CSP tightens
  (`style-src 'self'`, `font-src 'self'`).
- **Emblem**: a hexagonal "S" drawn in a single stroke inside an outlined hexagon, with a
  diamond at the start of the stroke — the "first point" of *Aloha*. Stroke with a blue →
  turquoise gradient on a dark background, dark inks on a light background. It replaces the mark in the
  sidebar, the mobile bar, the sign-in page and the favicon (`public/favicon.svg`,
  the emblem on a rounded navy tile). The diamond becomes the marker of the navigation
  sections and of the console's lists.

Detail of the tokens and components: [`frontend.md`](../reference/frontend.md#design).

## Consequences

- The screenshots in `docs/screenshots/` are obsolete and must be regenerated.
- About 480 KB of fonts are delivered with the interface (cached by the browser).
- A user who had never touched the switch moves to dark, even if their system
  is in light mode; one click on the switch brings them back to light for good.
- The brand gradient is reserved for the emblem, the edge of the active link and the
  underline of the active tab: it dresses neither buttons nor backgrounds.

## Alternatives considered

- **Keep light by default, following the system preference** — set aside:
  dark is the intended identity; the switch remains available.
- **Keep loading the fonts from Google Fonts** — set aside: contrary to
  on-site installation without Internet and to a CSP without an external domain.
- **Take up OpenCTI's identity** (exact colours, emblem) — set aside: inspiration
  only; S-Aloha keeps its own brand.
