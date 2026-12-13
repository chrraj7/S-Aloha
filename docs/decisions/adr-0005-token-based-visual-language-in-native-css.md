# ADR-0005 — New token-based light/dark visual language, built in native CSS

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-10-06
- **Status**: accepted — partly superseded by [ADR-0021](adr-0021-visual-language-v2-dark-and-new-emblem.md) (dark theme by default, colours, corners, fonts, emblem); the token architecture in native CSS remains in force
- **Decision-maker**: Leipa

## Context

The first interface (neutral background `#f7f8f9`, blue accents, Manrope font, rounded
corners) was functional but without identity. The move to S-Aloha, a
multi-practice platform ([ADR-0003](adr-0003-modular-platform-by-itil-practice.md)), calls for
a navigation able to host eight practices, a brand identity and a dark
mode.

## Decision

Adopt a **token-based** visual language, built in **native CSS** in
`frontend/src/styles.css`, without a CSS framework
([ADR-0004](adr-0004-keep-the-dotnet-react-stack.md)):

- **tokens** as CSS variables on `:root` (light, by default) and `.dark` (dark):
  backgrounds, texts, borders, accents, shadows;
- **square corners** (no rounding);
- **Jost** font;
- **navy sidebar** with a gradient (272 px, always dark whatever the theme), in
  *Steering* / *ITIL processes* sections;
- **dotted canvas** as the content background, with brand glows in a corner;
- **light / dark switch**, remembered in the browser.

The old variables (`--navy`, `--muted`, `--line`…) are kept as **aliases**
to the tokens: the pages that use them in inline styles follow the theme without
being rewritten.

Detail of the tokens and components: [`frontend.md`](../reference/frontend.md#design).

## Consequences

- Any new colour goes through a token defined in **both** themes; a colour
  hard-coded in a page does not follow the dark mode.
- The documentation screenshots earlier than 2026-10-06 are obsolete and
  must be regenerated.
- The font is loaded from Google Fonts: a workstation without Internet access falls back on the
  system font (`system-ui`).

## Alternatives considered

- **Keep the previous design** — set aside: no navigation structure for
  several practices, no dark mode, no brand identity.
- **Tailwind** — set aside by [ADR-0004](adr-0004-keep-the-dotnet-react-stack.md).
- **Component library** (MUI, Ant Design) — set aside: imposed visual identity,
  bundle weight, and contrary to the initial choice of a frontend without a heavy UI dependency.
