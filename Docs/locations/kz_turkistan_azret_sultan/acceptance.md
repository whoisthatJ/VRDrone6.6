# kz_turkistan_azret_sultan: acceptance tests 2–7

Written by `LocationAcceptance.Run` from the generated scene. Do not edit: build and measure again.

- Geodatabase: `4dc3553601b88dca39922bb51592db5dc63d1af3b1fdc50d3f50b8891648612c`
- Generator version: 1
- Generated: 1873809 triangles in 1168 objects

| # | Test | Measured | Result |
|---|---|---|---|
| 2 | Area | Core 1.102 km² by its outline (at least 1.00 km² is required) | passes |
| 3 | Streets: complete | 376 of 376 mapped streets and paths of the Core are in the scene; 2 tunnels are skipped, as the plan says | passes |
| 4 | Streets: position | the generated surface lies under the map's centre-line at 100.0% of 5279 sampled points (95% within 1.5 m is required; here the tolerance is 0 m sideways, 0.3 m in height) | passes |
| 5 | Streets: names | 19 of 19 named streets of the Core have a plate with the snapshot's Kazakh and Russian name; 693 of 693 map labels are exported | passes |
| 6 | Buildings | 149 of 149 Core outlines (100.0%) are present with every corner within 1 m (98% is required); 59 (39.6%) have a height from data, the rest from neighbours or the default of their kind; 13 of the outlines carry a landmark's model | passes |
| 7 | Overlay proof | `overlay.png` beside this file | passes |

These are the proposed tests of LOCATIONS_PLAN.md §13; the customer has not agreed them yet. Tests 1 and 8–13 belong to later milestones.
