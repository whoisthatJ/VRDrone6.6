# The map against the places: acceptance tests 2 to 6

Written by `grgeo accept`. Do not edit: run it again. It reads the OpenStreetMap extract with code of its own and measures the
geodatabases that the scenes are generated from (not the scenes themselves: the Unity tests cover that step).

| City | Core, km² | Streets in the Core | Missing | Points within 1.5 m | Names compared | Differing | Building outlines | Within 1 m | Buildings with a mapped height or floors | Tunnels left out |
|---|---|---|---|---|---|---|---|---|---|---|
| kz_aktau_seafront | 1.10 | 176 | 0 | 100.0% | 29 | 0 | 153 | 153 | 60% | 0 |
| kz_aktobe_centre | 1.10 | 146 | 0 | 100.0% | 26 | 0 | 138 | 138 | 78% | 0 |
| kz_almaty_centre | 1.10 | 186 | 0 | 100.0% | 76 | 0 | 388 | 388 | 33% | 0 |
| kz_astana_nurzhol | 1.59 | 210 | 0 | 100.0% | 59 | 0 | 94 | 94 | 54% | 3 |
| kz_karaganda_centre | 1.10 | 104 | 0 | 100.0% | 19 | 0 | 99 | 99 | 25% | 0 |
| kz_kyzylorda_centre | 1.10 | 158 | 0 | 100.0% | 54 | 0 | 421 | 421 | 4% | 0 |
| kz_oskemen_strelka | 1.10 | 64 | 0 | 100.0% | 8 | 0 | 86 | 86 | 31% | 0 |
| kz_pavlodar_embankment | 1.10 | 151 | 0 | 100.0% | 24 | 0 | 371 | 371 | 45% | 0 |
| kz_shymkent_centre | 1.10 | 190 | 0 | 100.0% | 78 | 0 | 408 | 408 | 43% | 0 |
| kz_turkistan_azret_sultan | 1.10 | 56 | 0 | 100.0% | 18 | 0 | 130 | 130 | 41% | 0 |

Streets: every class down to residential, pedestrian and living streets, and service roads longer than 30 m. A name counts as the
same when both the Kazakh and the Russian one are the map's own, or its plain name where the map has no such tag.

- `kz_aktau_seafront`: passed
- `kz_aktobe_centre`: passed
- `kz_almaty_centre`: passed
- `kz_astana_nurzhol`: passed
- `kz_karaganda_centre`: passed
- `kz_kyzylorda_centre`: passed
- `kz_oskemen_strelka`: passed
- `kz_pavlodar_embankment`: passed
- `kz_shymkent_centre`: passed
- `kz_turkistan_azret_sultan`: passed
