# kz_aktau_seafront: data report

Written by `grgeo report` from the built geodatabase. Do not edit: rebuild and report again.

- Origin: 43.650900 N, 51.153183 E, ground 11.0 m above sea level
- Core: 1.102 km². Ring: 2.5 km radius. Far view: 12 km.
- Content hash: `7ce410ae69f5d8fee6842d4884c1008e9def7ae26449031abbb327f528fb7cf8`

![preview](preview.png)

## Counts

| | In the Ring | Of them in the Core |
|---|---|---|
| Buildings | 4088 | 217 |
| Streets and paths (map ways) | 2716, 408.0 km | |
| Trees | 7308 | |
| Points (lamps, stops, towers, monuments) | 2617 | |
| Lines (power, rail, tram, fences) | 166 | |
| Water bodies | 2 | |
| Labels | 605 | |

## Buildings: where the height comes from

| Source | In the Ring | In the Core |
|---|---|---|
| Set by an override | 0 (0%) | 0 (0%) |
| Height on the map | 26 (1%) | 3 (1%) |
| Floors on the map | 1664 (41%) | 129 (59%) |
| Height from Overture | 0 (0%) | 0 (0%) |
| Floors from Overture | 0 (0%) | 0 (0%) |
| Median of neighbours of the same kind | 1056 (26%) | 36 (17%) |
| Default of its kind | 1342 (33%) | 49 (23%) |

- From the map: 2663 outlines. Added from Overture (not on the map): 1425.
- Overture outlines not used: 3553 already on the map, 0 from a dataset that is not accepted, 36 under the area limit, 14 too thin.
- By kit: private_house 1681, generic 1180, panel5 722, panel9 302, shop 83, public_soviet 68, modern_housing 19, industrial 18, religious_generic 12, office 10.

## Streets

- Width taken from: a mapped width 2 (0%); the lane count 76 (3%); the default of the class 2638 (97%).
- Named: 137 (5%) of 2716 ways. With a Kazakh name tag: 21. With a Russian name tag: 37. Unnamed carriageways: 1850.
- Bridges: 0. Tunnels: 1. Carriageway: 1.71 km². Medians: 20809 m².
- Steepest stretch of a carriageway: 29.2%; of a path or steps: 26.7%. Carriageways with a stretch over 15%: 10.

## Ground

- Built-up share of the Ring: 11.1%. Open ground (25 m from any building): 59.6%. Estimated from the low percentile (no open ground within 150 m): 0.0%.
- Share with real relief (smoothed over 30 m, not 80 m): 27.4%. Mean height removed under buildings: 1.2 m.

## Trees

- On the map: 0 single trees and 0 along mapped rows. Detected in the canopy-height map: 7308. Stand-ins where the canopy map is empty: 0.
- Canopy map: 2.8% of the area is 3 m or taller.

## Landmarks

| Landmark | On the map | In the geodatabase |
|---|---|---|
| Melovoy lighthouse on an apartment block roof | candidate `osm:w415281226` | building, 5.7 m (floors on the map) |
| Rock Trail and the shore cliffs | found `osm:n9767756717` | not a building outline |
| Eternal Flame memorial | found `osm:w336805473` | not a building outline |
| Yntymak Square, Kurmangazy monument | found `osm:w414848845` | not a building outline |
| MiG-21 monument | missing | no |
| Taras Shevchenko monument | found `osm:n4163499839` | not a building outline |

## Skipped or changed

Nothing was skipped.

1 wide water bodies (310.78 km²) were outlined from the land cover because the map has no closed outline for them, 1 of them a sea followed out to the far radius; 0 river lines were cut to what lies outside them.

Bluffs by the sea were steepened over 5.6 ha: the 30 m elevation model smears a cliff into a slope. Foot and top keep their heights.

Overrides: 0. Overrides that match nothing: 0.

## Data dates

| Source | Licence | Downloaded | Data as of |
|---|---|---|---|
| Meta and WRI High Resolution Canopy Height | CC BY 4.0 | 2026-12-15 |  |
| Copernicus DEM GLO-30 | Copernicus DEM licence (free, attribution) | 2026-12-15 |  |
| ESA WorldCover 10 m 2021 v200 | CC BY 4.0 | 2026-12-15 |  |
| OpenStreetMap, Geofabrik extract of Kazakhstan | ODbL 1.0 | 2026-12-15 | 2026-12-08T21:21:32Z |
| Overture Maps, buildings theme | ODbL 1.0 for the rows used (OpenStreetMap, Microsoft ML Buildings) | 2026-12-15 | 2026-11-18.0 |
