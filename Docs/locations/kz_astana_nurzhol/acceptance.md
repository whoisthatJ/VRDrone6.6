# kz_astana_nurzhol: acceptance tests 2–7

Written by `LocationAcceptance.Run` from the generated scene. Do not edit: build and measure again.

- Geodatabase: `69caea36e426a603f076af5df91ca3ab6937682fc8fce80720ebc056e312b999`
- Generator version: 1
- Generated: 2588175 triangles in 1959 objects

| # | Test | Measured | Result |
|---|---|---|---|
| 2 | Area | Core 1.594 km² by its outline (at least 1.00 km² is required) | passes |
| 3 | Streets: complete | 1133 of 1133 mapped streets and paths of the Core are in the scene; 5 tunnels are skipped, as the plan says | passes |
| 4 | Streets: position | the generated surface lies under the map's centre-line at 100.0% of 12279 sampled points (95% within 1.5 m is required; here the tolerance is 0 m sideways, 0.3 m in height) | passes |
| 5 | Streets: names | 57 of 57 named streets of the Core have a plate with the snapshot's Kazakh and Russian name; 1105 of 1105 map labels are exported; not counted: 2 named pieces shorter than 12 m inside junctions, which get no post (osm:w1493471157, osm:w1493471164) | passes |
| 6 | Buildings | 187 of 189 Core outlines (98.9%) are present with every corner within 1 m (98% is required); 103 (54.5%) have a height from data, the rest from neighbours or the default of their kind; 27 of the outlines carry a landmark's model | passes |
| 7 | Overlay proof | `overlay.png` beside this file | passes |

These are the proposed tests of LOCATIONS_PLAN.md §13; the customer has not agreed them yet. Tests 1 and 8–13 belong to later milestones.
