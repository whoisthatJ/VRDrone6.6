# kz_astana_nurzhol: acceptance tests 2–7

Written by `LocationAcceptance.Run` from the generated scene. Do not edit: build and measure again.

- Geodatabase: `75c5481c5f46628283635da7252dab795fd591ff0dce0e32e4f588419d565d7c`
- Generator version: 1
- Generated: 2420383 triangles in 1934 objects

| # | Test | Measured | Result |
|---|---|---|---|
| 2 | Area | Core 1.594 km² by its outline (at least 1.00 km² is required) | passes |
| 3 | Streets: complete | 1133 of 1133 mapped streets and paths of the Core are in the scene; 5 tunnels are skipped, as the plan says | passes |
| 4 | Streets: position | the generated surface lies under the map's centre-line at 100.0% of 12279 sampled points (95% within 1.5 m is required; here the tolerance is 0 m sideways, 0.3 m in height) | passes |
| 5 | Streets: names | 57 of 57 named streets of the Core have a plate with the snapshot's Kazakh and Russian name; 1099 of 1099 map labels are exported; not counted: 2 named pieces shorter than 12 m inside junctions, which get no post (osm:w1493471157, osm:w1493471164) | passes |
| 6 | Buildings | 177 of 177 Core outlines (100.0%) are present with every corner within 1 m (98% is required); 91 (51.4%) have a height from data, the rest from neighbours or the default of their kind | passes |
| 7 | Overlay proof | `overlay.png` beside this file | passes |

These are the proposed tests of LOCATIONS_PLAN.md §13; the customer has not agreed them yet. Tests 1 and 8–13 belong to later milestones.
