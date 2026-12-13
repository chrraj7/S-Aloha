# 2026-12-09 — Service mapping and resilience (F19, step 2): the React Flow map and the Rebuild tab

<sub>[← Archives](../readme.md)</sub>

- **What**: step 2 of workstream [F19](../../action-plan.md#cmdb-mapping-and-resilience-f19) ([reference](../../reference/mapping-and-resilience.md)).
  - Page Configuration › Service mapping (`/configuration/map`): map of the filtered CMDB, or of a
    CI (`?ci=`), in three tiers.
  - Tabs “Service mapping” on a service's record and “Rebuild” on a CI's record;
    link “See on the map”.
  - Drawing by React Flow (`@xyflow/react` 13, MIT licence; MIT, ISC and
    BSD-3-Clause dependencies), in a chunk loaded at the first display of a map (about 86 KB
    compressed).
  - Layout computed without the library (`map/layout.js`): one band per tier; within a
    tier, what a node depends on is placed below it; order by the barycentre of the neighbours.
  - Arrows in the direction of the spread of a failure; accessibility labels in French.
  - Table view, with CSV export.
  - The procedure is designated by the article's reference. A procedure of another perimeter already
    retained is kept when saving: the API checks again only the procedure that changes.
- **Why**: represent the CMDB other than as an inventory, and enter the rebuild
  data right away (decisions of 2026-12-09).
- **Verification**:
  - API tests: `CartographyTests`, 6 green, including the kept procedure;
  - interface tests: 455 green, with the layout, the map (library simulated in
    jsdom), the table and the rebuild sheet;
  - real map rendered on a test bench outside the repository, with fictitious data, and looked at
    as a headless screenshot;
  - `scripts/check-docs.py` without errors.
- **Documentation**: `mapping-and-resilience.md` (CAR-05 to CAR-07, CAR-10, CAR-11, CAR-15 ✅;
  CAR-17, entry done), `adr-0031` (licences, separate chunk), `frontend.md`, `architecture.md`,
  `practices/readme.md` (497 ✅, 10 🔜), `docs/action-plan.md`, note `changelog.d/car-carte.md`.
- **Next**: step 3, resilience (simulating a failure, consistency, critical components,
  rebuild order and duration, reminders of tests).
- **Commit**: service mapping and resilience, step 2 (CAR-10, CAR-11, CAR-15)
