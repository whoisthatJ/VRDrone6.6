# Rights register for the location landmarks

## What this is

This register lists every landmark named in `geo/locations.seed.yaml` (the ten cities, the Astana skyline items, the Almaty alternative core and the three natural sites) with the year it was built, its author(s) and the author's year of death, as far as Wikipedia (Russian, Kazakh, English) and Wikidata state them. It exists because the simulator will contain hand-modelled copies of these objects.

- **Rule of thumb.** Kazakhstan has no freedom of panorama for commercial use, and copyright lasts for the author's life plus 70 years. In 2026 this means: works whose authors died in **1955 or earlier** are free.
- **Soviet-era works** are treated as protected until somebody checks them. Many of their authors died after 1955 or are still alive.
- **This is a risk flag, not legal advice.** The status column only sorts the objects by risk. A lawyer must confirm anything that matters.
- **"Decision" and "Permission document" are filled in by the project owner.** On 16 December 2026 the owner, told that the law has no exception for copies of protected architecture and that no permission is on file, chose **faithful copies** for the protected buildings and monuments; their rows say "approved", and a permission is still needed before the product is released. Later the same day the owner, asked whether the statues of people that stand on these monuments should be modelled too, answered **"Add the statues"**: the warrior and the child on a foal (Independence Monument, Almaty), the woman (Ordabasy, Shymkent), the six figures of the Miners' Palace and the two miners of Miner's Glory (Karaganda). Their authors' rights are the same open question: a permission is needed before release. State symbols, monuments that are a statue of a named person (their rows say "to decide") and rows whose status is `unknown` were not part of either question and stay undecided. The tables have no "Permission document" column yet; add the document reference next to the decision when one exists.
- **Nothing here is guessed.** Where the sources do not give a fact, the cell says "not found". Research date: 9–10 December 2026.

### Status values

| Status | Meaning |
|---|---|
| `free (old)` | Author died in 1955 or earlier, or built before 1917 with no known later author |
| `natural` | Natural object, no copyright |
| `protected (modern)` | Built after 1991; permission of the rights holder is needed for a faithful copy |
| `protected until checked (Soviet)` | Built 1917–1991; treat as protected until checked |
| `unknown` | The sources do not give enough to classify the object |

### How to read the Source column

`ru:Title` means `https://ru.wikipedia.org/wiki/Title`, `en:Title` and `kk:Title` likewise for the English and Kazakh Wikipedia, and `wd:Q…` means `https://www.wikidata.org/wiki/Q…`. "d." = year of death. "nf" in a list of names = death year not found.

Four list pages are used often and are shortened:

- **KZO list** = `ru:Памятники истории и культуры местного значения Кызылординской области`
- **PVL list** = `ru:Памятники истории и культуры местного значения Павлодарской области`
- **KRG list** = `ru:Памятники истории и культуры местного значения Караганды`
- **SHY list** = `ru:Памятники Шымкента`

---

## Kyzylorda — `kz_kyzylorda_centre`

| Landmark (en / ru) | Tier | Type | Built | Author(s) and year of death | Wikidata id | Status | Who to ask | Decision | Source |
|---|---|---|---|---|---|---|---|---|---|
| Aitbay mosque / Мечеть Айтбая | A | building | 1878 | Master builders Yskak and Kamal from Aulie-Ata (death years not found). Paid for by townspeople, led by the merchant Aitbay Baltabayev | Q4292316 | `free (old)` | not found (working mosque; state-protected monument of republican significance since 1982) | approved: free (old), faithful | ru:Мечеть Айтбая; kk:Айтбай мешіті |
| Railway station / Железнодорожный вокзал | A | building | First building 1905 (one storey). A second, three-storey building was built in 1969 | not found | Q97547153 | `free (old)` — for the 1905 building only. The 1969 building would be `protected until checked (Soviet)` | Kazakhstan Temir Zholy (the page calls it a station of Kazakhstan railways). The 1905 building is a local monument at ул. Орынбай Жанадилова, 1 А | inspired stand-in (owner, 10 Dec 2026): typical of its kind on the mapped footprint; not a likeness, no reference image | ru:Кызылорда (станция); KZO list, row 278 |
| Central Square / Центральная площадь | B | ensemble | not found | not found | not found | `unknown` | Kyzylorda city akimat | to decide | not found (no page; ru:Кызылорда does not describe it) |
| Syr Darya embankment and bridges / Набережная Сырдарьи и мосты | B | ensemble | not found | not found | not found | `unknown` | Kyzylorda city akimat | to decide | not found |
| Korkyt Ata monument / Памятник Коркыт ата | B | monument | A monument inside the city: not found. The documented one is the memorial complex in Karmakshy district: 1980, reconstructed 2014 | Memorial complex: B. Ibrayev (born 1947, no death recorded) and S. Isatayev (not found) | Q12575884 (the memorial complex, not a city monument) | `unknown` (the city object is not identified; the 1980 complex itself would be `protected until checked (Soviet)`) | not found | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Мемориальный комплекс «Коркыт ата»; kk:Қорқыт Ата ескерткіші; kk:Бек Әнуарбекұлы Ыбыраев; ru:Коркут |
| Bekezhanov drama theatre / Драмтеатр им. Н. Бекежанова | B | building | Theatre company founded 1955. Building listed as 1985 (ул. Айтеке би, 44 А) | not found | Q12576427 | `protected until checked (Soviet)` | The theatre (regional state theatre); local monument | inspired stand-in (owner, 10 Dec 2026): typical of its kind on the mapped footprint; not a likeness, no reference image | ru:Кызылординский областной казахский музыкально-драматический театр имени Нартая Бекежанова; KZO list, row 304 |
| Regional museum / Областной музей | C | building | Building of 1953; rebuilt 1980–1985, reopened 7 May 1985 | not found | Q134306647 | `protected until checked (Soviet)` | The museum (site given on the page: kzo-museum.kz); local monument | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Кызылординский областной историко-краеведческий музей; KZO list, row 293 |
| City park / Городской парк | C | ensemble | not found | not found | not found | `unknown` | Kyzylorda city akimat | to decide | not found |

## Astana — `kz_astana_nurzhol`

All of the left-bank centre was built after the capital moved in 1997, so every row is modern.

| Landmark (en / ru) | Tier | Type | Built | Author(s) and year of death | Wikidata id | Status | Who to ask | Decision | Source |
|---|---|---|---|---|---|---|---|---|---|
| Baiterek tower / Монумент «Байтерек» | A | monument | 1996–2002 (finished 30 August 2002) | Akmurza Rustembekov (d. 2020), head of the design group; architects Suyerkhan Bazarbayev and Zhumabek Aitbalayev (nf); engineer Mark Vainshtein (nf). Idea and first sketch: Nursultan Nazarbayev. Wikidata also lists Norman Foster as architect; neither Wikipedia article supports that | Q804210 | `protected (modern)` | City of Astana (owner named on en.wikipedia) | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Байтерек (монумент); en:Baiterek (monument); wd:Q804210; ru:Рустембеков, Акмурза Исаевич |
| Khan Shatyr / Хан Шатыр | A | building | 2006–2010 (opened 6 July 2010) | Foster and Partners; Norman Foster (born 1935, living) | Q671484 | `protected (modern)` | Foster + Partners (architect's firm); owner not found | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Хан Шатыр; wd:Q671484; ru:Фостер, Норман |
| Ak Orda / Акорда | B | building | 2001–2004 | M. Gualazzi and A. Molteni (nf), Kaldybay Montakhayev (d. 2008). Main contractor: Mabetex group | Q413579 | `protected (modern)` | Administration of the President (it is the President's residence) | approved: outside shape only, no state symbols (owner, 16 Dec 2026); permission still needed before release | ru:Акорда (резиденция); en:Ak Orda Presidential Palace; ru:Монтахаев, Калдыбай Жумагалиевич |
| Nur-Astana mosque / Мечеть Нур-Астана (since 2021: Abu Nasr al-Farabi mosque) | B | building | 2002–2005, opened 22 March 2005 (ru.wikipedia). en.wikipedia says work started in March 2005; Wikidata gives 2008 | Charles Hadife (Lebanon; written "Хазиф"/"Хафиза" in Russian), death year not found. Built by the Turkish firm "Пасинер", paid for by Qatar | Q1813417 | `protected (modern)` | not found | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Абу Насыра аль-Фараби (мечеть); en:Nur-Astana Mosque; wd:Q1813417 |
| Kazakhstan Central Concert Hall / Концертный зал «Казахстан» | B | building | Opened 2009 (15 December 2009 on Wikidata) | Manfredi Nicoletti (d. 2017) | Q573362 | `protected (modern)` | not found (author's estate: Manfredi Nicoletti) | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Казахстан (концертный зал); wd:Q573362; ru:Николетти, Манфреди |
| Two golden towers framing Ak Orda / Две золотые башни у Акорды | B | building | not found | not found | not found | `protected (modern)` (they stand in the post-1997 centre; nothing else is confirmed) | not found | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | not found. Checked without result: ru:Акорда (резиденция), en:Ak Orda Presidential Palace, ru:Бульвар Нуржол, en:Nurjol Boulevard, ru:Список самых высоких зданий Астаны, Wikidata search |
| KazMunayGas building with the arch / Здание «КазМунайГаз» с аркой | B | building | not found. The round square in front of it (Döñgelek Square) dates from 2003 | not found | not found for the building (company: Q1417227; square: Q85758095) | `protected (modern)` | JSC NC KazMunayGas (the occupant named on the pages) | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | en:Döñgelek Square; ru:Бульвар Нуржол; ru:Казмунайгаз |
| Northern Lights towers / ЖК «Северное сияние» | B | building | Three towers, 2008–2010 (the Russian and English lists give different years per tower) | not found | not found | `protected (modern)` | not found | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Список самых высоких зданий Астаны; en:List of tallest buildings in Astana |
| Boulevard fountains and sculptures / Фонтаны и скульптуры бульвара | C | ensemble | not found | Boulevard and city layout: Kisho Kurokawa (d. 2007). Authors of the single fountains and sculptures: not found | Q713955 (the boulevard) | `protected (modern)` | Astana city akimat | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | en:Nurjol Boulevard; ru:Бульвар Нуржол; ru:Курокава, Кисё |
| *Skyline:* Nur Alem sphere / Нур Алем | skyline | building | Built for EXPO 2017; pavilion construction began April 2014 | Competition for the EXPO complex won by Adrian Smith + Gordon Gill Architecture (Chicago). No separate author is given for the sphere | Q123643894 (item exists but is poorly typed); EXPO 2017: Q1074528 | `protected (modern)` | not found (now the Museum of Future Energy; ru.wikipedia says the former pavilions were handed to the Astana International Financial Centre) | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:ЭКСПО 2017; en:Expo 2017 |
| *Skyline:* Abu Dhabi Plaza | skyline | building | 2010–2022 | Foster and Partners | Q1073433 | `protected (modern)` | not found | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Абу-Даби Плаза; wd:Q1073433 |
| *Skyline:* Hazret Sultan mosque / мечеть Хазрет Султан | skyline | building | 2009–2012 (opened 6 July 2012) | not found | Q4494668 | `protected (modern)` | not found | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Хазрет Султан (мечеть) |
| *Skyline:* Palace of Peace and Reconciliation / Дворец мира и согласия | skyline | building | 2006 (opened 1 September 2006) | Norman Foster / Foster and Partners; stained glass by Brian Clarke (death year not checked) | Q2119741 | `protected (modern)` | City of Astana (owner on Wikidata) | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Дворец мира и согласия; wd:Q2119741 |

## Almaty — `kz_almaty_centre`

| Landmark (en / ru) | Tier | Type | Built | Author(s) and year of death | Wikidata id | Status | Who to ask | Decision | Source |
|---|---|---|---|---|---|---|---|---|---|
| Hotel Kazakhstan / Гостиница «Казахстан» | A | building | 1975–1977 | Yu. Ratushny (d. 1996), L. Ukhobotov (born 1933, no death recorded), A. Deev (nf); engineer L. Matviets (nf) | Q707379 | `protected until checked (Soviet)` | The hotel's owner (not named; the page says owners changed many times). State monument of republican significance since 1979 | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Казахстан (гостиница); ru:Ратушный, Юрий Григорьевич; ru:Ухоботов, Лев Леонидович |
| Palace of the Republic / Дворец Республики | B | building | 1970. Rebuilt 2010–2011; the page says the look of the building was strongly changed | V. Alle (nf), V. Kim (nf), Yu. Ratushny (d. 1996), N. Ripinsky (d. 1968), A. Sokolov (nf), L. Ukhobotov (no death recorded). Authors of the 2010–2011 rebuild: not found | Q2047375 | `protected until checked (Soviet)` | not found | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Дворец Республики (Алма-Ата); wd:Q12556281 |
| Abay Square and monument / Площадь и памятник Абая | B | sculpture (person) | Monument 1960. Date of the square: not found | Sculptor Khakimzhan Nauryzbayev (d. 2009), architect Ivan Belotserkovsky (nf) | Q4343037 (monument); Q12526202 (square) | `protected until checked (Soviet)` | Almaty city akimat | to decide | ru:Памятник Абаю Кунанбаеву (Алма-Ата); ru:Площадь Абая (Алма-Ата); ru:Наурызбаев, Хакимжан Исмаханович |
| Kok-Tobe cable car / Канатная дорога на Кок-Тобе | B | building | Opened 4 November 1967. Closed 2014; old pylons and both stations demolished by February 2015; 6 new pylons and new stations built; reopened 4 March 2016 | not found | Q60852070 | `protected (modern)` (what stands now dates from 2015–2016) | not found | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Канатная дорога на Кок-Тобе; ru:Кок-Тобе |
| Independence Monument, Republic Square / Монумент Независимости | B | monument | 1996 (opened 16 December 1996) | Shot-Aman (Shota) Valikhanov, head of the group (d. 2021); sculptors Adilet Zhumabayev and Nurlan Dalbayev (nf); architect Kazybek Zharylgapov (nf). Square ensemble (1975–1980): K. Montakhayev (d. 2008), M. Pavlov (d. 2010), R. Seidalin (d. 2015) and others | Q4302193 (monument); Q4365743 (square) | `protected (modern)` | Almaty city akimat | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Монумент независимости Казахстана; ru:Площадь Республики (Алма-Ата); ru:Валиханов, Шот-Аман Идрисович |
| Central State Museum / Центральный государственный музей | B | building | 1978–1985 | Yu. Ratushny, head of the team (d. 1996); project author Z. Mustafina with B. Rzagaliyev, B. Nikishina, V. Slyusareva (all nf). Design institute: Kazgorstroyproekt | Q190456 | `protected until checked (Soviet)` | The museum | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Центральный Государственный музей Республики Казахстан |
| Kok-Tobe TV tower / Телебашня Кок-Тобе | A | building | 1975–1983; in service 1 June 1984 | Architects N. Terziev and A. Savchenko; engineers N. Akimov and B. Ostroumov (all nf) | Q960515 | `protected until checked (Soviet)` | JSC Kazteleradio (owner named on the page) | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Коктобе (телебашня) |
| *Alternative core:* Ascension Cathedral / Вознесенский собор | alt | building | 1904–1907. Restored 2017–2020 | Built by engineer Andrei Zenkov (d. 1936) to a design by Konstantin Borisoglebsky (death year not found) | Q1078589 | `free (old)` | Russian Orthodox Church (the page says the building was returned to it in 1995) | approved: free (old), faithful | ru:Вознесенский собор (Алма-Ата); ru:Зенков, Андрей Павлович |
| *Alternative core:* Memorial of Glory / Мемориал Славы | alt | monument | 1975 (opened 8 May 1975); restored 2012 | Architects T. Basenov (d. 1976), R. Seidalin (d. 2015), V. Kim (nf); sculptors V. Andryushchenko and A. Artimovich (nf) | Q60290910 | `protected until checked (Soviet)` | Ministry of Culture of Kazakhstan (the page says changes in this reserve need its permission) | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Мемориал Славы (Алма-Ата); ru:Басенов, Толеу Кульчаманович; ru:Сейдалин, Рустем Аббасович |
| *Alternative core:* Green Bazaar / Зелёный базар | alt | building | Market square 1868; the present covered building 1975; extra pavilion 2017 | 1975 building: Mark Pavlov, chief architect (d. 2010), S. Rustambekov (nf). The 1875 trading rows by Jan Kozell-Poklevsky (d. 1896) were pulled down in the 1970s | Q60851906 | `protected until checked (Soviet)` | not found | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Зелёный базар (Алма-Ата); ru:Павлов, Марк Павлович |
| *Alternative core:* Abay Opera and Ballet Theatre / Театр оперы и балета им. Абая | alt | building | 1936–1941; general reconstruction June 1995 – December 2000 | Architects N. Kruglov, N. Prostakov, V. Bychkov, P. Polivanov (all nf), T. Basenov (d. 1976); artists V. Kroshin, N. Tsivchinsky; consultant A. Shchusev (death year not checked here) | Q304839 | `protected until checked (Soviet)` | The theatre | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Казахский национальный театр оперы и балета имени Абая |
| *Alternative core:* Arbat / Арбат | alt | ensemble | "Arbat" is the everyday name of the pedestrian part of Zhibek Zholy avenue; traffic was closed in the late 1980s between Abylai Khan and Kunayev streets. Neighbouring Panfilov street was remade from June 2017 | Zhibek Zholy part: not found. Panfilov street 2017: LLP ENVICON-A with LLP Basire Design Group, concept by Gehl Architects | Q16709711 (Zhibek Zholy avenue); Q16431310 (Panfilov street) | `protected until checked (Soviet)` | Almaty city akimat | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Проспект Жибек Жолы; ru:Улица Панфилова (Алма-Ата) |

## Shymkent — `kz_shymkent_centre`

| Landmark (en / ru) | Tier | Type | Built | Author(s) and year of death | Wikidata id | Status | Who to ask | Decision | Source |
|---|---|---|---|---|---|---|---|---|---|
| Ordabasy Square and monument / Площадь Ордабасы и монумент | A | monument | Monument opened 22 September 2009 (24 m). The square is the former Bazaar Square of the 19th century | Dauren Aldekov, Nasyr Rustemov, Bakhytzhan Ashirbayev (death years not found) | Q16677771 (monument) | `protected (modern)` | Shymkent city akimat | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Монумент Независимости (Шымкент); SHY list, row 28; ru:Шымкент |
| Shymkala citadel complex / Комплекс «Шымқала» (цитадель) | A | ensemble | Archaeological site "Городище Шымкент": 3rd–2nd century BC to 19th century. The modern reconstruction: not found | not found | not found | `unknown` (the old site is free; the modern rebuilt walls and buildings are not documented in the sources) | Shymkent city akimat (the site is a local archaeological monument, ул. Айтеке би, 30/29) | to decide | ru:Памятники истории и культуры местного значения Шымкента, row 5; ru:Шымкент |
| Independence Park, Shanyrak monument / Парк Независимости, монумент «Шанырак» | B | monument | "Алтын Шанырак" monument: 2011 (30 m) | not found | not found | `protected (modern)` | Shymkent city akimat | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | SHY list, row 8 |
| Arbat pedestrian street / Арбат | B | ensemble | not found | not found | not found | `unknown` | Shymkent city akimat | to decide | not found (ru:Шымкент only shows photographs captioned «Арбат») |
| Al-Farabi Square / Площадь Аль-Фараби | B | ensemble | Square: not found. Al-Farabi statue on its east side: 1995 | not found | not found | `unknown` (the 1995 statue alone would be `protected (modern)` and is a sculpture of a person) | Shymkent city akimat | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | SHY list, row 15 |
| Baidibek Bi monument / Монумент «Байдибек би» | A | sculpture (person) | 2012 (9 m figure; Baidibek Bi avenue, Abay district) | Architect B. Ashirbayev, sculptor N. Rustemov (death years not found) | not found | `protected (modern)` | Shymkent city akimat | to decide | SHY list, row 18 |

## Karaganda — `kz_karaganda_centre`

| Landmark (en / ru) | Tier | Type | Built | Author(s) and year of death | Wikidata id | Status | Who to ask | Decision | Source |
|---|---|---|---|---|---|---|---|---|---|
| Miners' Palace of Culture / Дворец культуры горняков | A | building | Begun 1940, stopped during the war, finished 1952 | I. Brenner and Ya. Yanosh (death years not found). Interior painting by K. Tutevol and Aksenov; ornament by Sh. Tugembayev | Q1665441 | `protected until checked (Soviet)` | not found (local monument of Karaganda) | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Дворец культуры горняков (Караганда) |
| Miner's Glory monument / Монумент «Шахтёрская слава» | A | monument | 1974 on its own page (competition 1969); 1975 in the local monuments list | Sculptor Anatoly Bilyk (d. 2015); architect A. Malkov (nf) | Q16431639 | `protected until checked (Soviet)` | not found (local monument of Karaganda) | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Шахтёрская слава (памятник); KRG list, row 327; wd:Q28355108 |
| Central Park with the lake / Центральный парк с озером | B | ensemble | Founded 1935, opened 1946; works from 2011 added a fountain and a pier | not found | Q65154031 | `protected until checked (Soviet)` | Karaganda city akimat | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Центральный парк (Караганда) |
| Karaganda hotel / Гостиница «Караганда» | B | building | not found | not found | not found | `unknown` | not found | to decide | not found (ru:Караганда and the KRG list name only the hotel «Чайка», 1962) |
| Independence Stele / Стела Независимости | B | monument | not found | not found | not found | `protected (modern)` (a monument to independence cannot be older than 1991; the year is not confirmed) | Karaganda city akimat | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | not found |

## Aktobe — `kz_aktobe_centre`

| Landmark (en / ru) | Tier | Type | Built | Author(s) and year of death | Wikidata id | Status | Who to ask | Decision | Source |
|---|---|---|---|---|---|---|---|---|---|
| Nur Gasyr mosque / Мечеть «Нур Гасыр» | A | building | April 2006 – September 2008; opened 22 September 2008 | Aivar Sattarov (born 1956, living), LLP «Актоберемстрой проект»; chief engineer S. Maikov, chief constructor Yu. Volkov, chief designer R. Sattarova | Q13668724 | `protected (modern)` | Fund «Ақтөбе мешіті» (named as the initiator of the building) | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Мечеть Нур Гасыр; ru:Саттаров, Айвар Гумарович |
| St Nicholas Cathedral / Свято-Никольский собор | A | building | 2006–2008; opened 22 September 2008 | not found. Modelled on the Peter and Paul cathedral in Novotroitsk; builder LLP «Актюбжилстрой» | Q1991322 | `protected (modern)` | Aktobe diocese of the Russian Orthodox Church (it is its cathedral) | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Никольский собор (Актобе) |
| Shanyrak ensemble, Unity and Accord boulevard / Ансамбль «Шанырак», бульвар Единства и Согласия | B | ensemble | Boulevard: begun summer 2009, opened 10 September 2009, paid from the budget. A "Shanyrak ensemble": not found | not found | Q21659412 (the boulevard) | `protected (modern)` | Aktobe city akimat | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Водно-зелёный бульвар Единства и Согласия |
| First President's Park with the fountain / Парк им. Первого Президента с фонтаном | B | ensemble | Rebuilt 2010: fountain 17 m across, pond, 91 m flagpole | not found | Q16684907 | `protected (modern)` | Aktobe city akimat | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Парк имени Первого Президента Республики Казахстан (Актобе) |

## Aktau — `kz_aktau_seafront`

| Landmark (en / ru) | Tier | Type | Built | Author(s) and year of death | Wikidata id | Status | Who to ask | Decision | Source |
|---|---|---|---|---|---|---|---|---|---|
| Melovoy lighthouse on an apartment block roof / Маяк «Меловой» на крыше жилого дома | A | building | not found | not found | not found | `unknown` | not found | to decide | ru:Актау (says only that a lighthouse stands on the roof of a residential building in the 4th microdistrict) |
| Rock Trail and the shore cliffs / Скальная тропа и берег | A | natural | Cliffs: natural. The trail itself is a boardwalk with railings, lamps and benches, opened 2018 | Boardwalk: not found | not found | `natural` (cliffs only; the 2018 boardwalk is a modern built object) | Aktau city akimat | to decide | ru:Актау |
| Eternal Flame memorial / Вечный огонь | B | monument | not found | not found | not found | `unknown` | Aktau city akimat | to decide | en:Aktau (lists a "World War II Eternal Flame Memorial in a shape reminiscent of a traditional yurt", no date or author) |
| Yntymak Square, Kurmangazy monument / Площадь Ынтымак, памятник Курмангазы | B | sculpture (person) | not found | not found | not found | `unknown` | Aktau city akimat | to decide | en:Aktau (names Yntymak Square only). ru:Памятник Курмангазы is about a different monument, in Astrakhan |
| MiG-21 monument / Самолёт МиГ-21 | C | monument | not found | not found | not found | `unknown` | not found | to decide | en:Aktau (lists a "MiG Monument at the Victory Mall", no date) |
| Taras Shevchenko monument / Памятник Тарасу Шевченко | C | sculpture (person) | Model approved 1978, cast in Kyiv 1980, opened October 1982; square repaired 2014 | Sculptors Makar Vronsky (d. 1994) and Viktor Sukhenko (d. 1998); architect Yevgeny Fyodorov (nf) | Q30887703 | `protected until checked (Soviet)` | Aktau city akimat (its housing department ran the 2014 repair); local monument | to decide | ru:Памятник Тарасу Шевченко (Актау); ru:Памятники истории и культуры Актау; ru:Вронский, Макар Кондратьевич; ru:Сухенко, Виктор Васильевич |

## Oskemen (Ust-Kamenogorsk) — `kz_oskemen_strelka`

| Landmark (en / ru) | Tier | Type | Built | Author(s) and year of death | Wikidata id | Status | Who to ask | Decision | Source |
|---|---|---|---|---|---|---|---|---|---|
| Strelka: Victory memorial with the stele / Стрелка: мемориал «Победа» со стелой | A | monument | not found | not found | not found | `unknown` | Oskemen city akimat | to decide | not found (ru:Усть-Каменогорск mentions "Стрелка" only as a district) |
| Slavsky embankment / Набережная им. Славского | B | ensemble | not found | not found | not found | `unknown` | Oskemen city akimat | to decide | not found |
| Republic Square / Площадь Республики | B | ensemble | not found | not found | not found | `unknown` | Oskemen city akimat | to decide | not found |
| Zhastar park with the ethnographic village / Парк «Жастар» с этнодеревней | B | ensemble | not found | not found | not found | `unknown` | not found | to decide | not found |
| City mosque with the blue dome / Городская мечеть с голубым куполом | B | building | not found | not found | not found | `unknown` | not found | to decide | ru:Усть-Каменогорск lists several mosques without dates; which one has the blue dome is not stated (see Checks) |
| Metallurgists' Palace of Culture / Дворец культуры металлургов | B | building | December 1951 – 1957 (part of the entrance collapsed in 1954; finishing from 1956) | Exterior and square: Leonid Makoveyev (nf). Based on a 1941 club design by Lev Melegi (nf). Pediment sculpture: Khakimzhan Nauryzbayev (d. 2009). Mosaic and ceiling painting: Nikolai Tsivchinsky (nf) | Q131629204 | `protected until checked (Soviet)` | not found (state monument of republican significance) | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Дворец культуры металлургов (Усть-Каменогорск) |

## Pavlodar — `kz_pavlodar_embankment`

| Landmark (en / ru) | Tier | Type | Built | Author(s) and year of death | Wikidata id | Status | Who to ask | Decision | Source |
|---|---|---|---|---|---|---|---|---|---|
| Mashkhur Zhusup mosque / Мечеть им. Машхура Жусупа | A | building | 2000–2001 | not found | Q1907069 | `protected (modern)` | not found | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Мечеть имени Машхура Жусупа; ru:Павлодар |
| Annunciation Cathedral / Благовещенский кафедральный собор | A | building | 1993–1999 (consecrated 2 October 1999, opened 23 October 1999) | not found | Q1078094 | `protected (modern)` | Russian Orthodox Church (it is the diocesan cathedral) | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Благовещенский собор (Павлодар) |
| Irtysh embankment: central alley, stairs, fountains / Набережная Иртыша | B | ensemble | First laid out in the Soviet period; reconstructed in the early 21st century (no exact years) | not found | not found | `protected (modern)` (the present layout comes from the 21st-century reconstruction; years not confirmed) | Pavlodar city akimat | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Павлодар; ru:История Павлодара |
| Merchant houses of the old centre / Купеческие дома старого центра | B | building | 1890 to the early 20th century. Examples: Sorokin house 1890; Zaitsev house 1898–1910; Surikov shops, late 19th century; Aitykin, Osipov, Okhapkin, Ramazanov houses, early 20th century | Zaitsev house: Batov (nf). Others: not found | Q98085289 (the list page) | `free (old)` | Pavlodar region akimat (the houses are on the state list of local monuments) | approved: free (old), faithful | PVL list, rows 12–30 |
| Obelisk of Glory / Обелиск Славы | C | monument | An "Обелиск Славы" in the city centre: not found. The closest listed object is the "Мемориал Славы", 1975, at Kairbayev and Bekturov streets | "Мемориал Славы": Ivan Vinogradov and Ivan Lopatin (death years not found) | not found | `protected until checked (Soviet)` | Pavlodar city akimat; local monument | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | PVL list, row 31 (and row 39 for the other obelisk, see Corrections) |

## Turkistan — `kz_turkistan_azret_sultan`

| Landmark (en / ru) | Tier | Type | Built | Author(s) and year of death | Wikidata id | Status | Who to ask | Decision | Source |
|---|---|---|---|---|---|---|---|---|---|
| Mausoleum of Khoja Ahmed Yasawi / Мавзолей Ходжи Ахмеда Ясави | A | building | Begun 1385 (infobox) / 1397 (text) by order of Timur; work stopped at his death in 1405; left unfinished | Builders unnamed. The page says Timur himself set the main dimensions | Q46069 | `free (old)` | Reserve-museum «Әзірет Сұлтан» (the mausoleum is its central object); UNESCO World Heritage site 1103 | approved: free (old), faithful | ru:Мавзолей Ходжи Ахмеда Ясави |
| Citadel walls / Крепостные стены цитадели | A | ensemble | 16th–19th centuries; fragments reconstructed in 1980 | not found | Q125869075 (walls); Q125869073 (gate) | `free (old)` (the 1980 rebuilt parts are restoration work) | Reserve-museum «Әзірет Сұлтан»; monument of republican significance since 1982 | approved: free (old), faithful | ru:Стена цитадели Туркестана; ru:Ворота цитадели Туркестана |
| Rabia Sultan Begim mausoleum / Мавзолей Рабии Султан Бегим | B | building | Late 15th century (she died in 1485). Taken down in 1896; remains taken apart for brick in 1960–1963; rebuilt in 1980 | Original: unnamed, built on the order of her son Kuchkunji Khan. Authors of the 1980 rebuild: not found | Q12559483 | `free (old)` (but the building seen today is a 1980 reconstruction) | Reserve-museum «Әзірет Сұлтан» | approved: free (old), faithful | ru:Мавзолей Рабиги Султан Бегим |
| Yesim Khan mausoleum / Мавзолей Есим-хана | C | building | 17th century; partly ruined around 1800; partly rebuilt in the 1980s; the surviving part reconstructed in 2000 | not found | Q16433707 | `free (old)` | Reserve-museum «Азрет-Султан» (the page says it belongs to it) | approved: free (old), faithful | ru:Мавзолей Есим-хана |
| Hilvet underground mosque / Подземная мечеть Хильвет | C | building | 12th century, with parts of the 15th–16th and 18th–19th centuries. Taken apart for brick in the early 1940s; rebuilt on the same spot (the page says 1942, after a model by architect A. L. Schmidt) | Original: not found. Model for the rebuild: A. L. Schmidt (nf) | Q12576534 | `free (old)` (but most of what stands is a 20th-century rebuild) | Reserve-museum «Әзірет Сұлтан»; monument of republican significance since 1982 | approved: free (old), faithful | ru:Большой Хильвет |
| Kultobe settlement site / Городище Культобе | C | ensemble | Citadel dated to the first centuries BC; the site lived until the 14th century (dates differ between pages). Restoration project since 2019 | Restoration: LLP «Казахский научно-исследовательский институт культуры», paid for by Eurasian Resources Group | Q12550516 | `free (old)` | LLP «Казахский научно-исследовательский институт культуры» (runs the open-air park project) | approved: free (old), faithful | ru:Культобе (городище); ru:Туркестан (город) |
| Karavan-Saray complex / Комплекс «Караван-сарай» | B | ensemble | Construction began in 2018. Completion year: not found | not found | not found | `protected (modern)` | not found | approved: faithful, from photographs (owner, 16 Dec 2026); permission still needed before release | ru:Туркестан (город), section «Комплекс «Караван-Сарай»» |

## Charyn Canyon — `kz_nature_charyn`

| Landmark (en / ru) | Tier | Type | Built | Author(s) and year of death | Wikidata id | Status | Who to ask | Decision | Source |
|---|---|---|---|---|---|---|---|---|---|
| Towers and walls of the Valley of Castles / Башни и стены Долины замков | A | natural | — | — | Q2231598 (the canyon) | `natural` | Charyn National Park (Q4507523; the canyon lies inside it, park created 23 February 2004) | to decide | ru:Чарынский каньон; ru:Чарынский национальный парк |
| Valley-floor trail down to the Charyn river / Тропа по дну до реки Чарын | B | natural | — | — | Q2231598 (the canyon) | `natural` | Charyn National Park | to decide | ru:Чарынский каньон |

## Burabay — `kz_nature_burabay`

| Landmark (en / ru) | Tier | Type | Built | Author(s) and year of death | Wikidata id | Status | Who to ask | Decision | Source |
|---|---|---|---|---|---|---|---|---|---|
| Zhumbaktas rock island / Скала Жумбактас | A | natural | — | — | Q16432437 | `natural` | Burabay national park (Q4099294) | to decide | ru:Боровое (озеро); wd:Q16432437 |
| Okzhetpes cliff / Гора Окжетпес | A | natural | — | — | Q16431206 | `natural` | Burabay national park | to decide | ru:Боровое (озеро); ru:Окжетпес (значения); wd:Q16431206 |
| Bolektau viewpoint hill / Гора Болектау (смотровая) | B | natural | — (any viewing platform on it: not found) | — | not found | `natural` | Burabay national park | to decide | ru:Бурабайский район (names "гора Болектау" only) |

## Ile-Alatau — `kz_nature_ile_alatau`

| Landmark (en / ru) | Tier | Type | Built | Author(s) and year of death | Wikidata id | Status | Who to ask | Decision | Source |
|---|---|---|---|---|---|---|---|---|---|
| The lake and its dam / Озеро и плотина | A | natural | Lake: natural. The dam: the page mentions a dam but gives no date and does not say whether it is man-made | — | Q4092255 | `natural` (lake; the dam is not described in the sources) | Ile-Alatau National Park (Q4199195). The page adds that in May 2011 the lake and 707.66 ha around it were moved into the city of Almaty, and that the area above the lake is a border zone | to decide | ru:Большое Алматинское озеро |
| The peak above the lake / Пик над озером | A | natural | — | — | Q18044922 (Peak Sovetov); Q16431929 (Big Almaty Peak) | `natural` | Ile-Alatau National Park | to decide | ru:Большое Алматинское озеро; ru:Пик Советов; ru:Большой Алматинский пик |

---

## Checks from the seed list

Each `note:` in the yaml that asks for a check, with the answer the sources give.

1. **Kyzylorda, railway station — "island if outside the core".** The sources describe two buildings: the first station of 1905 (one storey) and a second, three-storey one of 1969. The 1905 building is a local monument at ул. Орынбай Жанадилова, 1 А, with coordinates 44.8545, 65.4952 in the list. Whether it falls inside the core must be measured in milestone L0. Decide which of the two buildings is modelled: only the 1905 one is old. Sources: ru:Кызылорда (станция); KZO list, row 278.
2. **Kyzylorda, Korkyt Ata — "check which monument stands in the city itself".** Not found. Wikipedia and Wikidata describe only the memorial complex in Karmakshy district (built 1980, authors B. Ibrayev and S. Isatayev, reconstructed 2014), near Zhosaly, far from the city. The local monuments list has no Korkyt Ata monument under the city of Kyzylorda. The object in the city has to be identified from another source before it is modelled. Sources: ru:Мемориальный комплекс «Коркыт ата»; kk:Қорқыт Ата ескерткіші; KZO list.
3. **Astana, two golden towers — "check the names".** Not found. No Wikipedia article (ru, kk, en) and no Wikidata item names or describes the two golden towers beside Ak Orda. Pages checked: ru:Акорда (резиденция), en:Ak Orda Presidential Palace, ru:Бульвар Нуржол, en:Nurjol Boulevard, ru:Есильский район (Астана), ru and en lists of the tallest buildings in Astana, Wikidata search. A "House of Ministries" exists on Wikidata only as a tram stop (Q137551672), with no link to the towers. The names must come from another source.
4. **Astana, Ak Orda — "exterior massing only; state residence".** Confirmed as the President's residence, built 2001–2004, authors M. Gualazzi, A. Molteni, K. Montakhayev (d. 2008). Source: ru:Акорда (резиденция).
5. **Almaty, cable car — "cables and cabins are obstacles".** Not a rights question. Useful fact: the line was fully rebuilt in 2014–2016 with 6 pylons instead of 3 and new stations, so old photographs are wrong. Source: ru:Канатная дорога на Кок-Тобе.
6. **Almaty, TV tower — "island on the hill".** Confirmed on the slope of Kok-Tobe at 1000 m above sea level, 371 m high. Source: ru:Коктобе (телебашня).
7. **Shymkent, Shymkala — "old site, modern reconstruction".** Half confirmed. The old site is confirmed: "Городище Шымкент", an archaeological monument of local significance (3rd–2nd century BC to 19th century), and ru:Шымкент shows the "цитадель древнего городища" in the Old Town. The name «Шымқала» and any date or author for a modern reconstruction: not found. Sources: ru:Памятники истории и культуры местного значения Шымкента, row 5; ru:Шымкент.
8. **Shymkent, Baidibek Bi — "island on the hill in the north".** Confirmed in the north of the city: Baidibek Bi avenue, Abay district, 42°23.2365′N 69°37.6687′E, figure 9 m high, 2012. Source: SHY list, row 18.
9. **Aktau, Rock Trail — "cliffs sculpted by hand over the elevation data".** The cliffs are natural. The trail on them is a man-made boardwalk opened in 2018 (boards, wooden railings, coloured LED lamps, benches), several kilometres long. Source: ru:Актау.
10. **Turkistan, citadel walls — "partly restored".** Confirmed: the surviving mud-brick sections are 16th–19th century, and fragments were reconstructed in 1980. Source: ru:Стена цитадели Туркестана.
11. **Charyn — "facts … (check)".** ru:Чарынский каньон gives the Valley of Castles as about 2 km long and 20–80 m wide, and the canyon cliffs as 150–300 m high. The seed's "2–3 km" is longer than the page's "about 2 km"; width and height match. The page gives no source for these numbers.

## Corrections to the seed list

Things in the yaml that the sources contradict or cannot confirm.

**Wrong or outdated names**

1. **Astana, "Мечеть Нур-Астана".** Renamed in 2021 to the Abu Nasr al-Farabi mosque («Абу Насыра аль-Фараби»). The seed's `find:` term may miss it. A search for "мечеть Нур-Астана" on ru.wikipedia now leads to a different building, the 2022 «Мечеть Нурсултан». Sources: ru:Абу Насыра аль-Фараби (мечеть); ru:Памятники истории и культуры местного значения Астаны, row 41.
2. **Shymkent, Ordabasy monument.** The monument on Ordabasy Square is called «Жер-Ана» in the monuments list and «Монумент Независимости» / «Отан Ана» on its own page; opened 22 September 2009. Sources: SHY list, row 28; ru:Монумент Независимости (Шымкент).
3. **Shymkent, "монумент «Шанырак»".** The monument in Independence Park is «Алтын Шанырак», 2011. Source: SHY list, row 8.
4. **Shymkent, "Шымқала".** This name is not on Wikipedia or Wikidata. The object is listed as «Городище Шымкент». Source: ru:Памятники истории и культуры местного значения Шымкента, row 5.
5. **Aktobe, boulevard.** The full name is «Водно-зелёный бульвар Единства и Согласия», opened 10 September 2009. A "Shanyrak ensemble" on it: not found. Source: ru:Водно-зелёный бульвар Единства и Согласия.
6. **Almaty, "Арбат".** There is no street of this name; it is the everyday name of the pedestrian part of Zhibek Zholy avenue. Source: ru:Проспект Жибек Жолы.
7. **Aktau, "Маяк «Меловой»".** The name «Меловой» and the year 1974 are not confirmed by any page; ru:Актау says only that a lighthouse stands on the roof of a residential building in the 4th microdistrict.

**Objects that stand elsewhere or were not found**

8. **Kyzylorda, Korkyt Ata monument, `rights: modern`.** The only documented Korkyt Ata monument is in Karmakshy district, not in the city, and it dates from 1980, so it is a Soviet-era work with an author born in 1947, not a modern one. Source: ru:Мемориальный комплекс «Коркыт ата».
9. **Pavlodar, "Обелиск Славы".** No object of this name is listed in the city centre. The list has the «Мемориал Славы» (1975, Ivan Vinogradov and Ivan Lopatin, Kairbayev and Bekturov streets, close to the mosque) and an «Обелиск Славы воинам внутренних войск» (1978, Karl Belkov) far away in the industrial zone. The seed entry most likely means the first. Source: PVL list, rows 31 and 39.
10. **Karaganda, "Гостиница «Караганда»".** Not found. The only hotel named in ru:Караганда and in the monuments list is «Чайка» (1962, ул. Мичурина, 11). Source: KRG list, row 328.
11. **Karaganda, "Стела Независимости", built 2006.** Neither the object nor the year is confirmed. ru:Парк Победы (Караганда) mentions a different stele, for the 60th anniversary of Victory, opened in 2009.
12. **Oskemen, "Городская мечеть с голубым куполом".** ru:Усть-Каменогорск lists three candidates without dates or descriptions: «Городская мечеть Мухаммади» (on the central square), «Усть-Каменогорская центральная мечеть», and the regional mosque «Халифа Алтай» on the left bank. Which one is meant must be settled.
13. **Aktau, Kurmangazy monument, built 2011.** Not confirmed. The ru.wikipedia page «Памятник Курмангазы» is about a 2008 monument in Astrakhan, Russia.

**Years**

14. **Kyzylorda, railway station, built 1905, `rights: old`.** True only for the first building. A second, three-storey station building dates from 1969. Source: ru:Кызылорда (станция).
15. **Kyzylorda, regional museum, "ул. Ауэзова, 20".** The museum's own page gives ул. Ауэзова, 20; the monuments list gives ул. Мухтар Ауезова, № 2 А for the museum building (1953). The two pages disagree. Sources: ru:Кызылординский областной историко-краеведческий музей; KZO list, row 293.
16. **Astana, Nur-Astana mosque, built 2005.** ru.wikipedia: built 2002–2005, opened 22 March 2005. en.wikipedia: construction started March 2005. Wikidata: 2008. The sources disagree; 2005 as the opening year has the best support.
17. **Astana, Baiterek, built 2002.** Correct as the completion year; construction ran 1996–2002. Wikidata lists Norman Foster as an architect of Baiterek; neither Wikipedia article supports it. Sources: ru:Байтерек (монумент); wd:Q804210.
18. **Almaty, Palace of the Republic, built 1970, `rights: soviet`.** The year is right, but the building was rebuilt in 2010–2011 and its outside look was strongly changed, so the present exterior is partly a modern work with authors who were not found. Source: ru:Дворец Республики (Алма-Ата).
19. **Almaty, Kok-Tobe cable car, no year in the seed.** Opened 1967; everything that stands today was built in 2014–2016. Source: ru:Канатная дорога на Кок-Тобе.
20. **Almaty, TV tower, built 1983.** Built 1975–1983, in service from 1 June 1984. Source: ru:Коктобе (телебашня).
21. **Almaty, Green Bazaar.** The present building is from 1975, not an old market hall. Source: ru:Зелёный базар (Алма-Ата).
22. **Karaganda, Miner's Glory.** 1974 on its own page, 1975 in the monuments list. Sources: ru:Шахтёрская слава (памятник); KRG list, row 327.
23. **Karaganda, Miners' Palace, built 1952.** Confirmed (begun 1940, finished 1952).
24. **Pavlodar, Annunciation Cathedral, no year in the seed.** 1993–1999. Source: ru:Благовещенский собор (Павлодар).
25. **Turkistan, Karavan-Saray, built 2021.** The page gives only the start of construction, 2018. The year 2021 is not confirmed. Source: ru:Туркестан (город).
26. **Turkistan, Yasawi mausoleum, "late 14th century".** Consistent: begun 1385 or 1397, stopped in 1405.

**Rights values that need a second look**

27. **Turkistan, `rights: old` for the Rabia Sultan Begim mausoleum, the Hilvet and the citadel walls.** The originals are old, but what stands today is largely 20th-century reconstruction: the mausoleum was taken down in 1896 and rebuilt in 1980; the Hilvet was taken apart in the early 1940s and rebuilt; wall fragments were reconstructed in 1980; the Yesim Khan mausoleum was reconstructed in 2000. Whether a faithful reconstruction carries its own rights is a question for the lawyer. Sources: ru:Мавзолей Рабиги Султан Бегим; ru:Большой Хильвет; ru:Стена цитадели Туркестана; ru:Мавзолей Есим-хана.
28. **Aktau, Rock Trail, `rights: natural`.** Right for the cliffs. The boardwalk on them was built in 2018. Source: ru:Актау.
29. **Almaty, Ascension Cathedral, "1907, old".** Confirmed: built 1904–1907, builder A. Zenkov died in 1936. The death year of the designer K. Borisoglebsky was not found.
30. **Ile-Alatau, "the peak above the lake".** The page names three peaks seen from the dam: Peak Sovetov (4317 m, south-east), Peak Ozyorny (4110 m, south) and Peak Turist (3954 m, south-west), plus the Big Almaty Peak ridge (3681 m) to the north-west. The seed should say which one it means. Source: ru:Большое Алматинское озеро.

## Count by status

| Status | Rows |
|---|---|
| `free (old)` | 10 |
| `natural` | 8 |
| `protected (modern)` | 27 |
| `protected until checked (Soviet)` | 17 |
| `unknown` | 17 |
| **Total** | **79** |
