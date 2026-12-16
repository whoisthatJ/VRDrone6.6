# kz_almaty_centre: acceptance tests 2–7

Written by `LocationAcceptance.Run` from the generated scene. Do not edit: build and measure again.

- Geodatabase: `01fdb271c33f77515e20595a636cf51787c017b79d1b9b0e3f4da6074496d676`
- Generator version: 1
- Generated: 3831947 triangles in 1652 objects

| # | Test | Measured | Result |
|---|---|---|---|
| 2 | Area | Core 1.103 km² by its outline (at least 1.00 km² is required) | passes |
| 3 | Streets: complete | 780 of 780 mapped streets and paths of the Core are in the scene; 3 tunnels are skipped, as the plan says | passes |
| 4 | Streets: position | the generated surface lies under the map's centre-line at 100.0% of 6206 sampled points (95% within 1.5 m is required; here the tolerance is 0 m sideways, 0.3 m in height) | passes |
| 5 | Streets: names | 77 of 77 named streets of the Core have a plate with the snapshot's Kazakh and Russian name; 2329 of 2329 map labels are exported | passes |
| 6 | Buildings | 814 of 814 Core outlines (100.0%) are present with every corner within 1 m (98% is required); 267 (32.8%) have a height from data, the rest from neighbours or the default of their kind; 80 of the outlines carry a landmark's model | passes |
| 7 | Overlay proof | `overlay.png` beside this file | passes |

These are the proposed tests of LOCATIONS_PLAN.md §13; the customer has not agreed them yet. Tests 1 and 8–13 belong to later milestones.
