# kz_oskemen_strelka: data report

Written by `grgeo report` from the built geodatabase. Do not edit: rebuild and report again.

- Origin: 49.946403 N, 82.598158 E, ground 286.9 m above sea level
- Core: 1.102 km². Ring: 2.5 km radius. Far view: 12 km.
- Content hash: `81194f875c35575ea3eed9f917495937e5f4048273ba2f8833d7faffa60b34d4`

![preview](preview.png)

## Counts

| | In the Ring | Of them in the Core |
|---|---|---|
| Buildings | 5972 | 135 |
| Streets and paths (map ways) | 2794, 453.3 km | |
| Trees | 18605 | |
| Points (lamps, stops, towers, monuments) | 3015 | |
| Lines (power, rail, tram, fences) | 74 | |
| Water bodies | 23 | |
| Labels | 565 | |

## Buildings: where the height comes from

| Source | In the Ring | In the Core |
|---|---|---|
| Set by an override | 0 (0%) | 0 (0%) |
| Height on the map | 17 (0%) | 0 (0%) |
| Floors on the map | 450 (8%) | 42 (31%) |
| Height from Overture | 0 (0%) | 0 (0%) |
| Floors from Overture | 0 (0%) | 0 (0%) |
| Median of neighbours of the same kind | 347 (6%) | 1 (1%) |
| Default of its kind | 5158 (86%) | 92 (68%) |

- From the map: 3482 outlines. Added from Overture (not on the map): 2490.
- Overture outlines not used: 5332 already on the map, 0 from a dataset that is not accepted, 216 under the area limit, 48 too thin.
- By kit: private_house 4149, generic 1116, panel5 287, industrial 123, panel9 82, stalin 70, shop 69, public_soviet 66, religious_generic 7, office 3.

## Streets

- Width taken from: a mapped width 10 (0%); the lane count 158 (6%); the default of the class 2626 (94%).
- Named: 289 (10%) of 2794 ways. With a Kazakh name tag: 40. With a Russian name tag: 226. Unnamed carriageways: 1524.
- Bridges: 36. Tunnels: 6. Carriageway: 1.87 km². Medians: 25140 m².
- Steepest stretch of a carriageway: 21.3%; of a path or steps: 30.6%. Carriageways with a stretch over 15%: 19.
- 20 bridges were raised to clear what passes under them; the six raised most:
- Bridge `osm:w372950884` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.
- Bridge `osm:w1500323916` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.
- Bridge `osm:w1500323917` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.
- Bridge `osm:w182505123` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.
- Bridge `osm:w182505125` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.
- Bridge `osm:w263638418` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.

## Ground

- Built-up share of the Ring: 9.7%. Open ground (25 m from any building): 63.4%. Estimated from the low percentile (no open ground within 150 m): 0.1%.
- Share with real relief (smoothed over 30 m, not 80 m): 48.7%. Mean height removed under buildings: 0.8 m.

## Trees

- On the map: 335 single trees and 1015 along mapped rows. Detected in the canopy-height map: 17255. Stand-ins where the canopy map is empty: 0.
- Canopy map: 21.5% of the area is 3 m or taller.

## Landmarks

| Landmark | On the map | In the geodatabase |
|---|---|---|
| Strelka: Victory memorial with the stele | candidate `osm:n528535687` | not a building outline |
| Slavsky embankment | candidate `osm:n3212991865` | not a building outline |
| Republic Square | found `osm:w47859054` | not a building outline |
| Zhastar park with the ethnographic village | candidate `osm:w47859102` | building, 7.2 m (default of its kind) |
| City mosque with the blue dome | candidate `osm:w221358977` | building, 9.2 m (default of its kind) |
| Metallurgists' Palace of Culture | missing | no |

## Skipped or changed

2 items. Each is listed with its id and the reason.

- `osm:w47857044`: the name:ru is 123 characters long; ignored
- `osm:w47857292`: building:levels='0' is not a usable number; ignored

6 wide water bodies (2.42 km²) were outlined from the land cover because the map has no closed outline for them; 3 river lines were cut to what lies outside them.

2 water outlines are made of open pieces that leave the Ring and were not read as outlines; that water is drawn from the land cover instead: `osm:r17938614`, `osm:r2927893`.

Overrides: 0. Overrides that match nothing: 0.

## Data dates

| Source | Licence | Downloaded | Data as of |
|---|---|---|---|
| Meta and WRI High Resolution Canopy Height | CC BY 4.0 | 2026-12-15 |  |
| Copernicus DEM GLO-30 | Copernicus DEM licence (free, attribution) | 2026-12-15 |  |
| ESA WorldCover 10 m 2021 v200 | CC BY 4.0 | 2026-12-15 |  |
| OpenStreetMap, Geofabrik extract of Kazakhstan | ODbL 1.0 | 2026-12-15 | 2026-12-08T21:21:32Z |
| Overture Maps, buildings theme | ODbL 1.0 for the rows used (OpenStreetMap, Microsoft ML Buildings) | 2026-12-15 | 2026-11-18.0 |
