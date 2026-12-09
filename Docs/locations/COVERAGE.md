# Coverage of the open map at the 13 proposed locations (L0)

Written by `geo/l0/coverage.py`. Source: the Geofabrik extract of OpenStreetMap for Kazakhstan named in `geo/sources.lock.json`.
Counted inside the proposed Core (red on each proposal map) and the Ring around its centre.

| Location | Core, km² | Buildings in the Core | Buildings in the Ring | With floors or height | Streets (segments) | Named | With lanes or width | Street names | Mapped trees | Landmarks: named / on the map / to confirm / in the Core |
|---|---|---|---|---|---|---|---|---|---|---|
| [kz_kyzylorda_centre](kz_kyzylorda_centre/proposal.png) | 1.10 | 422 | 8514 | 4% | 483 | 61% | 14% | 182 | 23 | 8 / 4 / 1 / 3 |
| [kz_astana_nurzhol](kz_astana_nurzhol/proposal.png) | 1.59 | 132 | 2999 | 43% | 1171 | 68% | 47% | 125 | 355 | 9 / 6 / 3 / 4 |
| [kz_almaty_centre](kz_almaty_centre/proposal.png) | 1.10 | 536 | 6998 | 37% | 1245 | 78% | 57% | 165 | 1164 | 7 / 7 / 0 / 4 |
| [kz_shymkent_centre](kz_shymkent_centre/proposal.png) | 1.10 | 406 | 11896 | 9% | 924 | 65% | 16% | 267 | 582 | 6 / 5 / 1 / 3 |
| [kz_karaganda_centre](kz_karaganda_centre/proposal.png) | 1.10 | 99 | 5165 | 8% | 653 | 67% | 5% | 133 | 295 | 5 / 5 / 0 / 4 |
| [kz_aktobe_centre](kz_aktobe_centre/proposal.png) | 1.10 | 247 | 10538 | 27% | 646 | 71% | 45% | 162 | 514 | 4 / 4 / 0 / 4 |
| [kz_aktau_seafront](kz_aktau_seafront/proposal.png) | 1.10 | 157 | 2467 | 64% | 315 | 35% | 21% | 30 | 0 | 6 / 4 / 1 / 2 |
| [kz_oskemen_strelka](kz_oskemen_strelka/proposal.png) | 1.10 | 85 | 3180 | 13% | 409 | 57% | 33% | 85 | 344 | 6 / 1 / 4 / 2 |
| [kz_pavlodar_embankment](kz_pavlodar_embankment/proposal.png) | 1.10 | 428 | 6288 | 72% | 338 | 81% | 10% | 88 | 334 | 5 / 3 / 1 / 1 |
| [kz_turkistan_azret_sultan](kz_turkistan_azret_sultan/proposal.png) | 1.10 | 141 | 9272 | 1% | 681 | 74% | 2% | 212 | 0 | 7 / 5 / 0 / 4 |
| [kz_nature_charyn](kz_nature_charyn/proposal.png) | 4.00 | 6 | 25 | 0% | 1 | 0% | 0% | 0 | 0 | 2 / 1 / 1 / 2 |
| [kz_nature_burabay](kz_nature_burabay/proposal.png) | 4.00 | 33 | 1274 | 18% | 152 | 33% | 0% | 34 | 60 | 3 / 3 / 0 / 3 |
| [kz_nature_ile_alatau](kz_nature_ile_alatau/proposal.png) | 4.00 | 22 | 178 | 1% | 42 | 0% | 24% | 0 | 51 | 2 / 1 / 1 / 1 |


## Alternate cities

Centre = the map's own city point. Core = the 1 × 1 km square around it; Ring = 2.5 km.

| City | People (map) | Buildings in the central 1 km² | Buildings in the Ring | With floors or height | Streets | Named | With lanes or width | Mapped trees |
|---|---|---|---|---|---|---|---|---|
| Атырау (Атырау) | 323295 | 263 | 10431 | 57% | 594 | 83% | 18% | 85 |
| Семей (Семей) | 310456 | 272 | 7891 | 10% | 611 | 83% | 4% | 6 |
| Тараз (Тараз) | 431160 | 407 | 13187 | 4% | 638 | 86% | 5% | 0 |
| Костанай (Қостанай) | 268182 | 289 | 11389 | 4% | 490 | 78% | 15% | 343 |
| Уральск (Орал) | 256960 | 655 | 7388 | 10% | 573 | 85% | 24% | 73 |
| Петропавловск (Петропавл) | 222703 | 356 | 10572 | 7% | 629 | 89% | 15% | 62 |
| Талдыкорган (Талдықорған) | 169462 | 303 | 10513 | 2% | 506 | 65% | 2% | 2 |
| Кокшетау (Көкшетау) | 176849 | 366 | 7710 | 63% | 630 | 73% | 7% | 0 |
| Жезказган (Жезқазған) | 89283 | 145 | 2440 | 13% | 212 | 64% | 8% | 0 |
| Темиртау (Теміртау) | 171609 | 225 | 4286 | 65% | 384 | 59% | 4% | 51 |
| Экибастуз (Екібастұз) | 128551 | 175 | 4830 | 82% | 364 | 67% | 4% | 0 |

Alternate natural sites were not measured: the seed list gives them no coordinates.

## Landmarks not found, or to be confirmed by someone who knows the place

| Location | Landmark | State | What the map has |
|---|---|---|---|
| kz_kyzylorda_centre | Aitbay mosque | **not on the map** | No mosque of this name, and no mosque building at all, is mapped within 2 km of the centre. The nearest object tagged as a mosque (osm:w1162261946, unnamed, 2.2 km east) is unverified. |
| kz_kyzylorda_centre | Central Square | **not on the map** | No square is mapped. The city place node stands 150 m from the theatre. |
| kz_kyzylorda_centre | Syr Darya embankment and bridges | **not on the map** | The river is mapped; no embankment or promenade is. |
| kz_kyzylorda_centre | Bekezhanov drama theatre | to confirm | Mapped only as "Regional theatre". |
| kz_astana_nurzhol | Nur-Astana mosque | to confirm | Mapped under the name of Abu Nasr al-Farabi, where the Nur-Astana mosque is expected. A point, no outline linked. |
| kz_astana_nurzhol | Two golden towers framing Ak Orda | to confirm | "Altyn Orda", 22 floors; only one of the pair matched. |
| kz_astana_nurzhol | KazMunayGas building with the arch | to confirm | A point named KazMunayGas at the west end of the boulevard. |
| kz_shymkent_centre | Ordabasy Square and monument | to confirm | An area named "Ordabasy" with no type tag. |
| kz_aktau_seafront | Melovoy lighthouse on an apartment block roof | to confirm | A one-floor outline named "Lighthouse", 1.5 km south of the seed. The apartment block under it is not identified. |
| kz_aktau_seafront | MiG-21 monument | **not on the map** | Not mapped under any name tried. |
| kz_oskemen_strelka | Strelka: Victory memorial with the stele | to confirm | Only the district point "Strelka"; the memorial is not mapped by name. |
| kz_oskemen_strelka | Slavsky embankment | to confirm | The memorial to Slavsky; the embankment is not mapped by name. |
| kz_oskemen_strelka | Zhastar park with the ethnographic village | to confirm | The ethnographic museum; no park named Zhastar found. |
| kz_oskemen_strelka | City mosque with the blue dome | to confirm | Khalifa Altay mosque; another mosque (osm:w397388086) is as near. |
| kz_oskemen_strelka | Metallurgists' Palace of Culture | **not on the map** | Not mapped under any name tried. |
| kz_pavlodar_embankment | Irtysh embankment: central alley, stairs, fountains | **not on the map** | The river is mapped; the embankment is not named. |
| kz_pavlodar_embankment | Merchant houses of the old centre | to confirm | The Bagaev house-museum, one of the old houses. |
| kz_turkistan_azret_sultan | Citadel walls | **not on the map** | Not mapped under any name tried. |
| kz_turkistan_azret_sultan | Kultobe settlement site | **not on the map** | Not mapped under any name tried. |
| kz_nature_charyn | Valley-floor trail down to the Charyn river | to confirm | The viewpoint "by the river" at the trail's end. |
| kz_nature_ile_alatau | The lake and its dam | to confirm | The lake's spillway; the lake outline has no name on the map. |
