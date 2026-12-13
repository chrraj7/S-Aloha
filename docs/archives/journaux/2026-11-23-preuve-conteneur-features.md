# 2026-11-23 — The Preuve check covers the optional features container

<sub>[← Archives](../readme.md)</sub>

- **What**: `scripts/preuve.py` handles a third side, next to the API and the
  interface. The `features` container has its code in `features/**/*.cs` and its tests in
  `tests/SAloha.Features.Tests`. A PR that modifies this code without a container test is
  refused; its container tests are replayed on the base, by `dotnet test` of this project,
  and must fail there. A test project missing from the base, when it arrives with the PR,
  counts as a compilation that cannot happen: it proves.
- **Why**: the container arrives with #372 (workstream F14, #364). Without this side, Preuve
  answered “nothing to prove” to any PR of the container. Requested by the maintainer on
  2026-11-23.
- **Proof**: trials of the script on real pairs of commits. #372 (code and tests of the
  container) is proven, its test project being absent from `main`. A disposable commit that
  modifies the container's code without a test is refused. A disposable commit that adds a test
  already passing on the base is refused (“already pass”). #374 (API code, container
  test without container code): only the API is replayed, and proven.
- **Files**: `scripts/preuve.py`
- **Documentation**: CONTRIBUTING (§ Preuve and Garde-fous)
- **Commit**: #364
