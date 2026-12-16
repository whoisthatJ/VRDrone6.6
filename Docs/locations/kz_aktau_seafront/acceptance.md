# kz_aktau_seafront: acceptance tests 2–7

Written by `LocationAcceptance.Run` from the generated scene. Do not edit: build and measure again.

- Geodatabase: `a585d2d49470e6b70f667b8d3d412f29f1593e14ef436b3989a9d6bce8075fa4`
- Generator version: 1
- Generated: 1012986 triangles in 902 objects

| # | Test | Measured | Result |
|---|---|---|---|
| 2 | Area | Core 1.102 km² by its outline (at least 1.00 km² is required) | passes |
| 3 | Streets: complete | 252 of 252 mapped streets and paths of the Core are in the scene | passes |
| 4 | Streets: position | the generated surface lies under the map's centre-line at 100.0% of 3829 sampled points (95% within 1.5 m is required; here the tolerance is 0 m sideways, 0.3 m in height) | passes |
| 5 | Streets: names | 29 of 29 named streets of the Core have a plate with the snapshot's Kazakh and Russian name; 605 of 605 map labels are exported | passes |
| 6 | Buildings | 230 of 230 Core outlines (100.0%) are present with every corner within 1 m (98% is required); 142 (61.7%) have a height from data, the rest from neighbours or the default of their kind | passes |
| 7 | Overlay proof | `overlay.png` beside this file | passes |

These are the proposed tests of LOCATIONS_PLAN.md §13; the customer has not agreed them yet. Tests 1 and 8–13 belong to later milestones.
