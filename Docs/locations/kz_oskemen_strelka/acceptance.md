# kz_oskemen_strelka: acceptance tests 2–7

Written by `LocationAcceptance.Run` from the generated scene. Do not edit: build and measure again.

- Geodatabase: `81194f875c35575ea3eed9f917495937e5f4048273ba2f8833d7faffa60b34d4`
- Generator version: 1
- Generated: 2170567 triangles in 1246 objects

| # | Test | Measured | Result |
|---|---|---|---|
| 2 | Area | Core 1.103 km² by its outline (at least 1.00 km² is required) | passes |
| 3 | Streets: complete | 114 of 114 mapped streets and paths of the Core are in the scene | passes |
| 4 | Streets: position | the generated surface lies under the map's centre-line at 100.0% of 2288 sampled points (95% within 1.5 m is required; here the tolerance is 0 m sideways, 0.3 m in height) | passes |
| 5 | Streets: names | 7 of 7 named streets of the Core have a plate with the snapshot's Kazakh and Russian name; 565 of 565 map labels are exported | passes |
| 6 | Buildings | 139 of 139 Core outlines (100.0%) are present with every corner within 1 m (98% is required); 44 (31.7%) have a height from data, the rest from neighbours or the default of their kind | passes |
| 7 | Overlay proof | `overlay.png` beside this file | passes |

These are the proposed tests of LOCATIONS_PLAN.md §13; the customer has not agreed them yet. Tests 1 and 8–13 belong to later milestones.
