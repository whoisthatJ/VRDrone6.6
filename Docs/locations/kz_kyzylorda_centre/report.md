# kz_kyzylorda_centre: data report

Written by `grgeo report` from the built geodatabase. Do not edit: rebuild and report again.

- Origin: 44.841451 N, 65.491146 E, ground 130.9 m above sea level
- Core: 1.102 km². Ring: 2.5 km radius. Far view: 12 km.
- Content hash: `87898eaaea38b70f1515834d30b83c43caec10303665982b94e1129e7bee1bff`

![preview](preview.png)

## Counts

| | In the Ring | Of them in the Core |
|---|---|---|
| Buildings | 16576 | 751 |
| Streets and paths (map ways) | 1677, 379.8 km | |
| Trees | 7087 | |
| Points (lamps, stops, towers, monuments) | 2602 | |
| Lines (power, rail, tram, fences) | 148 | |
| Water bodies | 34 | |
| Labels | 406 | |

## Buildings: where the height comes from

| Source | In the Ring | In the Core |
|---|---|---|
| Set by an override | 0 (0%) | 0 (0%) |
| Height on the map | 0 (0%) | 0 (0%) |
| Floors on the map | 370 (2%) | 33 (4%) |
| Height from Overture | 0 (0%) | 0 (0%) |
| Floors from Overture | 0 (0%) | 0 (0%) |
| Median of neighbours of the same kind | 1651 (10%) | 59 (8%) |
| Default of its kind | 14555 (88%) | 659 (88%) |

- From the map: 9184 outlines. Added from Overture (not on the map): 7392.
- Overture outlines not used: 12635 already on the map, 0 from a dataset that is not accepted, 294 under the area limit, 77 too thin.
- By kit: private_house 13897, generic 2335, panel5 218, public_soviet 48, shop 47, office 18, industrial 8, panel9 4, religious_generic 1.

## Streets

- Width taken from: a mapped width 8 (0%); the lane count 72 (4%); the default of the class 1597 (95%).
- Named: 344 (21%) of 1677 ways. With a Kazakh name tag: 1. With a Russian name tag: 33. Unnamed carriageways: 1126.
- Bridges: 12. Tunnels: 0. Carriageway: 1.99 km². Medians: 13955 m².
- Steepest stretch of a carriageway: 10.6%; of a path or steps: 8.2%. Carriageways with a stretch over 15%: 0.
- 7 bridges were raised to clear what passes under them; the six raised most:
- Bridge `osm:w1349512440` raised by 5.9 m to clear what passes under it; its approaches climb over 148 m.
- Bridge `osm:w398371318` raised by 5.5 m to clear what passes under it; its approaches climb over 138 m.
- Bridge `osm:w1525143039` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.
- Bridge `osm:w1572447226` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.
- Bridge `osm:w1572447227` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.
- Bridge `osm:w531185446` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.

## Ground

- Built-up share of the Ring: 16.4%. Open ground (25 m from any building): 46.4%. Estimated from the low percentile (no open ground within 150 m): 6.0%.
- Share with real relief (smoothed over 30 m, not 80 m): 5.7%. Mean height removed under buildings: 0.8 m.

## Trees

- On the map: 23 single trees and 8 along mapped rows. Detected in the canopy-height map: 7056. Stand-ins where the canopy map is empty: 0.
- Canopy map: 4.5% of the area is 3 m or taller.

## Landmarks

| Landmark | On the map | In the geodatabase |
|---|---|---|
| Aitbay mosque | missing | no |
| Railway station | found `osm:w452054205` | building, 8.4 m (default of its kind) |
| Central Square | missing | no |
| Syr Darya embankment and bridges | missing | no |
| Korkyt Ata monument | found `osm:w216733351` | not a building outline |
| Bekezhanov drama theatre | candidate `osm:w216733354` | building, 8.4 m (default of its kind) |
| Regional museum | found `osm:n5707416809` | not a building outline |
| City park | found `osm:w216750484` | not a building outline |

## Skipped or changed

Nothing was skipped.

2 wide water bodies (0.05 km²) were outlined from the land cover because the map has no closed outline for them; 1 river lines were cut to what lies outside them.

Overrides: 0. Overrides that match nothing: 0.

## Data dates

| Source | Licence | Downloaded | Data as of |
|---|---|---|---|
| Meta and WRI High Resolution Canopy Height | CC BY 4.0 | 2026-12-10 |  |
| Copernicus DEM GLO-30 | Copernicus DEM licence (free, attribution) | 2026-12-10 |  |
| ESA WorldCover 10 m 2021 v200 | CC BY 4.0 | 2026-12-10 |  |
| OpenStreetMap, Geofabrik extract of Kazakhstan | ODbL 1.0 | 2026-12-15 | 2026-12-08T21:21:32Z |
| Overture Maps, buildings theme | ODbL 1.0 for the rows used (OpenStreetMap, Microsoft ML Buildings) | 2026-12-10 | 2026-11-18.0 |
