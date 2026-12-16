# kz_aktobe_centre: acceptance tests 2–7

Written by `LocationAcceptance.Run` from the generated scene. Do not edit: build and measure again.

- Geodatabase: `b3c90fd0316dc7d94856b496e4107ffcb3f10b8ea9ae7dd215b61fddc61d7d8f`
- Generator version: 1
- Generated: 2183623 triangles in 1266 objects

| # | Test | Measured | Result |
|---|---|---|---|
| 2 | Area | Core 1.103 km² by its outline (at least 1.00 km² is required) | passes |
| 3 | Streets: complete | 574 of 574 mapped streets and paths of the Core are in the scene; 5 tunnels are skipped, as the plan says | passes |
| 4 | Streets: position | the generated surface lies under the map's centre-line at 100.0% of 6042 sampled points (95% within 1.5 m is required; here the tolerance is 0 m sideways, 0.3 m in height) | passes |
| 5 | Streets: names | 24 of 24 named streets of the Core have a plate with the snapshot's Kazakh and Russian name; 1145 of 1145 map labels are exported | passes |
| 6 | Buildings | 258 of 259 Core outlines (99.6%) are present with every corner within 1 m (98% is required); 201 (77.6%) have a height from data, the rest from neighbours or the default of their kind; 27 of the outlines carry a landmark's model | passes |
| 7 | Overlay proof | `overlay.png` beside this file | passes |

These are the proposed tests of LOCATIONS_PLAN.md §13; the customer has not agreed them yet. Tests 1 and 8–13 belong to later milestones.
