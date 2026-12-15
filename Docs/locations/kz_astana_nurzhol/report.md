# kz_astana_nurzhol: data report

Written by `grgeo report` from the built geodatabase. Do not edit: rebuild and report again.

- Origin: 51.129195 N, 71.425018 E, ground 348.3 m above sea level
- Core: 1.594 km². Ring: 2.5 km radius. Far view: 12 km.
- Content hash: `75c5481c5f46628283635da7252dab795fd591ff0dce0e32e4f588419d565d7c`

![preview](preview.png)

## Counts

| | In the Ring | Of them in the Core |
|---|---|---|
| Buildings | 5263 | 193 |
| Streets and paths (map ways) | 8716, 900.9 km | |
| Trees | 11158 | |
| Points (lamps, stops, towers, monuments) | 5037 | |
| Lines (power, rail, tram, fences) | 129 | |
| Water bodies | 90 | |
| Labels | 1099 | |

## Buildings: where the height comes from

| Source | In the Ring | In the Core |
|---|---|---|
| Set by an override | 0 (0%) | 0 (0%) |
| Height on the map | 53 (1%) | 15 (8%) |
| Floors on the map | 1394 (26%) | 83 (43%) |
| Height from Overture | 0 (0%) | 0 (0%) |
| Floors from Overture | 0 (0%) | 0 (0%) |
| Median of neighbours of the same kind | 1907 (36%) | 26 (13%) |
| Default of its kind | 1909 (36%) | 69 (36%) |

- From the map: 3331 outlines. Added from Overture (not on the map): 1932.
- Overture outlines not used: 4250 already on the map, 0 from a dataset that is not accepted, 89 under the area limit, 29 too thin.
- By kit: private_house 2894, generic 1332, modern_housing 705, public_soviet 143, office 85, shop 77, industrial 21, religious_generic 6.

## Streets

- Width taken from: a mapped width 17 (0%); the lane count 593 (7%); the default of the class 8106 (93%).
- Named: 878 (10%) of 8716 ways. With a Kazakh name tag: 556. With a Russian name tag: 851. Unnamed carriageways: 3062.
- Bridges: 68. Tunnels: 23. Carriageway: 2.94 km². Medians: 63206 m².
- Steepest stretch of a carriageway: 33.3%; of a path or steps: 26.3%. Carriageways with a stretch over 15%: 9.
- 24 bridges were raised to clear what passes under them; the six raised most:
- Bridge `osm:w1186145847` raised by 10.1 m to clear what passes under it; its approaches climb over 252 m.
- Bridge `osm:w1186145848` raised by 9.6 m to clear what passes under it; its approaches climb over 240 m.
- Bridge `osm:w1590771911` raised by 7.3 m to clear what passes under it; its approaches climb over 183 m.
- Bridge `osm:w409905000` raised by 7.3 m to clear what passes under it; its approaches climb over 183 m.
- Bridge `osm:w1539190726` raised by 7.0 m to clear what passes under it; its approaches climb over 176 m.
- Bridge `osm:w1106497260` raised by 7.0 m to clear what passes under it; its approaches climb over 176 m.

## Ground

- Built-up share of the Ring: 14.3%. Open ground (25 m from any building): 55.1%. Estimated from the low percentile (no open ground within 150 m): 1.3%.
- Share with real relief (smoothed over 30 m, not 80 m): 25.0%. Mean height removed under buildings: 0.6 m.

## Trees

- On the map: 337 single trees and 3446 along mapped rows. Detected in the canopy-height map: 7375. Stand-ins where the canopy map is empty: 0.
- Canopy map: 4.5% of the area is 3 m or taller.

## Landmarks

| Landmark | On the map | In the geodatabase |
|---|---|---|
| Baiterek tower | found `osm:w230401645` | building, 82.2 m (floors on the map) |
| Khan Shatyr | found `osm:w460703779` | building, 23.7 m (floors on the map) |
| Ak Orda | found `osm:w166198046` | building, 86.0 m (height on the map) |
| Nur-Astana mosque | candidate `osm:n14318817912` | not a building outline |
| Kazakhstan Central Concert Hall | found `osm:w1460537088` | building, 8.4 m (default of its kind) |
| Two golden towers framing Ak Orda | candidate `osm:w263617851` | building, 80.4 m (floors on the map) |
| KazMunayGas building with the arch | candidate `osm:n14092488634` | not a building outline |
| Northern Lights towers | found `osm:w230358850` | building, 7.2 m (default of its kind) |
| Boulevard fountains and sculptures | found `osm:w258753491` | not a building outline |

## Skipped or changed

6 items. Each is listed with its id and the reason.

- `osm:w1026285022`: building:levels='9 и12' is not a usable number; ignored
- `osm:w1089868521`: building:levels='18-22' is not a usable number; ignored
- `osm:w1135598215`: building:levels='ё' is not a usable number; ignored
- `osm:w1135598700`: building:levels='ё' is not a usable number; ignored
- `osm:w1161754595`: building:levels='Многофункциональный комплекс' is not a usable number; ignored
- `osm:w502046673`: the outline is smaller than 1 m²

9 water outlines are made of open pieces that leave the Ring and were not read as outlines; that water is drawn from the land cover instead: `osm:r21021892`, `osm:r21023631`, `osm:r3466340`, `osm:r3468477`, `osm:r3471455`, `osm:r3471456`, `osm:r3490440`, `osm:r3492434`, `osm:r8205731`.

Overrides: 0. Overrides that match nothing: 0.

## Data dates

| Source | Licence | Downloaded | Data as of |
|---|---|---|---|
| Meta and WRI High Resolution Canopy Height | CC BY 4.0 | 2026-12-14 |  |
| Copernicus DEM GLO-30 | Copernicus DEM licence (free, attribution) | 2026-12-14 |  |
| ESA WorldCover 10 m 2021 v200 | CC BY 4.0 | 2026-12-14 |  |
| OpenStreetMap, Geofabrik extract of Kazakhstan | ODbL 1.0 | 2026-12-15 | 2026-12-08T21:21:32Z |
| Overture Maps, buildings theme | ODbL 1.0 for the rows used (OpenStreetMap, Microsoft ML Buildings) | 2026-12-14 | 2026-11-18.0 |
