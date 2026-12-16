# kz_almaty_centre: data report

Written by `grgeo report` from the built geodatabase. Do not edit: rebuild and report again.

- Origin: 43.243350 N, 76.958116 E, ground 870.4 m above sea level
- Core: 1.103 km². Ring: 2.5 km radius. Far view: 12 km.
- Content hash: `34a1b9b7f492ab4dbe5c7d3bbf968d80369d595a04b3f50c2b6fecc827e51b02`

![preview](preview.png)

## Counts

| | In the Ring | Of them in the Core |
|---|---|---|
| Buildings | 11941 | 799 |
| Streets and paths (map ways) | 11731, 835.9 km | |
| Trees | 40482 | |
| Points (lamps, stops, towers, monuments) | 7517 | |
| Lines (power, rail, tram, fences) | 841 | |
| Water bodies | 356 | |
| Labels | 2329 | |

## Buildings: where the height comes from

| Source | In the Ring | In the Core |
|---|---|---|
| Set by an override | 0 (0%) | 0 (0%) |
| Height on the map | 900 (8%) | 142 (18%) |
| Floors on the map | 1910 (16%) | 117 (15%) |
| Height from Overture | 0 (0%) | 0 (0%) |
| Floors from Overture | 0 (0%) | 0 (0%) |
| Median of neighbours of the same kind | 1816 (15%) | 173 (22%) |
| Default of its kind | 7315 (61%) | 367 (46%) |

- From the map: 7588 outlines. Added from Overture (not on the map): 4353.
- Overture outlines not used: 9023 already on the map, 0 from a dataset that is not accepted, 192 under the area limit, 51 too thin.
- By kit: private_house 7485, generic 1807, panel5 553, stalin 552, public_soviet 425, shop 377, panel9 357, office 234, modern_housing 90, industrial 60, religious_generic 16.

## Streets

- Width taken from: a mapped width 69 (1%); the lane count 807 (7%); the default of the class 10855 (93%).
- Named: 1194 (10%) of 11731 ways. With a Kazakh name tag: 920. With a Russian name tag: 1186. Unnamed carriageways: 3307.
- Bridges: 86. Tunnels: 150. Carriageway: 2.75 km². Medians: 58195 m².
- Steepest stretch of a carriageway: 48.5%; of a path or steps: 67.3%. Carriageways with a stretch over 15%: 175.
- 35 bridges were raised to clear what passes under them; the six raised most:
- Bridge `osm:r3076212.1` raised by 5.8 m to clear what passes under it; its approaches climb over 145 m.
- Bridge `osm:w1421691818` raised by 5.2 m to clear what passes under it; its approaches climb over 131 m.
- Bridge `osm:w359717708` raised by 5.1 m to clear what passes under it; its approaches climb over 128 m.
- Bridge `osm:w209047512` raised by 5.0 m to clear what passes under it; its approaches climb over 126 m.
- Bridge `osm:w1546906166` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.
- Bridge `osm:w1068946498` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.

## Ground

- Built-up share of the Ring: 19.3%. Open ground (25 m from any building): 42.4%. Estimated from the low percentile (no open ground within 150 m): 0.8%.
- Share with real relief (smoothed over 30 m, not 80 m): 94.6%. Mean height removed under buildings: 1.2 m.

## Trees

- On the map: 1094 single trees and 12916 along mapped rows. Detected in the canopy-height map: 26472. Stand-ins where the canopy map is empty: 0.
- Canopy map: 33.7% of the area is 3 m or taller.

## Landmarks

| Landmark | On the map | In the geodatabase |
|---|---|---|
| Hotel Kazakhstan | found `osm:n11224254312` | not a building outline |
| Palace of the Republic | found `osm:w53280121` | building, 11.1 m (floors on the map) |
| Abay Square and monument | found `osm:w1044463462` | not a building outline |
| Kok-Tobe cable car | found `osm:w51155893` | building, 12.0 m (height on the map) |
| Independence Monument, Republic Square | found `osm:w334078355` | not a building outline |
| Central State Museum | found `osm:w444574821` | building, 12.0 m (height on the map) |
| Kok-Tobe TV tower | found `osm:n12220661357` | not a building outline |

## Skipped or changed

12 items. Each is listed with its id and the reason.

- `osm:r10060169`: the outline crosses itself
- `osm:r20039570.1`: a hole lies outside the outline; the hole is ignored
- `osm:r9304048`: a hole crosses the outline; the hole is ignored
- `osm:w1309393092`: width='1.5 ft' is not a usable number; ignored
- `osm:w1309393096`: width='2 ft' is not a usable number; ignored
- `osm:w1309393104`: width='2 ft' is not a usable number; ignored
- `osm:w1420967946`: height='1' is not a usable number; ignored
- `osm:w1456473539`: height='1' is not a usable number; ignored
- `osm:w1459001152`: the outline is smaller than 1 m²
- `osm:w236481175`: width='0.7' is not a usable number; ignored
- `osm:w50304651`: height='0' is not a usable number; ignored
- `osm:w50568014`: height='1' is not a usable number; ignored

Overrides: 0. Overrides that match nothing: 0.

## Data dates

| Source | Licence | Downloaded | Data as of |
|---|---|---|---|
| Meta and WRI High Resolution Canopy Height | CC BY 4.0 | 2026-12-10 |  |
| Copernicus DEM GLO-30 | Copernicus DEM licence (free, attribution) | 2026-12-10 |  |
| ESA WorldCover 10 m 2021 v200 | CC BY 4.0 | 2026-12-10 |  |
| OpenStreetMap, Geofabrik extract of Kazakhstan | ODbL 1.0 | 2026-12-15 | 2026-12-08T21:21:32Z |
| Overture Maps, buildings theme | ODbL 1.0 for the rows used (OpenStreetMap, Microsoft ML Buildings) | 2026-12-10 | 2026-11-18.0 |
