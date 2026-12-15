# kz_almaty_centre: acceptance tests 2–7

Written by `LocationAcceptance.Run` from the generated scene. Do not edit: build and measure again.

- Geodatabase: `0a08c26358b7faf61be6c3f40ae3e3fbdc173250202a79a68b2f5766835e773f`
- Generator version: 1
- Generated: 3743317 triangles in 1626 objects

| # | Test | Measured | Result |
|---|---|---|---|
| 2 | Area | Core 1.103 km² by its outline (at least 1.00 km² is required) | passes |
| 3 | Streets: complete | 780 of 780 mapped streets and paths of the Core are in the scene; 3 tunnels are skipped, as the plan says | passes |
| 4 | Streets: position | the generated surface lies under the map's centre-line at 100.0% of 6206 sampled points (95% within 1.5 m is required; here the tolerance is 0 m sideways, 0.3 m in height) | passes |
| 5 | Streets: names | 77 of 77 named streets of the Core have a plate with the snapshot's Kazakh and Russian name; 2323 of 2323 map labels are exported | passes |
| 6 | Buildings | 812 of 813 Core outlines (99.9%) are present with every corner within 1 m (98% is required); 266 (32.7%) have a height from data, the rest from neighbours or the default of their kind | passes |
| 7 | Overlay proof | `overlay.png` beside this file | passes |

These are the proposed tests of LOCATIONS_PLAN.md §13; the customer has not agreed them yet. Tests 1 and 8–13 belong to later milestones.
