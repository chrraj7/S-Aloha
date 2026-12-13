# 2026-12-12 — API: the ORG-13 test no longer leaves the window of the CHG-24 follow-up

<sub>[← Archives](../readme.md)</sub>

- **What**: the test `DatedEventsTests.ORG_13_la_date_d_un_instant_est_celle_de_l_organisation` (#529) places a
  change in the evening UTC to check that the "Implementation on …" follow-up carries the Nouméa date (UTC+11), the
  next day. It took 20:00 UTC today, or the next day at 20:00 after 19:55. The CHG-24 follow-up only looks at
  starts within the next 24 h: between 19:55 and 20:00 UTC, the next day at 20:00 fell 24 h to 24 h 05 later, outside
  the window, and the test failed. After 19:55, it now takes 13:30 UTC the next day (00:30 in Nouméa), 13 h 30 to
  17 h 35 later: inside the window, and still a different day in Nouméa than in UTC.
- **Why**: the CI of #657 failed on this test alone ("API (.NET)" job from 19:53 to 19:55 UTC), although #657 does
  not touch the API; it failed the same way, five minutes a day, on every PR and on `main`.
- **Test**: the calculation of the old and the new start replayed for each quarter of a minute of a day, with two
  minutes of margin for the follow-up: the old one breaks the conditions from 19:55:00 to 19:59:45, the new one at no
  moment (start within 24 h, at least 5 minutes ahead, Nouméa day different from the UTC day). The test still checks
  the same thing. The application does not change.
- **Documentation**: none, the application's behaviour does not change.
- **Commit**: ORG-13 test, window of the CHG-24 follow-up
