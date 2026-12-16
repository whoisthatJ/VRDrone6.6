# kz_kyzylorda_centre: acceptance tests 2–7

Written by `LocationAcceptance.Run` from the generated scene. Do not edit: build and measure again.

- Geodatabase: `2532e95988bdfadc409618399996612d84ea637e09d77735cde2d7e335dc12d0`
- Generator version: 1
- Generated: 1205170 triangles in 1153 objects

| # | Test | Measured | Result |
|---|---|---|---|
| 2 | Area | Core 1.102 km² by its outline (at least 1.00 km² is required) | passes |
| 3 | Streets: complete | 198 of 198 mapped streets and paths of the Core are in the scene | passes |
| 4 | Streets: position | the generated surface lies under the map's centre-line at 100.0% of 3137 sampled points (95% within 1.5 m is required; here the tolerance is 0 m sideways, 0.3 m in height) | passes |
| 5 | Streets: names | 54 of 54 named streets of the Core have a plate with the snapshot's Kazakh and Russian name; 407 of 407 map labels are exported | passes |
| 6 | Buildings | 774 of 774 Core outlines (100.0%) are present with every corner within 1 m (98% is required); 34 (4.4%) have a height from data, the rest from neighbours or the default of their kind | passes |
| 7 | Overlay proof | `overlay.png` beside this file | passes |

These are the proposed tests of LOCATIONS_PLAN.md §13; the customer has not agreed them yet. Tests 1 and 8–13 belong to later milestones.
