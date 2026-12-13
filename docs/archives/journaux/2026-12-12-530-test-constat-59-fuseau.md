# 2026-12-12 — Interface: the finding 59 test no longer depends on the machine's time zone

<sub>[← Archives](../readme.md)</sub>

- **What**: the "finding 59" test of the target record sets the organisation's time zone (`Europe/Paris`) before reading
  the header, and resets it to empty afterwards. It expected "Created by U on 30/11/2026" for an instant at 08:00 UTC:
  with no time zone set, the interface takes the machine's, and the day became the 29th west of UTC−8.
- **Why**: the CI runs in UTC and saw nothing; a contributor in Tahiti saw this test fail on their machine
  without having broken anything.
- **Test**: `TZ=Pacific/Tahiti`, `TZ=Pacific/Kiritimati` and `TZ=UTC npx vitest run
  src/core/components/RecordDetail.cible.test.jsx`: 13 tests green under all three. The test still checks the same
  thing: each item of the header in one piece.
- **Documentation**: none, the application's behaviour does not change.
- **Commit**: #530, finding 59 test
