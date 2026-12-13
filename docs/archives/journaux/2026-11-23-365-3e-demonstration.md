# 2026-11-23 — Demo mode of assisted triage and calibration (F14 step 3e, TRI-12)

<sub>[← Archives](../readme.md)</sub>

- **What**:
  - **Demo mode**: `docker-compose.demo.yml` starts the `features` container without
    its profile (`profiles: !reset []`, Docker Compose 2.24 or later) and gives its address to
    the API. The sample data loader loads the triage test set
    (`demo/donnees/tri-assiste.json`): 32 resolved incidents, with category, service and
    group. It then enables triage, as soon as the container responds, then waits for the search
    index to have these neighbours, vectors included. It finally creates a probable outage of four
    open incidents on remote access. Without a container, triage stays off.
  - **Calibration** (TRI-12): `demo/donnees/calibrer-tri.py` measures the vote on 30 trials
    phrased differently, for 5, 10 and 15 neighbours, and the bge-m3 similarity of incidents of the
    same outage and of unrelated incidents. Result: 10 neighbours (95 to 96 % of correct
    suggestions, 73 to 77 % coverage) and a threshold of 0.60 kept (4 pairs of the outage out of 6,
    no false link between open ones, 5 out of 384 between resolved ones of different themes). The
    measurement is recorded in TRI-12.
- **Why**: sub-part 3e of step 3 of workstream F14 (#365), the last rule of triage
  (TRI-12) and decision of 2026-11-23 on the demo.
- **Proof**: real trial of the demo built from this branch, with bge-m3.
  Triage is enabled. The outage counts 5 incidents (the 4 of the set, plus an open VPN incident
  of the sample data, linked by the service), with a single notification and the
  High impact proposed. On entering “I no longer receive any email”, triage suggests Email
  (8 neighbours out of 8) and GRP-EMAIL (7 out of 8), with a nearby open incident.

  A first loading, which did not wait for the index, had deprived an incident of its
  group proposal. The loader now waits for the index, and a modification of the
  incident made the proposal appear (GRP-NETWORK, 7 out of 10).
- **Files**: `docker-compose.demo.yml`, `demo/donnees/charger.py`,
  `demo/donnees/tri-assiste.json`, `demo/donnees/calibrer-tri.py`
- **Documentation**: assisted triage (TRI-12 ✅, measurement recorded; TRI-06 calibrated), operations
  (§ Demo mode), optional features (§ 7), action plan, summary of the
  practices (382 ✅), note `changelog.d/365-3e-demonstration.md`
- **Commit**: #365
