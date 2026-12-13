# 2026-12-11 — Interface: access refusal and disabled feature stated plainly

<sub>[← Archives](../readme.md)</sub>

- **What**: the end-to-end product review the same day found two raw messages.
  - A restricted page opened by its address (Administration for a Manager or a User, staging
    area and discovery for a User) displayed "An error occurred (403)": the API client now says
    "Restricted access: your role does not allow you to open this page or perform this action.",
    and for a 404 without a message "Not found: this record or this page does not exist, or no
    longer exists."; a message from the API always takes precedence.
  - With assisted CMDB disabled, its page and the naming convention displayed "An error occurred
    (404)": a `FeatureGate` component comes before them; when disabled, the page says the feature
    is not enabled and, to the Admin, where to enable it, without calling the API (OPT-04).
    As long as the list of features has not come back, nothing is displayed wrongly.
- **Verified**: four tests added (`api.test.js`, `FeatureGate.test.jsx`), which fail on the
  previous code; interface suite green (471 tests).
- **Documentation**: `docs/reference/frontend.md`, `docs/reference/optional-features.md`
- **Commit**: Interface, access refusal and disabled feature stated plainly
