# kz_pavlodar_embankment: data report

Written by `grgeo report` from the built geodatabase. Do not edit: rebuild and report again.

- Origin: 52.286500 N, 76.962200 E, ground 138.9 m above sea level
- Core: 1.102 km². Ring: 2.5 km radius. Far view: 12 km.
- Content hash: `de3e04396deb18bb3b117575ef45fa08b53320e59baf679dc00b0e2e5a21604f`

![preview](preview.png)

## Counts

| | In the Ring | Of them in the Core |
|---|---|---|
| Buildings | 10948 | 531 |
| Streets and paths (map ways) | 3587, 518.3 km | |
| Trees | 14251 | |
| Points (lamps, stops, towers, monuments) | 3892 | |
| Lines (power, rail, tram, fences) | 256 | |
| Water bodies | 4 | |
| Labels | 747 | |

## Buildings: where the height comes from

| Source | In the Ring | In the Core |
|---|---|---|
| Set by an override | 0 (0%) | 0 (0%) |
| Height on the map | 197 (2%) | 53 (10%) |
| Floors on the map | 4627 (42%) | 184 (35%) |
| Height from Overture | 0 (0%) | 0 (0%) |
| Floors from Overture | 0 (0%) | 0 (0%) |
| Median of neighbours of the same kind | 3898 (36%) | 234 (44%) |
| Default of its kind | 2226 (20%) | 60 (11%) |

- From the map: 6701 outlines. Added from Overture (not on the map): 4247.
- Overture outlines not used: 7649 already on the map, 0 from a dataset that is not accepted, 206 under the area limit, 70 too thin.
- By kit: private_house 7233, generic 2233, panel5 459, shop 257, panel9 247, stalin 186, public_soviet 159, industrial 158, religious_generic 11, office 4, modern_housing 1.

## Streets

- Width taken from: a mapped width 8 (0%); the lane count 40 (1%); the default of the class 3539 (99%).
- Named: 324 (9%) of 3587 ways. With a Kazakh name tag: 160. With a Russian name tag: 184. Unnamed carriageways: 1915.
- Bridges: 7. Tunnels: 26. Carriageway: 2.28 km². Medians: 7171 m².
- Steepest stretch of a carriageway: 26.8%; of a path or steps: 33.1%. Carriageways with a stretch over 15%: 5.
- Bridge `osm:w37202651` raised by 5.5 m to clear what passes under it; its approaches climb over 138 m.
- Bridge `osm:w170209606` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.
- Bridge `osm:w42557316` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.
- Bridge `osm:w57955157` raised by 5.0 m to clear what passes under it; its approaches climb over 125 m.
- Bridge `osm:w58102557` raised by 5.0 m to clear what passes under it; its approaches climb over 124 m.

## Ground

- Built-up share of the Ring: 19.9%. Open ground (25 m from any building): 41.0%. Estimated from the low percentile (no open ground within 150 m): 3.4%.
- Share with real relief (smoothed over 30 m, not 80 m): 32.1%. Mean height removed under buildings: 0.6 m.

## Trees

- On the map: 207 single trees and 581 along mapped rows. Detected in the canopy-height map: 13463. Stand-ins where the canopy map is empty: 0.
- Canopy map: 8.0% of the area is 3 m or taller.

## Landmarks

| Landmark | On the map | In the geodatabase |
|---|---|---|
| Mashkhur Zhusup mosque | found `osm:w230503203` | not a building outline |
| Annunciation Cathedral | found `osm:w44639683` | building, 9.2 m (default of its kind) |
| Irtysh embankment: central alley, stairs, fountains | missing | no |
| Merchant houses of the old centre | candidate `osm:w786606129` | building, 4.2 m (floors on the map) |
| Obelisk of Glory | found `osm:n3608775783` | not a building outline |

## Skipped or changed

17 items. Each is listed with its id and the reason.

- `osm:w1359893274`: building:levels='0' is not a usable number; ignored
- `osm:w1538436711`: the outline is smaller than 1 m²
- `osm:w1538436712`: the outline is smaller than 1 m²
- `osm:w1538436713`: the outline is smaller than 1 m²
- `osm:w1538436714`: the outline is smaller than 1 m²
- `osm:w1538436715`: the outline is smaller than 1 m²
- `osm:w1538436716`: the outline is smaller than 1 m²
- `osm:w1538436717`: the outline is smaller than 1 m²
- `osm:w1538436718`: the outline is smaller than 1 m²
- `osm:w1538436719`: the outline is smaller than 1 m²
- `osm:w1538436720`: the outline is smaller than 1 m²
- `osm:w1538436721`: the outline is smaller than 1 m²
- `osm:w1544257737`: height='1' is not a usable number; ignored
- `osm:w1544257738`: height='1' is not a usable number; ignored
- `osm:w1544257739`: height='1' is not a usable number; ignored
- `osm:w1544257740`: height='1' is not a usable number; ignored
- `osm:w230503203`: the outline crosses itself

1 wide water bodies (0.89 km²) were outlined from the land cover because the map has no closed outline for them; 1 river lines were cut to what lies outside them.

Overrides: 0. Overrides that match nothing: 0.

## Data dates

| Source | Licence | Downloaded | Data as of |
|---|---|---|---|
| Meta and WRI High Resolution Canopy Height | CC BY 4.0 | 2026-12-15 |  |
| Copernicus DEM GLO-30 | Copernicus DEM licence (free, attribution) | 2026-12-15 |  |
| ESA WorldCover 10 m 2021 v200 | CC BY 4.0 | 2026-12-15 |  |
| OpenStreetMap, Geofabrik extract of Kazakhstan | ODbL 1.0 | 2026-12-15 | 2026-12-08T21:21:32Z |
| Overture Maps, buildings theme | ODbL 1.0 for the rows used (OpenStreetMap, Microsoft ML Buildings) | 2026-12-15 | 2026-11-18.0 |
