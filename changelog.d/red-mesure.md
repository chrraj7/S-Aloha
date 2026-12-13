### Ajouté

- **Assisted drafting, measurement** (F17, step 4; RED-11). In Administration › Optional features › Assisted drafting, the measurement per task over 30 and 90 days:
  - drafts accepted as they are, corrected (with the average share of the text reworked), rejected, expired;
  - drafts discarded by validation (form, facts absent from the sources);
  - requests finished and failed, and their duration;
  - for articles, the share published within 30 days.

  A task mostly rejected is flagged. Managers read the decisions in reporting, Assisted features tab, for their perimeters (REP-70). During preparation, the screen gives the usual duration of a request.
- **Assisted drafting test set** (RED-12): `demo/donnees/redaction-assistee.json`, 30 resolved incidents and 6 fictitious major incidents, with the facts each draft must take up. The measurement on a real model is launched with `RED_CALIBRATION_URL` (`tests/SAloha.Features.Tests/DraftingCalibrationTests.cs`).
