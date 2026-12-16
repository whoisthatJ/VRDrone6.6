# kz_aktobe_centre: data report

Written by `grgeo report` from the built geodatabase. Do not edit: rebuild and report again.

- Origin: 50.284943 N, 57.189643 E, ground 210.8 m above sea level
- Core: 1.103 km². Ring: 2.5 km radius. Far view: 12 km.
- Content hash: `7dd902ba28ab902930cef95c8b49e36d78810e21fb1877589b8f336d6f647b8a`

![preview](preview.png)

## Counts

| | In the Ring | Of them in the Core |
|---|---|---|
| Buildings | 17514 | 274 |
| Streets and paths (map ways) | 4445, 600.9 km | |
| Trees | 9038 | |
| Points (lamps, stops, towers, monuments) | 3545 | |
| Lines (power, rail, tram, fences) | 772 | |
| Water bodies | 16 | |
| Labels | 1145 | |

## Buildings: where the height comes from

| Source | In the Ring | In the Core |
|---|---|---|
| Set by an override | 0 (0%) | 0 (0%) |
| Height on the map | 102 (1%) | 40 (15%) |
| Floors on the map | 2949 (17%) | 177 (65%) |
| Height from Overture | 0 (0%) | 0 (0%) |
| Floors from Overture | 0 (0%) | 0 (0%) |
| Median of neighbours of the same kind | 4153 (24%) | 24 (9%) |
| Default of its kind | 10310 (59%) | 33 (12%) |

- From the map: 11314 outlines. Added from Overture (not on the map): 6200.
- Overture outlines not used: 13730 already on the map, 0 from a dataset that is not accepted, 387 under the area limit, 101 too thin.
- By kit: private_house 11878, generic 3864, panel5 523, shop 391, panel9 291, industrial 276, public_soviet 218, religious_generic 36, office 35, modern_housing 9.

## Streets

- Width taken from: a mapped width 22 (0%); the lane count 316 (7%); the default of the class 4107 (92%).
- Named: 528 (12%) of 4445 ways. With a Kazakh name tag: 282. With a Russian name tag: 521. Unnamed carriageways: 2090.
- Bridges: 46. Tunnels: 41. Carriageway: 2.46 km². Medians: 12858 m².
- Steepest stretch of a carriageway: 15.8%; of a path or steps: 14.0%. Carriageways with a stretch over 15%: 1.
- 28 bridges were raised to clear what passes under them; the six raised most:
- Bridge `osm:w557318587` raised by 5.1 m to clear what passes under it; its approaches climb over 128 m.
- Bridge `osm:w696300700` raised by 5.1 m to clear what passes under it; its approaches climb over 126 m.
- Bridge `osm:w555723731` raised by 5.0 m to clear what passes under it; its approaches climb over 126 m.
- Bridge `osm:w169522503` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.
- Bridge `osm:w169522507` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.
- Bridge `osm:w169522566` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.

## Ground

- Built-up share of the Ring: 20.3%. Open ground (25 m from any building): 38.2%. Estimated from the low percentile (no open ground within 150 m): 6.6%.
- Share with real relief (smoothed over 30 m, not 80 m): 17.0%. Mean height removed under buildings: 0.6 m.

## Trees

- On the map: 486 single trees and 153 along mapped rows. Detected in the canopy-height map: 8399. Stand-ins where the canopy map is empty: 0.
- Canopy map: 4.4% of the area is 3 m or taller.

## Landmarks

| Landmark | On the map | In the geodatabase |
|---|---|---|
| Nur Gasyr mosque | found `osm:w1450644503` | building, 5.2 m (floors on the map) |
| St Nicholas Cathedral | found `osm:w1451577783` | building, 9.2 m (median of neighbours of the same kind) |
| Shanyrak ensemble, Unity and Accord boulevard | found `osm:w1464071876` | not a building outline |
| First President's Park with the fountain | found `osm:w1462090795` | not a building outline |

## Skipped or changed

20 items. Each is listed with its id and the reason.

- `osm:w1451553206`: height='0.5' is not a usable number; ignored
- `osm:w1451959393`: height='1' is not a usable number; ignored
- `osm:w1452300941`: the outline is smaller than 1 m²
- `osm:w1452300942`: the outline is smaller than 1 m²
- `osm:w1452300943`: the outline is smaller than 1 m²
- `osm:w1452300944`: the outline is smaller than 1 m²
- `osm:w1452300945`: the outline is smaller than 1 m²
- `osm:w1452300946`: the outline is smaller than 1 m²
- `osm:w1452300947`: the outline is smaller than 1 m²
- `osm:w1452300948`: the outline is smaller than 1 m²
- `osm:w1452300949`: the outline is smaller than 1 m²
- `osm:w1452300950`: the outline is smaller than 1 m²
- `osm:w1452300951`: the outline is smaller than 1 m²
- `osm:w1452300953`: the outline is smaller than 1 m²
- `osm:w1453908896`: the outline is smaller than 1 m²
- `osm:w1453908897`: the outline is smaller than 1 m²
- `osm:w1453908898`: the outline is smaller than 1 m²
- `osm:w1453908899`: the outline is smaller than 1 m²
- `osm:w234559936`: the name:ru is 132 characters long; ignored
- `osm:w556291701`: width='0.6' is not a usable number; ignored

Overrides: 0. Overrides that match nothing: 0.

## Data dates

| Source | Licence | Downloaded | Data as of |
|---|---|---|---|
| Meta and WRI High Resolution Canopy Height | CC BY 4.0 | 2026-12-15 |  |
| Copernicus DEM GLO-30 | Copernicus DEM licence (free, attribution) | 2026-12-15 |  |
| ESA WorldCover 10 m 2021 v200 | CC BY 4.0 | 2026-12-15 |  |
| OpenStreetMap, Geofabrik extract of Kazakhstan | ODbL 1.0 | 2026-12-15 | 2026-12-08T21:21:32Z |
| Overture Maps, buildings theme | ODbL 1.0 for the rows used (OpenStreetMap, Microsoft ML Buildings) | 2026-12-15 | 2026-11-18.0 |
