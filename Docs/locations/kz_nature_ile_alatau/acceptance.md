# kz_nature_ile_alatau: acceptance tests 2–7

Written by `LocationAcceptance.Run` from the generated scene. Do not edit: build and measure again.

- Geodatabase: `a1fbdae190afdf64d684166bd3dee81e9efec63152623102c9f87c42fac40b0f`
- Generator version: 1
- Generated: 7819857 triangles in 2521 objects

| # | Test | Measured | Result |
|---|---|---|---|
| 2 | Area | Core 4.000 km² by its outline (a natural location: the 1 km² rule is for cities) | passes |
| 3 | Streets: complete | 57 of 57 mapped streets and paths of the Core are in the scene | passes |
| 4 | Streets: position | the generated surface lies under the map's centre-line at 100.0% of 1413 sampled points (95% within 1.5 m is required; here the tolerance is 0 m sideways, 0.3 m in height) | passes |
| 5 | Streets: names | 0 of 0 named streets of the Core have a plate with the snapshot's Kazakh and Russian name; 99 of 99 map labels are exported | passes |
| 6 | Buildings | 31 of 31 Core outlines (100.0%) are present with every corner within 1 m (98% is required); 0 (0.0%) have a height from data, the rest from neighbours or the default of their kind | passes |
| 7 | Overlay proof | `overlay.png` beside this file | passes |

These are the proposed tests of LOCATIONS_PLAN.md §13; the customer has not agreed them yet. Tests 1 and 8–13 belong to later milestones.
