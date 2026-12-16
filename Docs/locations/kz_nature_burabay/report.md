# kz_nature_burabay: data report

Written by `grgeo report` from the built geodatabase. Do not edit: rebuild and report again.

- Origin: 53.087634 N, 70.251642 E, ground 320.1 m above sea level
- Core: 4.000 km². Ring: 5.0 km radius. Far view: 50 km.
- Content hash: `ee2dc0a0db9aa0de405d6bd840e4b8c068f2955277c9217b78b0013b8ea4f127`

![preview](preview.png)

## Counts

| | In the Ring | Of them in the Core |
|---|---|---|
| Buildings | 2789 | 49 |
| Streets and paths (map ways) | 572, 301.4 km | |
| Trees | 41466 | |
| Points (lamps, stops, towers, monuments) | 620 | |
| Lines (power, rail, tram, fences) | 10 | |
| Water bodies | 20 | |
| Labels | 164 | |

## Buildings: where the height comes from

| Source | In the Ring | In the Core |
|---|---|---|
| Set by an override | 0 (0%) | 0 (0%) |
| Height on the map | 0 (0%) | 0 (0%) |
| Floors on the map | 232 (8%) | 0 (0%) |
| Height from Overture | 0 (0%) | 0 (0%) |
| Floors from Overture | 0 (0%) | 0 (0%) |
| Median of neighbours of the same kind | 1226 (44%) | 0 (0%) |
| Default of its kind | 1331 (48%) | 49 (100%) |

- From the map: 1313 outlines. Added from Overture (not on the map): 1476.
- Overture outlines not used: 1395 already on the map, 0 from a dataset that is not accepted, 98 under the area limit, 23 too thin.
- By kit: private_house 2396, generic 351, panel5 30, shop 5, public_soviet 2, religious_generic 2, industrial 1, office 1, panel9 1.

## Streets

- Width taken from: a mapped width 35 (6%); the lane count 1 (0%); the default of the class 536 (94%).
- Named: 67 (12%) of 572 ways. With a Kazakh name tag: 0. With a Russian name tag: 9. Unnamed carriageways: 304.
- Bridges: 7. Tunnels: 0. Carriageway: 0.84 km². Medians: 52 m².
- Steepest stretch of a carriageway: 29.0%; of a path or steps: 59.8%. Carriageways with a stretch over 15%: 20.
- Bridge `osm:w1169797605` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.
- Bridge `osm:w39578368` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.

## Ground

- Built-up share of the Ring: 1.0%. Open ground (25 m from any building): 96.7%. Estimated from the low percentile (no open ground within 150 m): 0.0%.
- Share with real relief (smoothed over 30 m, not 80 m): 63.6%. Mean height removed under buildings: -0.1 m.

- Added detail: the finished ground lies 1.50 m (RMS) from the elevation model over the Core at the model's own 30 m spacing (limit 3.0 m; 1.33 m before the detail; the worst of 1961 cells 8.9 m).
- Loose rocks: 5769. Rock towers placed by rule: 0. Bushes: 52.

## Trees

- On the map: 60 single trees and 0 along mapped rows. Detected in the canopy-height map: 41285. Stand-ins where the canopy map is empty: 69.
- Canopy map: 37.8% of the area is 3 m or taller.

## Landmarks

| Landmark | On the map | In the geodatabase |
|---|---|---|
| Zhumbaktas rock island | found `osm:n3054462312` | not a building outline |
| Okzhetpes cliff | found `osm:n915453717` | not a building outline |
| Bolektau viewpoint hill | found `osm:n494779360` | not a building outline |

## Skipped or changed

Nothing was skipped.

3 wide water bodies (20.04 km²) were outlined from the land cover because the map has no closed outline for them, 1 of them a sea followed out to the far radius; 1 river lines were cut to what lies outside them.

Bluffs by the sea were steepened over 78.7 ha: the 30 m elevation model smears a cliff into a slope. Foot and top keep their heights.

2 water outlines are made of open pieces that leave the Ring and were not read as outlines; that water is drawn from the land cover instead: `osm:r3284955`, `osm:r946588`.

Overrides: 0. Overrides that match nothing: 0.

## Data dates

| Source | Licence | Downloaded | Data as of |
|---|---|---|---|
| Meta and WRI High Resolution Canopy Height | CC BY 4.0 | 2026-12-15 |  |
| Copernicus DEM GLO-30 | Copernicus DEM licence (free, attribution) | 2026-12-15 |  |
| ESA WorldCover 10 m 2021 v200 | CC BY 4.0 | 2026-12-15 |  |
| OpenStreetMap, Geofabrik extract of Kazakhstan | ODbL 1.0 | 2026-12-15 | 2026-12-08T21:21:32Z |
| Overture Maps, buildings theme | ODbL 1.0 for the rows used (OpenStreetMap, Microsoft ML Buildings) | 2026-12-15 | 2026-11-18.0 |
