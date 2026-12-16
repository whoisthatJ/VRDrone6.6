# kz_karaganda_centre: acceptance tests 2–7

Written by `LocationAcceptance.Run` from the generated scene. Do not edit: build and measure again.

- Geodatabase: `aaaa90e46ab83ae3986c464c2cace50e2b25e97e54e125b4592cc76efcbf8bb9`
- Generator version: 1
- Generated: 2040785 triangles in 1254 objects

| # | Test | Measured | Result |
|---|---|---|---|
| 2 | Area | Core 1.103 km² by its outline (at least 1.00 km² is required) | passes |
| 3 | Streets: complete | 373 of 373 mapped streets and paths of the Core are in the scene; 4 tunnels are skipped, as the plan says | passes |
| 4 | Streets: position | the generated surface lies under the map's centre-line at 100.0% of 4355 sampled points (95% within 1.5 m is required; here the tolerance is 0 m sideways, 0.3 m in height) | passes |
| 5 | Streets: names | 19 of 19 named streets of the Core have a plate with the snapshot's Kazakh and Russian name; 742 of 742 map labels are exported | passes |
| 6 | Buildings | 158 of 158 Core outlines (100.0%) are present with every corner within 1 m (98% is required); 40 (25.3%) have a height from data, the rest from neighbours or the default of their kind; 1 of the outlines carry a landmark's model | passes |
| 7 | Overlay proof | `overlay.png` beside this file | passes |

These are the proposed tests of LOCATIONS_PLAN.md §13; the customer has not agreed them yet. Tests 1 and 8–13 belong to later milestones.
