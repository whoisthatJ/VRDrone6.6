# kz_nature_ile_alatau: data report

Written by `grgeo report` from the built geodatabase. Do not edit: rebuild and report again.

- Origin: 43.056451 N, 76.985614 E, ground 2508.5 m above sea level
- Core: 4.000 km². Ring: 5.0 km radius. Far view: 50 km.
- Content hash: `a1fbdae190afdf64d684166bd3dee81e9efec63152623102c9f87c42fac40b0f`

![preview](preview.png)

## Counts

| | In the Ring | Of them in the Core |
|---|---|---|
| Buildings | 235 | 31 |
| Streets and paths (map ways) | 284, 148.2 km | |
| Trees | 27508 | |
| Points (lamps, stops, towers, monuments) | 681 | |
| Lines (power, rail, tram, fences) | 39 | |
| Water bodies | 137 | |
| Labels | 99 | |

## Buildings: where the height comes from

| Source | In the Ring | In the Core |
|---|---|---|
| Set by an override | 0 (0%) | 0 (0%) |
| Height on the map | 0 (0%) | 0 (0%) |
| Floors on the map | 1 (0%) | 0 (0%) |
| Height from Overture | 0 (0%) | 0 (0%) |
| Floors from Overture | 0 (0%) | 0 (0%) |
| Median of neighbours of the same kind | 0 (0%) | 0 (0%) |
| Default of its kind | 234 (100%) | 31 (100%) |

- From the map: 179 outlines. Added from Overture (not on the map): 56.
- Overture outlines not used: 209 already on the map, 0 from a dataset that is not accepted, 7 under the area limit, 2 too thin.
- By kit: private_house 191, generic 42, industrial 2.

## Streets

- Width taken from: a mapped width 10 (4%); the lane count 5 (2%); the default of the class 269 (95%).
- Named: 26 (9%) of 284 ways. With a Kazakh name tag: 13. With a Russian name tag: 24. Unnamed carriageways: 114.
- Bridges: 27. Tunnels: 0. Carriageway: 0.21 km². Medians: 0 m².
- Steepest stretch of a carriageway: 49.8%; of a path or steps: 134.2%. Carriageways with a stretch over 15%: 57.
- 16 bridges were raised to clear what passes under them; the six raised most:
- Bridge `osm:w1315111828` raised by 5.7 m to clear what passes under it; its approaches climb over 142 m.
- Bridge `osm:w1383982323` raised by 5.5 m to clear what passes under it; its approaches climb over 137 m.
- Bridge `osm:w1060437877` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.
- Bridge `osm:w1089042302` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.
- Bridge `osm:w1202852269` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.
- Bridge `osm:w1327475327` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.

## Ground

- Built-up share of the Ring: 0.1%. Open ground (25 m from any building): 99.6%. Estimated from the low percentile (no open ground within 150 m): 0.0%.
- Share with real relief (smoothed over 30 m, not 80 m): 99.4%. Mean height removed under buildings: 0.9 m.

- Added detail: the finished ground lies 0.70 m (RMS) from the elevation model over the Core at the model's own 30 m spacing (limit 3.0 m; 0.69 m before the detail; the worst of 2995 cells 3.6 m).
- Loose rocks: 3801. Rock towers placed by rule: 0. Bushes: 1009.

## Trees

- On the map: 52 single trees and 0 along mapped rows. Detected in the canopy-height map: 25094. Stand-ins where the canopy map is empty: 1353.
- Canopy map: 11.0% of the area is 3 m or taller.

## Landmarks

| Landmark | On the map | In the geodatabase |
|---|---|---|
| The lake and its dam | candidate `osm:w230016459` | not a building outline |
| The peak above the lake | found `osm:n1740533443` | not a building outline |

## Skipped or changed

13 items. Each is listed with its id and the reason.

- `osm:r17168288.2`: a hole crosses the outline; the hole is ignored
- `osm:r17168288.2`: a hole crosses the outline; the hole is ignored
- `osm:r17168288.2`: a hole crosses the outline; the hole is ignored
- `osm:r17168288.2`: a hole crosses the outline; the hole is ignored
- `osm:w1368422058`: the outline is smaller than 1 m²
- `osm:w1368422247`: width='.8' is not a usable number; ignored
- `osm:w1368425844`: width='.6' is not a usable number; ignored
- `osm:w1379887306`: height='0' is not a usable number; ignored
- `osm:w1416085521`: width='0.5' is not a usable number; ignored
- `osm:w1416085523`: width='0.5' is not a usable number; ignored
- `osm:w1417200627`: width='0.2' is not a usable number; ignored
- `osm:w292155459`: width='0.6' is not a usable number; ignored
- `osm:w292155460`: width='0.5' is not a usable number; ignored

1 wide water bodies (0.75 km²) were outlined from the land cover because the map has no closed outline for them; 4 river lines were cut to what lies outside them.

1 water outlines are made of open pieces that leave the Ring and were not read as outlines; that water is drawn from the land cover instead: `osm:r3427772`.

Overrides: 0. Overrides that match nothing: 0.

## Data dates

| Source | Licence | Downloaded | Data as of |
|---|---|---|---|
| Meta and WRI High Resolution Canopy Height | CC BY 4.0 | 2026-12-15 |  |
| Copernicus DEM GLO-30 | Copernicus DEM licence (free, attribution) | 2026-12-15 |  |
| ESA WorldCover 10 m 2021 v200 | CC BY 4.0 | 2026-12-15 |  |
| OpenStreetMap, Geofabrik extract of Kazakhstan | ODbL 1.0 | 2026-12-15 | 2026-12-08T21:21:32Z |
| Overture Maps, buildings theme | ODbL 1.0 for the rows used (OpenStreetMap, Microsoft ML Buildings) | 2026-12-15 | 2026-11-18.0 |
