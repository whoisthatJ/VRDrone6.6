# kz_turkistan_azret_sultan: data report

Written by `grgeo report` from the built geodatabase. Do not edit: rebuild and report again.

- Origin: 43.297250 N, 68.271316 E, ground 214.7 m above sea level
- Core: 1.102 km². Ring: 2.5 km radius. Far view: 12 km.
- Content hash: `f9894ddec3ba1d7e3e799d13a3887e21c76e65417d1d8593291f476ef250e655`

![preview](preview.png)

## Counts

| | In the Ring | Of them in the Core |
|---|---|---|
| Buildings | 10121 | 142 |
| Streets and paths (map ways) | 1707, 491.1 km | |
| Trees | 15915 | |
| Points (lamps, stops, towers, monuments) | 2625 | |
| Lines (power, rail, tram, fences) | 8766 | |
| Water bodies | 6 | |
| Labels | 693 | |

## Buildings: where the height comes from

| Source | In the Ring | In the Core |
|---|---|---|
| Set by an override | 0 (0%) | 0 (0%) |
| Height on the map | 22 (0%) | 19 (13%) |
| Floors on the map | 108 (1%) | 39 (27%) |
| Height from Overture | 0 (0%) | 0 (0%) |
| Floors from Overture | 0 (0%) | 0 (0%) |
| Median of neighbours of the same kind | 428 (4%) | 42 (30%) |
| Default of its kind | 9563 (94%) | 42 (30%) |

- From the map: 10121 outlines. Added from Overture (not on the map): 0.
- Overture outlines not used: 14157 already on the map, 0 from a dataset that is not accepted, 0 under the area limit, 0 too thin.
- By kit: private_house 8319, generic 1682, panel5 44, historic_south 23, public_soviet 23, shop 22, religious_generic 7, industrial 1.

## Streets

- Width taken from: a mapped width 0 (0%); the lane count 22 (1%); the default of the class 1685 (99%).
- Named: 610 (36%) of 1707 ways. With a Kazakh name tag: 37. With a Russian name tag: 607. Unnamed carriageways: 411.
- Bridges: 0. Tunnels: 2. Carriageway: 2.21 km². Medians: 31862 m².
- Steepest stretch of a carriageway: 10.0%; of a path or steps: 12.8%. Carriageways with a stretch over 15%: 0.

## Ground

- Built-up share of the Ring: 10.4%. Open ground (25 m from any building): 41.8%. Estimated from the low percentile (no open ground within 150 m): 0.1%.
- Share with real relief (smoothed over 30 m, not 80 m): 4.8%. Mean height removed under buildings: 0.4 m.

## Trees

- On the map: 0 single trees and 0 along mapped rows. Detected in the canopy-height map: 15915. Stand-ins where the canopy map is empty: 0.
- Canopy map: 7.0% of the area is 3 m or taller.

## Landmarks

| Landmark | On the map | In the geodatabase |
|---|---|---|
| Mausoleum of Khoja Ahmed Yasawi | found `osm:w117854803` | building, 19.0 m (height on the map) |
| Citadel walls | missing | no |
| Rabia Sultan Begim mausoleum | found `osm:n1326669060` | not a building outline |
| Yesim Khan mausoleum | found `osm:n12805962299` | not a building outline |
| Hilvet underground mosque | found `osm:n936795464` | not a building outline |
| Kultobe settlement site | missing | no |
| Karavan-Saray complex | found `osm:n10570397858` | not a building outline |

## Skipped or changed

2 items. Each is listed with its id and the reason.

- `osm:w1032434097`: height='1' is not a usable number; ignored
- `osm:w1192948341`: building:levels='yes' is not a usable number; ignored

Overrides: 0. Overrides that match nothing: 0.

## Data dates

| Source | Licence | Downloaded | Data as of |
|---|---|---|---|
| Meta and WRI High Resolution Canopy Height | CC BY 4.0 | 2026-12-15 |  |
| Copernicus DEM GLO-30 | Copernicus DEM licence (free, attribution) | 2026-12-15 |  |
| ESA WorldCover 10 m 2021 v200 | CC BY 4.0 | 2026-12-15 |  |
| OpenStreetMap, Geofabrik extract of Kazakhstan | ODbL 1.0 | 2026-12-15 | 2026-12-08T21:21:32Z |
| Overture Maps, buildings theme | ODbL 1.0 for the rows used (OpenStreetMap, Microsoft ML Buildings) | 2026-12-15 | 2026-11-18.0 |
