# kz_shymkent_centre: data report

Written by `grgeo report` from the built geodatabase. Do not edit: rebuild and report again.

- Origin: 42.307997 N, 69.598490 E, ground 523.3 m above sea level
- Core: 1.103 km². Ring: 2.5 km radius. Far view: 12 km.
- Content hash: `a7a432a2a1fc5dbcb68f73c8259a9c1e8fa6c9664dca76592990dd9ea982b85c`

![preview](preview.png)

## Counts

| | In the Ring | Of them in the Core |
|---|---|---|
| Buildings | 16860 | 402 |
| Streets and paths (map ways) | 3566, 559.3 km | |
| Trees | 11737 | |
| Points (lamps, stops, towers, monuments) | 4415 | |
| Lines (power, rail, tram, fences) | 163 | |
| Water bodies | 53 | |
| Labels | 874 | |

## Buildings: where the height comes from

| Source | In the Ring | In the Core |
|---|---|---|
| Set by an override | 0 (0%) | 0 (0%) |
| Height on the map | 17 (0%) | 0 (0%) |
| Floors on the map | 1081 (6%) | 170 (42%) |
| Height from Overture | 0 (0%) | 0 (0%) |
| Floors from Overture | 0 (0%) | 0 (0%) |
| Median of neighbours of the same kind | 2865 (17%) | 60 (15%) |
| Default of its kind | 12897 (76%) | 172 (43%) |

- From the map: 13366 outlines. Added from Overture (not on the map): 3494.
- Overture outlines not used: 18316 already on the map, 0 from a dataset that is not accepted, 134 under the area limit, 48 too thin.
- By kit: private_house 12668, generic 3637, panel5 364, shop 58, public_soviet 50, industrial 33, panel9 33, religious_generic 8, office 7, historic_south 2.

## Streets

- Width taken from: a mapped width 17 (0%); the lane count 150 (4%); the default of the class 3399 (95%).
- Named: 713 (20%) of 3566 ways. With a Kazakh name tag: 116. With a Russian name tag: 192. Unnamed carriageways: 1819.
- Bridges: 62. Tunnels: 22. Carriageway: 2.83 km². Medians: 28732 m².
- Steepest stretch of a carriageway: 36.6%; of a path or steps: 45.2%. Carriageways with a stretch over 15%: 14.
- 28 bridges were raised to clear what passes under them; the six raised most:
- Bridge `osm:w1413622066` raised by 5.0 m to clear what passes under it; its approaches climb over 126 m.
- Bridge `osm:w107899482` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.
- Bridge `osm:w108072148` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.
- Bridge `osm:w108072152` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.
- Bridge `osm:w108072154` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.
- Bridge `osm:w108072157` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.

## Ground

- Built-up share of the Ring: 21.8%. Open ground (25 m from any building): 33.3%. Estimated from the low percentile (no open ground within 150 m): 3.8%.
- Share with real relief (smoothed over 30 m, not 80 m): 71.1%. Mean height removed under buildings: 0.8 m.

## Trees

- On the map: 582 single trees and 246 along mapped rows. Detected in the canopy-height map: 10909. Stand-ins where the canopy map is empty: 0.
- Canopy map: 11.3% of the area is 3 m or taller.

## Landmarks

| Landmark | On the map | In the geodatabase |
|---|---|---|
| Ordabasy Square and monument | candidate `osm:w117814930` | building, 7.2 m (median of neighbours of the same kind) |
| Shymkala citadel complex | found `osm:n6723509585` | not a building outline |
| Independence Park, Shanyrak monument | found `osm:w1385590235` | not a building outline |
| Arbat pedestrian street | found `osm:n1476506563` | not a building outline |
| Al-Farabi Square | found `osm:w132442864` | not a building outline |
| Baidibek Bi monument | found `osm:n2619610870` | not a building outline |

## Skipped or changed

5 items. Each is listed with its id and the reason.

- `osm:r2658965.1`: a hole crosses the outline; the hole is ignored
- `osm:r2658965.1`: a hole lies outside the outline; the hole is ignored
- `osm:r2658965.2`: a hole crosses the outline; the hole is ignored
- `osm:r2658965.2`: a hole lies outside the outline; the hole is ignored
- `osm:w1230634791`: height='1' is not a usable number; ignored

21 water outlines are made of open pieces that leave the Ring and were not read as outlines; that water is drawn from the land cover instead: `osm:r1603645`, `osm:r1603646`, `osm:r1603647`, `osm:r1603648`, `osm:r1603649`, `osm:r1603650`, `osm:r1603651`, `osm:r1603652`, `osm:r1603654`, `osm:r1603655`, `osm:r1804637`, `osm:r1804641`, `osm:r19300127`, `osm:r19300131`, `osm:r19300132`, `osm:r19306988`, `osm:r19306989`, `osm:r19309564`, `osm:r19309719`, `osm:r19778706`.

Overrides: 0. Overrides that match nothing: 0.

## Data dates

| Source | Licence | Downloaded | Data as of |
|---|---|---|---|
| Meta and WRI High Resolution Canopy Height | CC BY 4.0 | 2026-12-14 |  |
| Copernicus DEM GLO-30 | Copernicus DEM licence (free, attribution) | 2026-12-14 |  |
| ESA WorldCover 10 m 2021 v200 | CC BY 4.0 | 2026-12-14 |  |
| OpenStreetMap, Geofabrik extract of Kazakhstan | ODbL 1.0 | 2026-12-15 | 2026-12-08T21:21:32Z |
| Overture Maps, buildings theme | ODbL 1.0 for the rows used (OpenStreetMap, Microsoft ML Buildings) | 2026-12-14 | 2026-11-18.0 |
