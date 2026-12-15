# kz_pavlodar_embankment: acceptance tests 2–7

Written by `LocationAcceptance.Run` from the generated scene. Do not edit: build and measure again.

- Geodatabase: `e14b6fa9c2f90e90826480ea421e63c57011b41074b68030e55e5bd756ee2143`
- Generator version: 1
- Generated: 1435498 triangles in 1163 objects

| # | Test | Measured | Result |
|---|---|---|---|
| 2 | Area | Core 1.102 km² by its outline (at least 1.00 km² is required) | passes |
| 3 | Streets: complete | 296 of 296 mapped streets and paths of the Core are in the scene; 3 tunnels are skipped, as the plan says | passes |
| 4 | Streets: position | the generated surface lies under the map's centre-line at 100.0% of 4031 sampled points (95% within 1.5 m is required; here the tolerance is 0 m sideways, 0.3 m in height) | passes |
| 5 | Streets: names | 24 of 24 named streets of the Core have a plate with the snapshot's Kazakh and Russian name; 747 of 747 map labels are exported | passes |
| 6 | Buildings | 535 of 535 Core outlines (100.0%) are present with every corner within 1 m (98% is required); 237 (44.3%) have a height from data, the rest from neighbours or the default of their kind | passes |
| 7 | Overlay proof | `overlay.png` beside this file | passes |

These are the proposed tests of LOCATIONS_PLAN.md §13; the customer has not agreed them yet. Tests 1 and 8–13 belong to later milestones.
