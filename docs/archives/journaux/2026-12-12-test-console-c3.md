# 2026-12-12 — Console "C3" test: waiting for the scroll

<sub>[← Archives](../readme.md)</sub>

- **What**: the test "on returning from a record, the console reopens on the group in the address"
  waits for the scroll (`waitFor`) instead of reading it just after the title appears.
- **Why**: the scroll starts from an effect, which runs after rendering; on a loaded
  machine, the test read the list before it. It failed once locally on
  2026-12-11, then in CI on `main` when PR 606 was merged (issue 607), unrelated to the
  content of that PR: the next commit on `main` is green.
- **The console code is not touched**: the behaviour is right, only the test read too early.
