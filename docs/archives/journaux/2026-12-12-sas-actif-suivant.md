# 2026-12-12 — Staging area: "Next asset" during a load

<sub>[← Archives](../readme.md)</sub>

- **What**: on the record of a staging asset, "Next asset →" picks the first asset of the "To handle" queue
  other than the one in the address, and no longer the one displayed. While the next asset is loading, the page still
  shows the previous one: a second click went back to the asset being loaded.
- **Why**: the CI of `main` failed on 9868e23 (#656) on the finding 67 test, which clicked a second time
  without waiting for the next record: the outcome depended on the speed of the machine. A new test holds back the
  record of the next asset to reproduce the case; it fails without the fix.
- **Not changed**: the queue and its order, the staging area page.
