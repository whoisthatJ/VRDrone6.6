# Acceptance report for the 13 real places (LOCATIONS_PLAN §13)

16 December 2026. The tests are our own proposal: the technical specification states no criteria and the customer has
not agreed these yet. "In the editor" means the development PC in Unity's play mode, not an installed program: no
build has been made since version 1.6.

| # | Test | State | Evidence, and what is missing |
|---|---|---|---|
| 1 | Count: 10 cities and 3 natural places | **Partly** | All 13 are chosen on the menu's map of Kazakhstan and open in the editor; Astana, Almaty, Shymkent and Kyzylorda are among them. Not tried in a build. The customer has not confirmed the six other cities and the three natural places |
| 2 | Area of each Core ≥ 1.00 km² | **Passes** | 1.10 km² in nine cities, 1.59 km² in Astana: `MAP_CHECK.md`, `<id>/acceptance.md`, and each place's card |
| 3 | Streets: complete | **Passes** | 0 missing in all ten cities, against the raw map (`MAP_CHECK.md`) and on the generated meshes (`<id>/acceptance.md`). Tunnels are left out by rule: 3 in Astana's Core |
| 4 | Streets: position | **Passes** | 100% of sampled points within 1.5 m. Widths: most come from the class of the street, because the map rarely has them |
| 5 | Streets: names | **Passes** | Every name equals the map's. Two scraps of Saryarka Avenue in Astana, 7 and 10 m long inside junctions, get no plate. The mission map writes the names where the map has them: none near Turkistan's start, none in the natural places |
| 6 | Buildings | **Passes** | 100% of Core outlines within 1 m. Real heights or floor counts: from 4% (Kyzylorda) to 78% (Aktobe); the rest are estimates (`MAP_CHECK.md`) |
| 7 | Overlay proof | **Passes** | `<id>/overlay.png` for all ten cities |
| 8 | Landmarks | **Partly** | 28 faithful models after photographs in seven cities, with the statues of people on them (the owner's decisions of 16 December 2026; the rights holders' permissions are still needed before release). 21 share 0.8 or more of their ground with the map's outline, four have no outline on the map; Baiterek, the Shanyrak and the Obelisk of Glory do not, because the map draws only a foot or a plinth there. None in Aktau, Oskemen and Kyzylorda (the last has two Inspired stand-ins). Not modelled: see D-L75 and `RIGHTS_REGISTER.md`. Nobody local has judged a likeness |
| 9 | Recognition by local people | **Not done** | Needs five reviewers for each city. Nobody local has looked yet, so nothing is claimed here |
| 10 | Nature | **Partly** | Core 4.0 km² each; RMS from the elevation model 0.70 m (Ile-Alatau), 1.50 m (Burabay), 2.82 m (Charyn), limit 3 m; two formations in each, Inspired. Side-by-side pictures with reference views are not made: no reference photographs with a usable licence |
| 11 | Performance | **Not met** | In the editor: the average is above 144 in the latest High flights of every place, but the slowest 1% misses the target of 90 in some cities (Almaty 60 to 63, Shymkent 64 to 76, Turkistan 67 to 80, Oskemen and Astana in one of two flights, Karaganda in one of two). Low: in Karaganda the slowest 1% was 41 in its last flight (target 45). A school PC with built-in graphics has not been measured. `<id>/performance.md`. After the work on the visuals (16 December, one High flight each, editor open for hours): average 139 to 158, slowest 1% 59 to 75; Astana, Burabay and the rest are in each `performance.md` |
| 12 | Modules | **Passes in the editor** | All 10 scenarios lay out and validate in every place (390 of 390 with three seeds), and one seed of each was flown to the end: 130 of 130 passed (`SCENARIO_FLIGHTS.md`). Free flight works in all 13. The MAVLink position tests pass; QGroundControl itself has not been tried |
| 13 | Offline and credits | **Partly** | The credits screen lists the five sources used (written from the lock file by `grgeo credits`). The places add no network code; the school build's own check for connections has not been repeated with them in it |

## What a person has to decide or do

1. The customer: agree these tests; confirm the six cities and three natural places; give or approve the no-fly zones
   of the teaching airspace layer.
2. Rights: the permissions for the 28 faithful landmarks, and a decision for each landmark still open in the register.
3. Local reviewers for each city, and a native speaker for the Kazakh texts.
4. A source for the usual wind and temperature of each place (D-L47); none of the allowed sources has it.
5. A build: frame rate outside the editor, a school PC, installation of single packs, the connection check.
6. QGroundControl on two cities: that the track runs along the real streets.
