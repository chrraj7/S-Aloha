# 2026-11-23 — Recomputed proposals and dismissed values (OPT-14, OPT-15)

<sub>[← Archives](../readme.md)</sub>

- **What**:
  - An open proposal that has become stale, because its target was modified, and that the
    container drops again identically is now **refreshed**: value before, reasons,
    sources, confidence and date. It becomes acceptable again.
  - A value that the agent has **dismissed**, by rejecting it or by retaining another value
    (corrected proposal), is no longer proposed again on the same target: the API answers 200 with
    the identifier of the dismissed proposal, without creating anything. Another value of the same field
    remains proposable.
- **Why**: defect of part 2b (#371). Any modification of an incident makes its
  open proposals stale, even the acceptance of another proposal. Yet the
  de-duplication returned the old proposal, still stale: it could never
  be accepted again (409), whereas OPT-15 provides for its recomputation. Not bringing back a rejected
  value was decided by the maintainer on 2026-11-23, before the vote of assisted triage (#365);
  the corrected value follows the same logic, also dismissed by the agent.
- **Proof**: `ProposalsTests` (2 more tests: stale proposal recomputed identically
  then accepted; value rejected then corrected not proposed again, another value proposable), which
  fail on `main`.
- **Files**: `backend/Core/Features/InternalProposalsController.cs`
- **Documentation**: optional features (OPT-14, OPT-15)
- **Commit**: #365
