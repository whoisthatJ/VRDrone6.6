# kz_karaganda_centre: data report

Written by `grgeo report` from the built geodatabase. Do not edit: rebuild and report again.

- Origin: 49.805393 N, 73.081246 E, ground 531.6 m above sea level
- Core: 1.103 km². Ring: 2.5 km radius. Far view: 12 km.
- Content hash: `b9dfc4aa2884e5b3bd49acb6ab7fc3f4eb1b9d164e14db07321e251fcde97d36`

![preview](preview.png)

## Counts

| | In the Ring | Of them in the Core |
|---|---|---|
| Buildings | 10361 | 150 |
| Streets and paths (map ways) | 3263, 491.6 km | |
| Trees | 16372 | |
| Points (lamps, stops, towers, monuments) | 3389 | |
| Lines (power, rail, tram, fences) | 161 | |
| Water bodies | 20 | |
| Labels | 742 | |

## Buildings: where the height comes from

| Source | In the Ring | In the Core |
|---|---|---|
| Set by an override | 0 (0%) | 0 (0%) |
| Height on the map | 2 (0%) | 0 (0%) |
| Floors on the map | 416 (4%) | 37 (25%) |
| Height from Overture | 0 (0%) | 0 (0%) |
| Floors from Overture | 0 (0%) | 0 (0%) |
| Median of neighbours of the same kind | 724 (7%) | 17 (11%) |
| Default of its kind | 9219 (89%) | 96 (64%) |

- From the map: 5757 outlines. Added from Overture (not on the map): 4604.
- Overture outlines not used: 9065 already on the map, 0 from a dataset that is not accepted, 256 under the area limit, 73 too thin.
- By kit: private_house 6757, generic 3255, panel5 119, stalin 115, public_soviet 39, shop 26, industrial 19, panel9 19, office 10, religious_generic 2.

## Streets

- Width taken from: a mapped width 2 (0%); the lane count 39 (1%); the default of the class 3222 (99%).
- Named: 520 (16%) of 3263 ways. With a Kazakh name tag: 3. With a Russian name tag: 444. Unnamed carriageways: 1757.
- Bridges: 10. Tunnels: 9. Carriageway: 2.25 km². Medians: 6386 m².
- Steepest stretch of a carriageway: 16.6%; of a path or steps: 20.6%. Carriageways with a stretch over 15%: 2.
- 9 bridges were raised to clear what passes under them; the six raised most:
- Bridge `osm:w113812009` raised by 6.5 m to clear what passes under it; its approaches climb over 162 m.
- Bridge `osm:w1420691601` raised by 6.5 m to clear what passes under it; its approaches climb over 162 m.
- Bridge `osm:w59837653` raised by 6.4 m to clear what passes under it; its approaches climb over 160 m.
- Bridge `osm:w1420691602` raised by 6.3 m to clear what passes under it; its approaches climb over 158 m.
- Bridge `osm:w294967459` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.
- Bridge `osm:w429998306` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.

## Ground

- Built-up share of the Ring: 17.1%. Open ground (25 m from any building): 41.2%. Estimated from the low percentile (no open ground within 150 m): 0.7%.
- Share with real relief (smoothed over 30 m, not 80 m): 42.5%. Mean height removed under buildings: 1.0 m.

## Trees

- On the map: 295 single trees and 201 along mapped rows. Detected in the canopy-height map: 15876. Stand-ins where the canopy map is empty: 0.
- Canopy map: 17.3% of the area is 3 m or taller.

## Landmarks

| Landmark | On the map | In the geodatabase |
|---|---|---|
| Miners' Palace of Culture | found `osm:n984747882` | not a building outline |
| Miner's Glory monument | found `osm:n739825968` | not a building outline |
| Central Park with the lake | found `osm:w71245565` | not a building outline |
| Karaganda hotel | found `osm:n2102325399` | not a building outline |
| Independence Stele | found `osm:n738468485` | not a building outline |

## Skipped or changed

Nothing was skipped.

1 wide water bodies (0.12 km²) were outlined from the land cover because the map has no closed outline for them; 0 river lines were cut to what lies outside them.

2 water outlines are made of open pieces that leave the Ring and were not read as outlines; that water is drawn from the land cover instead: `osm:r1272414`, `osm:r5525141`.

Overrides: 0. Overrides that match nothing: 0.

## Data dates

| Source | Licence | Downloaded | Data as of |
|---|---|---|---|
| Meta and WRI High Resolution Canopy Height | CC BY 4.0 | 2026-12-15 |  |
| Copernicus DEM GLO-30 | Copernicus DEM licence (free, attribution) | 2026-12-15 |  |
| ESA WorldCover 10 m 2021 v200 | CC BY 4.0 | 2026-12-15 |  |
| OpenStreetMap, Geofabrik extract of Kazakhstan | ODbL 1.0 | 2026-12-15 | 2026-12-08T21:21:32Z |
| Overture Maps, buildings theme | ODbL 1.0 for the rows used (OpenStreetMap, Microsoft ML Buildings) | 2026-12-15 | 2026-11-18.0 |
