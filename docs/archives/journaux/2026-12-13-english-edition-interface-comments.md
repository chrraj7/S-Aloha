# 2026-12-13 — English edition: comments of the interface in English (batch 7b)

<sub>[← Archives](../readme.md)</sub>

- **What**: every French comment of the interface translated — `frontend/src` (components, pages, modules,
  `styles.css`), `index.html` and `nginx.conf`; tests are the next batch. About 1,100 blocks: JSDoc, line, block and
  trailing comments, the section banners of `styles.css` included. Rule identifiers (INC-…, ORG-…), code spans and
  quoted labels follow the English edition's screens ("Staging area", "To follow up", "Mark as sent…"); date and
  number examples follow the `en-GB` formats the code uses ("5 Dec", "250,000"). No code changes, apart from the
  content security policy hash below.
- **Content security policy**: the theme script inlined in `index.html` carries a comment; translating it changed the
  script's SHA-256, which nginx allows by hash (S5, ADR-0018). The hash in `frontend/nginx.conf` is updated;
  `src/security/csp.test.js` checks that both agree.
- **How**: comment blocks extracted with their exact position, translated, applied back after checking that the
  original text had not moved; block comments spread over several lines were widened to their end before
  translation; a last pass by dictionary and by French function words found the trailing comments of the CSS tokens
  and two `catch` comments.
- **Noticed**: a few placeholders still read "Ex.:" (French for "E.g.:"), and the service hours example still reads
  "Lun–Ven 7h–19h"; these are interface texts, fixed by a separate pull request with its test.
- **Verified**: `vite build`; the whole interface test suite (580 tests); no French comment line left in the
  interface apart from French proper names ("Référentiel Cyber France").
