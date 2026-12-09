# testtown: acceptance tests 2–7

Written by `LocationAcceptance.Run` from the generated scene. Do not edit: build and measure again.

- Geodatabase: `83372c8cc775af0042e1036fbab2482098d3ad591274282b217436c66722c591`
- Generator version: 1
- Generated: 59157 triangles in 49 objects

| # | Test | Measured | Result |
|---|---|---|---|
| 2 | Area | Core 0.040 km² by its outline (a natural location: the 1 km² rule is for cities) | passes |
| 3 | Streets: complete | 7 of 7 mapped streets and paths of the Core are in the scene | passes |
| 4 | Streets: position | the generated surface lies under the map's centre-line at 100.0% of 90 sampled points (95% within 1.5 m is required; here the tolerance is 0 m sideways, 0.3 m in height) | passes |
| 5 | Streets: names | 5 of 5 named streets of the Core have a plate with the snapshot's Kazakh and Russian name; 8 of 8 map labels are exported | passes |
| 6 | Buildings | 3 of 3 Core outlines (100.0%) are present with every corner within 1 m (98% is required); 3 (100.0%) have a height from data, the rest from neighbours or the default of their kind | passes |
| 7 | Overlay proof | `overlay.png` beside this file | passes |

These are the proposed tests of LOCATIONS_PLAN.md §13; the customer has not agreed them yet. Tests 1 and 8–13 belong to later milestones.
