# kz_nature_charyn: data report

Written by `grgeo report` from the built geodatabase. Do not edit: rebuild and report again.

- Origin: 43.352700 N, 79.070749 E, ground 1004.2 m above sea level
- Core: 4.000 km². Ring: 5.0 km radius. Far view: 50 km.
- Content hash: `3cd7cc27feb8d651889cb4f9b494f66e01667c0af621285b632851c1bc3290b0`

![preview](preview.png)

## Counts

| | In the Ring | Of them in the Core |
|---|---|---|
| Buildings | 26 | 6 |
| Streets and paths (map ways) | 59, 52.2 km | |
| Trees | 4377 | |
| Points (lamps, stops, towers, monuments) | 1 | |
| Lines (power, rail, tram, fences) | 2 | |
| Water bodies | 8 | |
| Labels | 15 | |

## Buildings: where the height comes from

| Source | In the Ring | In the Core |
|---|---|---|
| Set by an override | 0 (0%) | 0 (0%) |
| Height on the map | 0 (0%) | 0 (0%) |
| Floors on the map | 0 (0%) | 0 (0%) |
| Height from Overture | 0 (0%) | 0 (0%) |
| Floors from Overture | 0 (0%) | 0 (0%) |
| Median of neighbours of the same kind | 0 (0%) | 0 (0%) |
| Default of its kind | 26 (100%) | 6 (100%) |

- From the map: 25 outlines. Added from Overture (not on the map): 1.
- Overture outlines not used: 26 already on the map, 0 from a dataset that is not accepted, 1 under the area limit, 0 too thin.
- By kit: private_house 25, generic 1.

## Streets

- Width taken from: a mapped width 1 (2%); the lane count 0 (0%); the default of the class 58 (98%).
- Named: 0 (0%) of 59 ways. With a Kazakh name tag: 0. With a Russian name tag: 0. Unnamed carriageways: 29.
- Bridges: 0. Tunnels: 0. Carriageway: 0.13 km². Medians: 0 m².
- Steepest stretch of a carriageway: 52.1%; of a path or steps: 121.8%. Carriageways with a stretch over 15%: 8.

## Ground

- Built-up share of the Ring: 0.0%. Open ground (25 m from any building): 100.0%. Estimated from the low percentile (no open ground within 150 m): 0.0%.
- Share with real relief (smoothed over 30 m, not 80 m): 86.1%. Mean height removed under buildings: 0.5 m.

- Added detail: the finished ground lies 2.82 m (RMS) from the elevation model over the Core at the model's own 30 m spacing (limit 3.0 m; 0.97 m before the detail; the worst of 3994 cells 18.2 m).
- Loose rocks: 6470. Rock towers placed by rule: 168. Bushes: 3869.

## Trees

- On the map: 0 single trees and 0 along mapped rows. Detected in the canopy-height map: 320. Stand-ins where the canopy map is empty: 188.
- Canopy map: 0.1% of the area is 3 m or taller.

## Landmarks

| Landmark | On the map | In the geodatabase |
|---|---|---|
| Towers and walls of the Valley of Castles | found `osm:w597165208` | not a building outline |
| Valley-floor trail down to the Charyn river | candidate `osm:n254028994` | not a building outline |

## Skipped or changed

Nothing was skipped.

Overrides: 0. Overrides that match nothing: 0.

## Data dates

| Source | Licence | Downloaded | Data as of |
|---|---|---|---|
| Meta and WRI High Resolution Canopy Height | CC BY 4.0 | 2026-12-15 |  |
| Copernicus DEM GLO-30 | Copernicus DEM licence (free, attribution) | 2026-12-15 |  |
| ESA WorldCover 10 m 2021 v200 | CC BY 4.0 | 2026-12-15 |  |
| OpenStreetMap, Geofabrik extract of Kazakhstan | ODbL 1.0 | 2026-12-15 | 2026-12-08T21:21:32Z |
| Overture Maps, buildings theme | ODbL 1.0 for the rows used (OpenStreetMap, Microsoft ML Buildings) | 2026-12-15 | 2026-11-18.0 |
