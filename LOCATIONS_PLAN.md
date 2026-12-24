# Locations Plan (TZ item 4): 10 cities of Kazakhstan and 3 natural locations

> **Platform:** desktop PC simulator, no VR. Windows first.
> **Requirements source:** `Docs/reference/LOCATIONS_TZ_ru.md` (item 4 as received). **If this plan and the TZ disagree, the TZ wins**; record the difference under "Decisions".
> **Still not received:** TZ items 1–3.
> **Builds on:** `TRACK_EXPO_PLAN.md` (geo projection, OpenStreetMap importer, overrides, zones, 200 m cells, skyline impostors), `EDU_PLAN.md` (`LocationProfile`, weather, iGPU preset, three languages, MAVLink georeference, installer), `PHASE3_PLAN.md` (Blender run headless), `VISUALS_PLAN.md` (materials, frame-rate targets).

**Goal.** Thirteen real places of Kazakhstan that a local recognises on sight: ten city districts of at least 1 km² each, with every street where the map puts it, and three natural areas. All of them work with every module (free flight, training, scenarios, racing, programming).

**Architecture.** One list of locations (`geo/locations.yaml`) drives everything. A Python tool (`grgeo`, run only on the development PC) downloads open map, building, elevation and tree data and merges them into a small **geodatabase** per location, in local metres. Unity Editor tools generate the terrain, streets, buildings, vegetation and a `LocationProfile` from it. Hand-made **landmarks** are placed by geographic anchors and replace the generic buildings on their outlines. The shipped simulator contains only the baked result and never goes online.

**Tech stack.** Unity 6 + URP (the existing project); C# Editor generators; Python 3.11+ (`pyosmium`, `shapely`, `pyproj`, `rasterio`, `numpy`, `overturemaps`); Blender run headless for landmarks, trees and façade textures; optional photogrammetry (RealityScan, Meshroom or OpenDroneMap).

## 0. What this phase is
The TZ line: *10 cities of Kazakhstan of at least 1 km² each (Astana, Almaty, Shymkent, Kyzylorda + 6) and 3 natural locations. Streets follow the map; recognisable objects are made by hand.*

Every location is built in **three layers**. Every object carries its layer as a tag, so a reviewer knows what to judge it against.

| Layer | Made how | What is in it | The promise |
|---|---|---|---|
| **Map** | Automatically, from open data | Streets and their names, building outlines and heights, squares, parks, water, bridges, trees, terrain | True to the map on the snapshot date |
| **Look** | Procedural kits tuned for Kazakhstan | Façades, roofs, kerbs, lamps, fences, parked cars, yard details | Typical for that kind of place; not a copy of each ordinary building |
| **Landmark** | By hand, one object at a time | What people name first: towers, mosques, theatres, monuments, signature rocks | Recognisable, with checked dimensions |

**Size.** This is a content project as much as a code project. The data pipeline, the generators and the first city (L0–L3) are about half of the engineering. After that, each city costs mostly landmarks and local fixes: the starter list already names 70 objects, and with the small ones it will be 110–130. So the plan builds **one pilot city first**, measures the real effort per landmark and per city, and only then schedules the other twelve locations.

**Priority.** The AI Bench has competition dates; its milestones B1–B2 keep priority. Where this work and the Education Suite compete for time, the customer decides (question 17 in §16).

## 1. TZ → plan map
| TZ words | What it means here | Section | Milestone |
|---|---|---|---|
| "10 городов Казахстана" | Ten city locations, each a real district | §6 | L3–L5 |
| "от 1 кв. км" | A Core of at least 1.00 km² in full detail in every city, measured and reported | §4 | L2–L5 |
| "Астана, Алматы, Шымкент, Кызылорда + 6" | Four fixed cities; six more proposed for the customer to confirm | §6 | L0 (choice), L3–L5 |
| "3 природные" | Three natural locations built from real elevation data | §6, §10 | L6 |
| "Улицы по карте" | Every street of the Core where OpenStreetMap puts it, with its width and its name | §7, §8, §13 | L1–L2 |
| "узнаваемые объекты вручную" | Landmarks modelled one by one from references, with a rights record for each | §9 | L3–L6 |

## 2. Decisions
Items marked ❓ are my defaults; the customer should confirm them (§16). Each ❓ value lives in `geo/locations.yaml` or a settings file.

| # | Decision | Why |
|---|---|---|
| D1 | **A location is a district, not a whole city:** a Core of ≥ 1.00 km² in full detail, a Ring of simpler city around it, and a Far zone to the horizon (§4) | It meets "от 1 кв. км" and keeps the work finite |
| D2 | **"The map" is OpenStreetMap, as a dated snapshot.** Acceptance is measured against that snapshot. Map errors are fixed in OpenStreetMap itself or in the overrides file, never by hand in the scene | An objective test for "streets follow the map"; fixes survive every rebuild |
| D3 | **Three layers: Map, Look, Landmark** (§0) | Sets the right expectation: ordinary buildings look typical, they are not individual copies |
| D4 | **The product stays offline.** Map data are downloaded once on the development PC, pinned in a lock file, and baked | TZ item 11: schools have no internet |
| D5 | **Everything is regenerated from data.** Manual work lives only in overrides, landmark folders and one authored scene per location. Generated meshes are a build output and are not committed ❓ | A rebuild never destroys manual work; the repository stays small (a generated city is hundreds of MB, and every change would add another copy) |
| D6 | **The geodatabase holds open data only** and can be published under its open licence at any moment. Licensed or official data stay in separate layers | OpenStreetMap's licence requires handing over a derived database on request |
| D7 | **A landmark is built as a faithful copy only with a rights record** (free, or permission obtained). Otherwise it is an "Inspired" stand-in or a plain mass. The customer obtains the permissions ❓ | Kazakhstan has no freedom of panorama (§9) |
| D8 | **Pilot city: Kyzylorda** ❓ | It is on the TZ list, compact and flat, and its two best-known buildings (the 1878 mosque, the 1905 station) are old enough to be free of copyright. Pick another city if local reviewers and photos are easier to get there |
| D9 | **Six more cities (proposal ❓):** Karaganda, Aktobe, Aktau, Oskemen, Pavlodar, Turkistan. **Natural (proposal ❓):** Charyn Canyon, Burabay, Ile-Alatau | Spread across the country, and very different looks: steppe, sea, rivers, mountains, a medieval monument |
| D10 | **Astana = Nurzhol Boulevard** (the Baiterek axis) ❓. The EXPO district stays as the race venues `Track_expo` and `Track_expo_v1`; its sphere appears on the Astana skyline | Baiterek is the city's symbol, and the existing track is not disturbed. Fallback if time is short: extend the EXPO district to 1 km² and use it as Astana first |
| D11 | **One generator, regional style kits** (§8) | Soviet panel blocks, private-house streets and glass towers repeat in every city; only the mix changes |
| D12 | **One projection and real coordinates everywhere,** including real height above sea level | QGroundControl shows the drone on the real map; thin mountain air reduces thrust as it does in reality |
| D13 | **Real cities are for training, scenarios, racing and programming.** The Strike Range mode stays on its fictional range. Military sites, prisons and the like are plain blocks with no detail | These are real places where real people live |
| D14 | **Two quality levels.** Every location reaches *Standard* (§13). *Plus* items (night lighting, winter, moving traffic, extra landmarks) are added only where the customer asks ❓ | Thirteen locations at full polish in one pass is not realistic |
| D15 | **Default look: summer day,** with golden hour everywhere. Night and winter are *Plus* | Matches the earlier tracks |

### Decisions and deviations recorded during the work
| # | Milestone | Decision or deviation | Why |
|---|---|---|---|
| D-L1 | L0 | **Code and names use `Ushqyr`, not `GateRush`:** `Ushqyr.Geo`, `Ushqyr.EditorTools.Geo`. The existing `Ushqyr.Track.Geo.GeoProjection` is the C# projection; it is not duplicated | The product was renamed before this phase; the project has no `GateRush` namespace |
| D-L2 | L0 | **Elevation is Copernicus GLO-30 only.** NASADEM (public domain) and the 8 m High Mountain Asia model both need a NASA Earthdata login, which is the owner's; the 8 m model's page also names no licence. Neither was downloaded | No account may be created or used without the owner; see `Docs/DATA_LICENSES.md` |
| D-L3 | L0 | **Overture buildings are filtered by their `sources` field.** Overture mixes OpenStreetMap, Microsoft ML Buildings (ODbL) and, in some regions, Google Open Buildings and Esri Community Maps (CC BY 4.0). Only OpenStreetMap and Microsoft rows are used until the owner accepts the others. The release used is archived in the cache, because Overture keeps releases for about 60 days | The licence differs from the plan's one-line table; a Google-derived dataset also touches the "never Google" rule, which is the owner's to interpret |
| D-L4 | L0 | **Credits are longer than the plan's table says:** OpenStreetMap needs its name, the ODbL and a link to `openstreetmap.org/copyright`; the canopy map needs the line about Maxar imagery; Sentinel-2 needs "Contains modified Copernicus Sentinel data [year]"; Copernicus DEM forbids implying endorsement | Read from the licences themselves (`Docs/DATA_LICENSES.md`) |
| D-L5 | L0 | **EOX Sentinel-2 cloudless is not used** for any year; ground colour comes from Sentinel-2 itself | Its licence is non-commercial for recent years and the older years need a careful attribution chain |
| D-L6 | L0 | **The map snapshot is `kazakhstan-261208`** (Geofabrik's "latest" on 9 December 2026), pinned in `geo/sources.lock.json` | D2: acceptance is measured against a dated snapshot |
| D-L7 | L0 | **Street surfaces: buffer-union, per level, with a stricter median rule.** `osm2streets` was not compared: it has no Python package, so it needs a compiler or a second tool chain | `Docs/spikes/streets.md`; a tool outside §5.1 waits for the owner |
| D-L8 | L0 | **The GPU Resident Drawer stays off; geometry is merged per 200 m cell** | Measured slower with it on (`Docs/spikes/performance.md`) |
| D-L9 | L0 | **The L0 scripts live in `geo/l0/`** and are throw-away measuring tools; L1 replaces them with `grgeo` commands | Keeps the spikes reproducible without pretending they are the pipeline |
| D-L10 | L0 | **Disk:** the development PC has 16 GB free, the plan assumes about 40 GB of cache. L0 used 0.6 GB. The pilot city fits; all thirteen with imagery will not | To be solved by the owner (free space or another drive) before L4 |
| D-L11 | L1 | **Geodatabase files, as built.** Height rasters are gzip-compressed (`rasters/height_core.r16.gz` and so on) and each carries its own `min_height` and `unit_m` in the manifest (1 cm where the range allows, else 10 cm). Two additions to schema 1: `stats.json` (counts, everything skipped with its reason, override entries that match nothing) and `areas[]` in the cells (parks, squares, woods). The manifest states the axes: 2-D points are [east, north]; a road's centre point is [east, north, height] | "Committed; a few MB" (§6) needs compression: the pilot city is 6.7 MB. The report and `check` read `stats.json` instead of rebuilding. Fields may be added under schema 1 |
| D-L12 | L1 | **Raster steps follow the size of the zone.** Core 1 m. Ring 4 m for a 2.5 km Ring, 16 m for a 10 km Ring. Far 30 m for 12 km, 125 m for 50 km. Cells are 200 m in cities and 800 m where the Ring is wider than 3 km. The 1 m canopy map is read out to 2.5 km at most; land cover is read for the Ring only | A 10 km Ring at 4 m would be a 50 MB raster of 30 m data, and ten thousand cell files |
| D-L13 | L1 | **Bridges are raised where the data give no clearance.** A bridge runs straight between the ground heights of its ends. If a road or railway crosses under it with less than 5 m to spare, the whole structure (all bridge ways that touch) is raised by the shortfall and the streets leading to it climb at 4% | The 30 m elevation model shows no embankments; without this the deck lies on the road it crosses. The report lists every raised bridge |
| D-L14 | L1 | **Water outlines made of open pieces are not read.** A big river's outline is a relation of open ways that leaves the Ring; the reader takes closed outlines and centre-lines only and counts the rest in the report. That water is still drawn: the surface raster takes it from the land cover | Closing such outlines correctly needs the ways outside the Ring. To be revisited in L2 if a city's river looks wrong |
| D-L15 | L1 | **Stand-in trees (`look`) only near the Core** (Core plus 300 m), and only where the canopy map is missing or empty. Further out the generator scatters trees from the forest class of the surface raster | A 10 km forest Ring would be hundreds of thousands of invented trees in the database |
| D-L16 | L1 | **Landmarks found in L0 are tagged automatically** (`landmark` on the building whose map id L0 resolved). This is a name tag only; faithful or stand-in is still decided by the rights register | Saves an override per landmark; the generator needs the tag to swap the outline |
| D-L17 | L1 | **The lock file is written by `grgeo fetch` only** and now lists what the three built locations use. The L0 spike windows are no longer in it (they remain in the L0 commit) | The lock must say what the shipped geodatabases were made from, nothing else |
| D-L18 | L1 | **The ODbL hand-over zip carries the licence's address, not its full text,** with our licence record, the source list with hashes, and a note on the method | ODbL 4.2 allows "a copy of this License or its URI". No licence text was downloaded into the repository |
| D-L19 | L1 | **The map of a location is cached after the first read** (`geo/cache/raw/`), keyed by the extract's name and size and the reader's version | Reading the country extract takes about seven minutes each time |
| D-L20 | L1 | **Street heights are evened out along each street** (a median and a mean over about 25 m), then every junction takes the mean of its streets and each street is shifted evenly to pass through its junctions | The ground estimate has one-cell pits and terrace steps. In Almaty they made 40% kinks a few metres long on ordinary streets |
| D-L21 | L1 | **The lock file is written beside itself and moved into place,** with retries | Windows refused one write in the middle of a fetch (another program held the file); that fetch stopped half-way and had to be repeated |
| D-L22 | L2 | **Namespaces are `Ushqyr.Geo` (runtime) and `Ushqyr.EditorTools.Geo` (editor), menu `Ushqyr ▸ Locations`.** Command line: `-executeMethod Ushqyr.EditorTools.Geo.LocationBuilder.BuildFromCommandLine -location <id> -layers <list or all>`; a saved scene: `…Geo.LocationScenes.SaveFromCommandLine -location <id>` | The project is Ushqyr; the plan's `GateRush.Geo` names were written before the rename |
| D-L23 | L2 | **The Sphere District generators stay where they are;** the new generators read schema-1 geodatabases only and share no code with them | `Track_expo` must not change, and its importer reads another format |
| D-L24 | L2 | **One material and one texture for all generated geometry** (`GeoPalette`): colour swatches below, façade bands above (one per kit and colour variant, four bays wide, repeating sideways, ground floor at the bottom). No texture arrays and no custom shader. The texture is drawn by code | The L0 spike: draw calls are the limit. A wall is one quad and still shows windows; URP Lit and the SRP batcher work unchanged |
| D-L25 | L2 | **Façade kits at this stage are painted bands, not modelled modules:** `panel5`, `panel9`, `private_house`, `public_soviet`, plus `generic`, `office`, `shop`. Blender-baked atlases and balcony geometry come with the near detail level | Gives the Standard look from the air now; near detail needs the kit modelling that the plan places with landmarks work |
| D-L26 | L2 | **Name plates are baked:** posts and boards go into the chunk meshes, the lettering of all plates of a chunk is one mesh per font material, drawn only within 250 m. The texts are kept in `GeoLabels` | 1,172 text objects in the pilot city were a third of all objects drawn |
| D-L27 | L2 | **The ground mesh step doubles (at most twice) while the mesh stays within 6 cm (Core) or 25 cm (Ring) of the data at 97% of places.** Kyzylorda: Core 4 m, Ring 16 m, 0.43 M triangles instead of 1.49 M. The Ring mesh is sunk 0.75 m under the Core mesh where they overlap, and each zone has a skirt | Flat cities do not need a 2 m mesh; two meshes in one plane flicker |
| D-L28 | L2 | **Streets lie 6 cm over the ground in the Core and 25 cm over it in the Ring, and get side slopes where the ground beside them is more than 0.3 m lower** | The Ring's ground mesh is coarser than a street is wide |
| D-L29 | L2 | **Chunks are 200 m in the Core and 400 m outside it.** Generated scenes are saved under `Assets/_Project/Locations/<id>/Generated/` (not in the repository, D5) with meshes inside the scene file | Fewer objects where things are only seen from afar |
| D-L30 | L1 | **Main streets (trunk, primary, secondary, tertiary) get lamps every 30 m when the map says nothing about their lighting.** They are marked `look`, like the lamps of streets mapped as lit. A street mapped `lit=no` gets none | Kyzylorda had 94 lamps in 25 km²: lighting is hardly mapped in Kazakhstan, and unlit main streets look wrong |
| D-L31 | L2 | **A furniture layer was added to L2:** lamps, signals, generic bus shelters, fences and walls, power lines with poles and sagging wires, heating pipes on supports, railway tracks: simple shapes in the chunk meshes, drawn within 900 m. Capsule colliders for wires come with the collision work | The data were already in the geodatabase; streets without lamps and wires look empty from a drone |
| D-L32 | L1 | **Junctions closer than 20 m along a street are not left further apart in height than a 12% slope.** The pair is brought together, half the excess each. Long slopes keep their real grade | In Almaty, links of 2–5 m between two streets stood a metre apart in the ground estimate: steps of 40% that a real street does not have |
| D-L33 | L1 | **A derived lamp never stands on a carriageway.** If its side of the street is another carriageway (a dual carriageway, a junction), the other side is tried; if both are, the lamp is left out | Lamps stood in the middle of dual carriageways in the pilot city |
| D-L34 | L2 | **Wires, poles, lamps and signals get capsule colliders** (radius 0.15 m for wires, 0.2 m for posts; a wire's capsules are at most 20 m long and follow its sag), on top of the chunk's mesh collider | §11 of the plan: a quad at 40 m/s must not pass through a wire. A thin mesh can be missed between two physics steps |
| D-L35 | L2 | **Sidewalks with kerbs (0.15 m) and a broken centre-line are built over the Core only,** in their own chunk objects not drawn beyond 350 m, and without colliders. A sidewalk stops where another street's carriageway begins. Lane-by-lane markings and crossings are left for later | The "Should" level of §9 for streets, at a cost that stays inside the budgets |
| D-L36 | L2 | **`LocationAcceptance.Run` measures tests 2–7 of §13 on the generated meshes** and writes `Docs/locations/<id>/acceptance.md`. Test 4 is measured more strictly than worded: the generated surface must lie under the map's centre-line point itself | The tests are proposed to the customer; a measured file per location is what will be shown |
| D-L37 | L2 | **A tree outside the Core's square has four sides, not six, and a three-sided trunk;** tops hidden inside another shape are not built anywhere | Trees were a quarter of the pilot city's triangles and 2 M in Almaty; outside the Core they are only seen from afar |
| D-L38 | L3 | **The 13 locations, their Core outlines and landmark lists were confirmed on 10 Dec 2026.** The rights register was not decided: every row still says "to decide" | L3 could start. Until a row says "approved", that landmark is an Inspired stand-in or a plain mass; `grgeo` refuses `mode: faithful` without it, and a test checks every real landmark folder against the register |
| D-L39 | L3 | **A landmark is a folder `geo/landmarks/<location>/<name>/`** (`landmark.yaml`, `refs.md`, optional `model.py`); `build` writes `landmarks.json` into the geodatabase (anchor, the outlines replaced, the mapped outline in the model's own axes, the model's path); `python -m grgeo landmarks <id>` runs Blender (`Tools/Blender/landmarks/build_landmark.py`) and writes `Assets/_Project/Locations/<id>/Landmarks/<name>/<name>.fbx` with `_LOD0/_LOD1/_LOD2/_COL` | One place per landmark for everything the plan's §9 lists. Models are committed (they are made by hand or by script, not generated from the map); the geodatabase stays free of local paths |
| D-L40 | L3 | **No prefab per landmark.** The `Landmarks` layer of the generator places the model at its anchor with a `GeoAnchor`, a LOD group and a collider, and the building layer leaves out the outlines it replaces. A landmark without a model stays a generic building, with a note | The location is regenerated, never edited, so a prefab would be one more generated file to keep in step. Night-lighting slots wait for the Plus level (D14) |
| D-L41 | L3 | **Materials named `geo_<colour>` in a model take that colour of the shared palette** and cost no draw call; other materials are the model's own | Stand-ins and masses then draw in the same batch as the city |
| D-L42 | L3 | **Acceptance test 6 counts an outline that carries a landmark's model as present when the model shares at least 0.8 of its ground with it** (measured by the generator on a 0.5 m grid and stored on the `GeoAnchor`) | The §9 rule, measured in the same place as the other outlines |
| D-L43 | L3 | **A look pass was added to L3** after the question "everything looks cartoonish" (10 Dec 2026): textured façades, ground and roofs, modelled trees, light and post-processing, before a review build goes to locals | D-L25 had put the façade kits "with landmarks work"; reviewers should not judge the painted-band stage |
| D-L44 | L3 | **Free flight over a location is a track scene like any venue's** (`Flight_<id>.unity`, built by `LocationFlight.Save`): the same pilot rig and controller, the generated world on the collision layer, the environment id is the location id. The boundary is the Ring less 50 m and the ceiling 250 m over the highest ground; both are kept on the location's marker, not in the track file | No second way to start a flight; existing track files are not rewritten |
| D-L45 | L3 | **Start points are found on what was built,** with rays and overlap tests against the generated colliders: the centre, a square, a park, a roof, a view of a landmark (of the largest building where none is modelled), a street between tall buildings, a high overview; corners in the air make up six where a kind is missing. Ground starts face the longest free view | A start can then never be inside a wall, under a wire or on a slope, and the same build gives the same starts |
| D-L46 | L3 | **The generated scene is not in the repository, so neither are its entries in `TrackCatalog.asset` and `EditorBuildSettings.asset`.** `LocationFlight.Save(<id>)` writes both on the PC that generates the scene; those two files are left out of commits while they list a location | A clean clone must build and pass its tests without a 200 MB scene it does not have |
| D-L47 | L3 | **The location card has no "usual wind" yet.** No climate source is among the allowed ones (§5.1) | Asked (see the open questions); a number is not invented |
| D-L48 | L3 | **The pilot's station and theatre are plain masses** of their mapped outlines (`mode: mass`), facing south by what the map shows beside them (rails north of the station, the theatre's street to its south). The museum is a point and the monument is not an outline, so neither has a model; the mosque, the square and the embankment are not on the map | The rights register is undecided, and nothing may be copied from a photograph that has no licence. The card says "plain stand-ins for now" |
| D-L49 | L3 | **The look pass (D-L43) is a shader, not baked façade atlases.** `Ushqyr/Geo City` is the render pipeline's lit shader with its forward pass extended: every palette row (and every terrain cell) is one of eleven kinds of surface, and the kind's detail (colour and relief, from CC0 textures already in the project) lies on the world in metres; window panes are set back, glass mirrors the sky. Light is the art pass the venues use (a real sky, fog, tone curve) with the sun raised to 46°, because the only clear-day sky in the project has its sun 11° up. Crowns are rounded lumps. Over a city the shadow distance of the player's setting is ×2.5. Each scene's tone-curve asset is git-ignored. Forward rendering only | Still one material and one draw-call budget (D-L24): measured High 154 / Low 165 frames a second. §8's Blender-baked façades with real depth, roof detail and a midday sky remain for the façade kits; a new sky would be a new download |
| D-L50 | L3 | **A generated location's `LocationProfile` is computed from its geodatabase** (`LocationProfileExport`), not scanned in play mode: the same grid as the venues' (3 m cells, 150 m each way from the free-flight track's first start, in that start's frame), buildings as closed ground, the bare trunk's height as the free air under a tree. New optional parts of the file, absent from the venues' files: `geo` (latitude, longitude, height above sea level, heading of "ahead", standard-atmosphere air density), `flags`, `obstacles` (2 m cells over the Core, half metres, base64) and `no_fly` (empty: no teaching zones are defined yet, §11 puts that layer later). No climate defaults (D-L47). Fences are not walls in it yet | Deterministic and testable without a scene; the format number stays 1 because an old reader ignores the new parts and an old file reads as before |
| D-L51 | L3 | **The pilot's station and theatre are Inspired stand-ins** (owner, 10 Dec 2026; replaces D-L48 for these two): buildings typical of their kind, designed by us in `model.py` on the mapped footprint, with no reference image (`refs.md` says so) and heights of our own choice (8 m and 13 m). The register's Decision for both rows says so; the other rows are still "to decide". The location card calls every landmark that is not faithful a stand-in. **Found on the way:** every landmark model had been arriving in Unity turned half round on its anchor (Blender's front is −y, ours is +y), unseen on symmetric outlines; the Blender script now turns the meshes, and a test stands the lopsided theatre on its mapped outline | A likeness needs an approved rights row (§9); a typical building does not. Locals still decide whether it reads as the place |
| D-L52 | L4 | **Detail by distance, for cities on slopes.** Almaty as first generated was outside §12 (High: slowest 1% 41, up to 6.1 M triangles in view; Low: 2.5 M on average). Now: (1) a ground chunk has a stand-in four times coarser, drawn from beyond 250 m (Core) or 600 m (Ring), lowered so that it never rises over the data, with walls under its edges; an even Ring chunk is coarser to begin with; (2) a street's centre-line loses the points that lie within half its lift of the straight between their neighbours, no stretch longer than 24 m; (3) trees have simple stand-ins from beyond 280 m, are simple always further than 400 m outside the Core, and are not drawn from beyond 3.6 km on High and 1.7 km on Low; (4) ground, water and ground-level streets throw no shadow, and bridges are objects of their own under `Streets`, which do; (5) the benchmark's heights are over the ground under the camera, a scene that could not be written is an error, and the script that waits for a flight no longer calls into the editor (those calls had been lowering every "slowest 1%" figure). Distances are for a detail setting of 1 (High 1.5, Low 0.7). Almaty and the pilot are inside the measured budgets on both presets (`Docs/locations/*/performance.md`) | §12's budgets are regression limits; "Ring drawn: full, simpler" on Low is what (3) does. A ground chunk is now two meshes; only the fine one has a collider, so what finds the ground by colliders is unchanged |
| D-L53 | L4 | **A generated location is kept once on disk, outside its scenes** (owner's request, 10 Dec 2026). Every mesh used to be written as text inside each scene, and a city has two scenes: Almaty took 836 MB, the pilot 366 MB. Now `LocationWorld` writes the meshes into binary files, one per layer (`Generated/World/<Layer>.asset`, main object `GeoMeshStore`, which makes Unity keep the file binary although the project keeps assets as text), and the objects as one prefab; the benchmark scene and the flight scene each hold an instance of that prefab (13 KB and 273 KB). A vertex is 24 bytes, not 32 (a direction is a byte an axis), and lettering carries no tangents. The ground's materials and surface pictures, which the builder makes in memory, go into the Terrain file too (as first committed they were left out and the ground was drawn without a material; a test now checks that nothing a renderer uses is left in memory). Almaty 166 MB, the pilot 76 MB; graphics memory in the benchmark about 60 MB lower; frame rates as before. Each save of either scene writes the world anew, so both always show the same world. **Not changed:** trees, lamps and poles are still merged into the mesh of their 200 m cell, one copy of the shape per tree (Almaty: 40,521 trees, 33 MB), because D-L8 and D-L24 measured draw calls as the limit; see D-L54 | Scenes that hold only links are small and open fast; two scenes no longer hold two copies; the 99%-full disk gains 1 GB |
| D-L54 | L4 | **Trees stay merged per cell; drawing them as instances of shared models was tried and is slower** (owner asked for the trial, 10 Dec 2026). Tried: a few one-metre tree models and, per cell, each tree's place and size, drawn with `Graphics.RenderMeshInstanced` for every camera (the tree data fell from 33 MB to 0.1 MB and graphics memory by 150 MB). Almaty, High, same flight: merged 163 frames a second (slowest 1% 111, 660 draw calls); instanced with four kinds in three shapes 70 (42, 2,185 draw calls); instanced with one model for every tree 122 (63 to 80, 671 draw calls). Low: 177 merged, 100 and 146 instanced. The trial code is not kept | Even at the same number of draw calls the per-frame hand-over of every tree's place costs more than drawing a merged mesh that is already on the graphics card. A renderer that keeps the places on the card (BatchRendererGroup) was not tried: D-L8 measured its ready-made form slower |
| D-L55 | L4 | **Gate courses for the generated cities: a Sprint and a Pro along each city's real streets, like the expo's** (owner's request, 10 Dec 2026). `LocationCourses` lays them when a city's flight scene is written and `LocationFlight.AddToCatalog` lists them beside the free flight (`sprint-<id>`, `pro-<id>`; two laps each). How a course is found: the streets inside the Core that are at least 5 m wide and are neither bridges nor tunnels make a network (only its largest connected piece is used); closed ways are searched round five centres at several sizes, through 4 to 6 stops that are always street crossings (a stop in the middle of a street left the search one way out and it dead-ended); the loop nearest the wanted length (Sprint 1.5 km, Pro 2.9 km, less in a small Core) that can be made clear is taken. The line flies 3 m over the street; where something stands within 2.2 m of it (a wire, a lamp arm, a tree crown) the knots there hop 4 m over whatever is within 9 m, and if that is still not clear they go 7 m over the roofs within 25 m. A Sprint may be over the roofs for at most 30% of its knots; a Pro is sent over the roofs on two stretches on purpose. Gates every 115 m or so: ground gates (single, double) where the line is low and level, rings in the air elsewhere; the finish and the start pad stand on a low straight stretch. Result: Almaty Sprint 1,984 m with 17 gates and Pro 2,802 m with 24; pilot city Sprint 1,432 m with 12 and Pro 2,897 m with 25. Almaty's Sprint is longer than wanted and mostly hops, because its wide streets carry tram and trolley wires and close tree rows; only five distinct loops were found there. Looked at in play mode at the start and at several gates; **not flown through by a person or an autopilot**, so gate spacing and difficulty are untested. A town whose streets give no loop gets no course (TestTown has none). Found on the way: since D-L53 the city was drawn unlit (black) in play mode, because Unity's static batching does not carry the byte-sized directions of the packed meshes; the generated objects are now left out of static batching (they are already merged per cell). The benchmark rows recorded since D-L53 were flown with the city unlit; lit, Almaty High is 159 fps (was 172) and the pilot 165. |
| D-L56 | L4 | **Astana and Shymkent: first generation, free flight and gate courses** (owner: "continue to the next milestones", 14 Dec 2026). Both geodatabases were fetched and built by `grgeo` from the §5.1 sources and pass `grgeo check`; both generate with no change to the generators and are offered beside the pilot and Almaty. Astana (`kz_astana_nurzhol`, Core 1.59 km², 136 MB on disk): High 159 fps (slowest 1% 85), Low 176 (120). Shymkent (`kz_shymkent_centre`, Core 1.10 km², 113 MB): High 169 (118), Low 177 (116). Editor play mode, 1920×1080, not a player build. Two changes to the course search came out of Astana, whose Core is a strip 3.1 km by 1.3 km with few wide streets (most of it is footways): when the search round the middle of the Core gives no course, loops are searched round places all over the Core and side streets may be followed up to 150 m outside it (Almaty's and the pilot's courses do not use this); and the line now climbs or drops at most 1 m in 2, by raising the knots before and after something tall (Astana's Pro goes over a tower, 126 m up). Courses: Astana Sprint 1,527 m and Pro 2,292 m; Shymkent Sprint 1,460 m and Pro 2,829 m. **Not done, so L4 is not closed:** the glass and modern building kits (Astana's towers are drawn with the panel kits), every landmark of the three cities and the cable car (rights undecided), tunnels, Shymkent's hill island checked by eye, the §13 acceptance run, a look by locals. Courses were seen at the start in play mode, not flown through. |
| D-L57 | L4 | **The modern housing kit, glass for tall commercial buildings, and walls that repeat their floors** (14 Dec 2026). (1) New kit `modern_housing` (beige, brown and pale cassette cladding, full-width glazed balconies, a dark podium with shop fronts), drawn by code like the other kits. `grgeo` gives it to housing of 17 floors or more anywhere (Soviet housing stops at 16), and to all housing from 3 floors in a district listed under `modern_districts` in `defaults.yaml`; only `kz_astana_nurzhol` is listed, on the strength of the seed list's dates for its landmarks (2002 to 2010). The flag covers the whole Ring of that location, so older blocks at its edge are drawn modern too. (2) The glass kit (`office`, which existed) is now also given to hotels and to commercial or shop buildings of 6 floors or more. (3) A wall higher than its band of floors used to stretch the band over its whole height (a 40-floor tower showed 16 very tall floors); it now repeats the floors above the ground floor, so floors keep their real height on any tower. That let the glass band shrink from 16 floors to 7, which is where the room for the new band in the 8192-pixel texture came from. All four cities' geodatabases were rebuilt and the cities regenerated. Kits by count: Astana modern 792 and glass 55 (was panel 792, glass 36); Almaty modern 98, glass 105; Shymkent glass 7; the pilot glass 18. Astana after: High 161 fps (slowest 1% 114), Low 175 (122). Seen from the air in pictures; not walked street by street. The plan's kit names `modern_res` and `glass_office` are `modern_housing` and `office` in the data. Heights that look wrong in the map data were left as they are (in Astana one "private house" 150 m tall and two buildings at 382 m). |
| D-L58 | L5 | **Six more cities and the remaining kits** (15 Dec 2026). (1) Karaganda, Aktobe, Aktau, Oskemen, Pavlodar and Turkistan were started on the owner's word; the customer has **not** confirmed the choice (D9). (2) New kits `stalin`, `industrial`, `historic_south`, `religious_generic`, drawn by code. Not made: chimneys and heating pipes (`industrial`), courtyards (`historic_south`). A building part with no use of its own takes the kit of the building it stands in. (3) Roofs as masses: hipped for `stalin`; a dome and one tower for mosques; a dome alone for tombs; a bulb for churches; a dome mapped as its own part fills its outline and keeps its mapped height. Places of worship and the Turkistan monuments are typical masses on mapped outlines, not landmark copies. (4) Wide water with no closed outline on the map (the Caspian, big rivers) is outlined from the land cover (`waterbodies.py`); the sea is followed over the far view and drawn on to the horizon. (5) Trees from the canopy map are not planted in water. (6) Aktau's cliffs are only rock colour on steep shore (11 ha); no cliff shapes were sculpted, which §14 asks for. (7) The course search has a third, wider round; all ten cities have a Sprint and a Pro. (8) **Frame rate is open:** after an editor restart, two High flights a city: all ten average 148-167; the slowest 1% reached 90 in at least one flight in seven, and not in Turkistan (80), Shymkent (76) and Almaty (63). Repeats of one unchanged scene differ by up to 50, and Turkistan and Shymkent gave 105 and 101 earlier the same day. The game's main-thread work is 3.4-4.0 ms of a 5.9-6.6 ms frame, so about 40% is outside the game. Why flights vary is not found; a standalone build is needed to accept or reject §12 |
| D-L59 | L5 | **The map wins over the land cover at the water's edge; sea bluffs are steepened** (15 Dec 2026). (1) Streets, paths and buildings of the map, with 6 m beside them, are land where the 10 m land cover says water, and so is what they cut off: the promenade round Oskemen's Strelka stood in water and is now the bank. (2) A sea shore that rises 8-12 m or more within 30 m either way is steepened round its middle (`terrain.sharpen_bluffs`); foot, top, streets and buildings keep their heights. At Aktau 4.8 ha moved by more than 1 m and the steepest tenth of it went from 18 to 30 degrees. **It still reads as a sandy slope, not a cliff:** the 30 m elevation model has no cliff face to bring back. The Rock Trail's cliffs stay open and need shaping by hand |
| D-L60 | L6 | **The nature pipeline is a step of `grgeo` (`geo/grgeo/nature.py`) and one more generator in Unity (`RockLayer`)**, for the three natural places only; the cities' data does not change. On the 30 m elevation model it adds, the same on every run: erosion gullies from the flow of water, rock relief, and for Charyn steeper walls cut into buttresses, with beds of uneven thickness. Bare rock, scree and snow (Ile-Alatau, above about 3,750 m, lower on north slopes) follow slope, height and aspect; loose rocks lie on and under steep ground; rock towers stand on spurs (Charyn); spruce, pine, birch, ash and bushes replace the cities' trees. The ground is the same mesh as the cities', not a Unity Terrain as §10 said: it has the shared material, detail by distance and colliders already. **Distance from the elevation model over the Core at its own 30 m (limit 3 m RMS, now enforced by `grgeo check`): Ile-Alatau 0.70 m, Burabay 1.50 m, Charyn 2.82 m** (single cells up to 18 m off at Charyn's walls). The 8 m High Mountain Asia model is not used (D-L2) | The elevation model rounds a canyon wall into a slope; the detail gives the form back without moving the land |
| D-L61 | L6 | **Thin air is part of the flight**: in every generated place motor thrust and drag are scaled by the standard-atmosphere density of the place's height, for the player and the race bots. Hand-built venues, Strike bots and the AI Bench fly exactly as before. Cities get it too (a few per cent at Almaty). Measured in play mode on the 3-inch toothpick, full throttle from a hover: Ile-Alatau (2,511 m) hovers at 0.305 throttle and climbs 15.1 m in the first second; Aktau (sea level) 0.264 and 16.8 m; Burabay 0.269 and 16.6 m; Charyn 0.279 and 16.2 m. The top climbing speed hardly changes (21.4 against 21.9 m/s), because drag falls with thrust. The battery still drains by motor speed only, and the weather's temperature is not counted | The milestone asks for the effect "verified in flight"; scaling both keeps the physics honest |
| D-L62 | L6 | **Two signature formations in each natural place, all Inspired** (our own shapes, no reference image, made by `model.py`): Burabay: Zhumbaktas, 18 m high, and the granite crown of Okzhetpes; Charyn: a row of towers and a rock gate to fly through, on spurs we chose; Ile-Alatau: the crest walls of the lake dam and the summit rocks above the lake. The register's rows for natural features are still open; nothing here is claimed to be a likeness, and the two Charyn formations do not stand where any one real formation stands | §9 wants an approved row before a faithful copy |
| D-L63 | L6 | **Natural places offer free flight only**: no Sprint or Pro, because the course finder follows streets. Core 4.0 km², Ring 5 km radius, far view 50 km with rock and snow colours; clearer air (fog 0.00007 against the cities' 0.00016). Start points: centre, shore, high ground, valley floor, road, landmark view, rooftop where there is one, overviews. Found on the way: a start could be put in a lake, because water stops no ray; starts now keep out of lakes and rivers everywhere | A canyon course needs its own finder; not asked for yet |
| D-L64 | L7 | **A scenario that does not fit at its usual spot is moved, not refused.** `ScenarioBuilder` tries the original site first, so every layout that worked before is unchanged, then up to six others in a fixed order. 19 of 390 layouts (10 scenarios, 13 places, 3 seeds) had no valid spot before; none now. One seed of each scenario was then flown in play mode in every place: 130 of 130 passed (`Docs/locations/SCENARIO_FLIGHTS.md`) | §11: no "not applicable" results |
| D-L65 | L7 | **MAVLink reports the real position of a generated place.** It reported the EXPO site for every place. Degrees come from the ellipsoid's radii of curvature with the tangent plane's second-order terms: within 0.05 m of the map projection at 500 m, 0.5 m at 2.4 km. Hand-built venues keep the EXPO origin and the old formula | QGroundControl itself has not been tried |
| D-L66 | L7 | **Street names are written by the game over the map picture, not painted into it**, so that they follow the language and the zoom. `LocationProfile` has an optional `labels` list: each name once, on the longest straight run of its street, widest streets first, at most 24. A name with no room in the part shown is left out | Where the map has no Russian name the map's plain name stands, as everywhere (§7) |
| D-L67 | L7 | **The menu has a map of Kazakhstan with a pin for each real place.** "Choose track" showed every venue three to a row, and only six of 20 fitted whole on the screen. Built venues are now four to a row with pages; the real places have the map. The outline is OpenStreetMap's country relation, simplified to 0.02 degrees (`grgeo outline`) | A picture for choosing, not a statement about borders |
| D-L68 | L7 | **Content packs are asset bundles**: `shared.pack` with what two or more places use, and one pack per place, read from `StreamingAssets/Packs` (`LocationPacks`, `LocationPackBuilder`). Only the full school build takes the places out of the program and into packs; the installer offers each as a component, and the simulator lists what it finds. Tried in the editor with Kyzylorda (93 MB, shared 36 MB): opened from its pack, all materials there, memory given back in the menu. Not tried in a build (none was asked for) | Asset bundles need no new package; Addressables would tie the places to the language tables' settings |
| D-L69 | L8 | **`grgeo accept` checks the databases against the raw map with code of its own** (tests 2 to 6), besides `LocationAcceptance` on the meshes. Named pieces shorter than 12 m inside junctions get no plate and are listed in the report, not counted as a miss: a post there would stand on the crossing street | Found on two scraps of Saryarka Avenue in Astana |
| D-L70 | L8 | **On a real place a drone has landed when it lies still, motors off, on the ground under it**; on the hand-built venues the rule stays "less than 0.4 m above the start". The old rule assumed flat ground: on an 11 degree slope at Ile-Alatau a landed drone was never noticed and the mission ran to its time limit | Found by the 130 scenario flights |
| D-L71 | Visuals | **The ground is drawn from a smooth map of its kinds** (`GeoGround`): the kind of every terrain cell is blended over the neighbouring cells, the edge is broken up by noise and each kind has its own close detail. Before, each 10 m cell had one hard colour | Customer, 16 Dec 2026: "terrain textures have sharp edges and rough details" |
| D-L72 | Visuals | **Ordinary buildings follow the photographs of their own city** (`GeoFacades`, `GeoCityStyle`): façade kits drawn after what the pictures show, and for every city the share of each colour of each kind of building. It is a likeness of the streets, not of each house. `python -m grgeo.photos` collects up to 140 freely licensed pictures a place from Wikimedia Commons into the ignored cache; only the list with author and licence is committed | Customer, 16 Dec 2026: "find photos of the buildings and areas for each city and do modeling relying on that" |
| D-L73 | Visuals | **The day sky is our own picture**, drawn by `Tools/Art/make_day_sky.py`; the skies from Poly Haven stay for the other weathers | None of them is a clear steppe summer day |
| D-L74 | Visuals | **The map reader joins outlines that are cut into several ways and reads `building:min_level`** (reader version 4); all ten cities were built again | Large buildings were missing or stood on the ground instead of on their supports |
| D-L75 | Visuals | **Well-known buildings are faithful copies after photographs** wherever the rights register says approved, a usable photograph exists and the map has the place. Statues of people, the state emblem, signs of brands and writing are left out of every model. Not modelled: no photograph (Kyzylorda's three, Yesim Khan, Hilvet, Kultobe, Altyn Shanyrak), not on the map (Oskemen's Metallurgists' Palace, Shymkent's drama theatre), or not decided in the register (all of Aktau and others) | The customer chose "Faithful copies" and accepts the risk, 16 Dec 2026; permissions are needed before release |
| D-L76 | Visuals | **A landmark may stand up to 60 m outside the Ring** | Pavlodar's Annunciation Cathedral is 29 m over the line and its building is on the map |
| D-L77 | Visuals | **What runs into the ground looks like the ground**: road side slopes are drawn with the ground's own material and maps; ponds lie in a hollow of at least 0.5 m; a bed under a water sheet is wet mud, and only water without a sheet stays blue | The slopes were plain sand against green ground, with every triangle showing; blue haze lay round the ponds |
| D-L78 | Visuals | **Turkistan, Kyzylorda and Aktau have dry ground** (`GeoCityStyle.Dryness`): sand with grass left in patches; parks are half as dry. The shares (0.85, 0.65, 0.65) are judged by eye from the photographs, not measured | Photographs of all three cities; the map only says "grass" |
| D-L79 | Visuals | **Statues of people on the modelled monuments** (changes D-L75): the warrior on the winged leopard and the child on a foal (Almaty), the woman with the ring (Shymkent), six figures on the Miners' Palace and the new Miner's Glory (Karaganda). Made by `Kit.statue` in `build_landmark.py`: bodies stretched over balls, melted into one skin, thinned for each detail level. Faces are not modelled. Both columns were measured again: Almaty 24.7 m without the statue (was 26.6), Shymkent 18.1 m (was 20). Still left out: the other statues of the Almaty group (no photograph), the emblem, sun, eagle and winged beasts of Karaganda's stele (state symbols), monuments that are a statue of a named person | The owner's word, 16 Dec 2026: "Add the statues"; permissions are needed before release |
| D-L80 | Visuals | **Buildings mapped in parts are whole** (`geo/grgeo/parts.py`). An outline with parts is not drawn, its parts are; where the parts standing on the ground cover less than 60% of it, the rest is put back as `<id>.body` with the outline's height, or up to the foot of the storeys above it. Not where that height is plainly the tower's: the body's is then unknown. A raised part with nothing under its foot and nothing beside it is let down to the roof below. A part whose height ends below its own foot (`min_height`) stands on that foot. Passages between buildings stay up. Bodies are not counted as buildings of the map. All parts of a building share one wall colour, and so do buildings in parts that are a pair (same kind, part heights and area, under 250 m apart) | Seen in Almaty: the crowns of two towers hung 4 m above them. Looking for the same fault showed low bodies missing round towers in eight cities |
| D-L81 | Repository | **Generated scenes and meshes are in the repository, asked for by the customer (22 December 2026); this replaces the last sentence of D5 and D-L46.** `Assets/_Project/Locations/*/Generated/` (1.9 GB, 368 files) and the `VP_City*` tone-curve assets are committed, the `.asset`, `.unity` and `.prefab` files through LFS because three terrains are over GitHub's 100 MB limit. With them go the entries of the 13 places in `TrackCatalog.asset` and `EditorBuildSettings.asset`. They are still build outputs: after a change to the generator or the data they are generated again and committed again, never edited by hand. |
| D-L82 | Repository | **The meshes of a generated location are FBX files, asked for by the customer (24 December 2026); this replaces the binary asset files of D-L53.** One `<layer>.fbx` per layer under `Generated/World`, written with Unity's FBX Exporter (`com.unity.formats.fbx`, an editor-only package) and read back by Unity's model importer (`GeoFbx.cs`); the builder writes them directly and `LocationWorld.ConvertToFbx` moved the 13 saved places and TestTown over without building them again. The ground's materials and pictures stay in `Terrain.asset`: FBX cannot hold them. **What FBX does not keep, and what is done about it:** the order of vertices and vertices alike in every respect (they come back as one: 5 to 40% fewer vertices a layer); positions are kept in centimetres at single precision (up to 0.5 mm off four kilometres out); a sliver under a square centimetre can close up and go (one triangle each in two meshes of Aktau and Aktobe); two vertices in one place facing within a degree or two become one; texture coordinates of four numbers (the name plates) are written as two sets and joined on import; the 24-byte vertex is packed again on import. Every mesh is compared with what it came from as it is written (triangles, area, position, facing, shading, picture, colours) and a place that fails is left as it was. Still generated, never edited by hand: a file changed in Blender is overwritten when the place is built again. **Not measured:** time to import the files on a fresh checkout, and the size of the built packs. |

## 3. Global constraints
Every task inherits these.
- Desktop PC, no VR. Windows first.
- Every city Core is ≥ **1.00 km²**, computed from its outline and shown on the location card.
- **No internet at runtime:** no map tiles, no geocoding, no downloads. The existing no-internet test covers the new locations.
- Data come only from §5.1 unless I approve another source in writing.
- Every data source is credited on the credits screen and in the docs.
- All names and UI text exist in Kazakh, Russian and English; Kazakh letters render on signs and maps.
- Frame rate: ≥ 144 fps on the recommended PC at High and ≥ 60 fps on the minimum PC at Low, as before, plus the iGPU preset (§12).
- One flight model for everything; air density comes from the location's height.
- No real brands or logos. Third-party assets are CC0 only and logged in `Assets/_Project/Art/ASSET_LICENSES.md`.
- `Track_expo`, `Track_expo_v1` and every existing venue and test keep working unchanged.

## 4. Anatomy of a location
**City**
| Zone | Size | Contains | Layers |
|---|---|---|---|
| **Core** | ≥ 1.00 km² (usually 1.0–1.6); outline agreed with the customer | Every street and building, trees, street furniture, landmarks | Map + Look + Landmark |
| **Ring** | Out to about 2.5 km from the centre (15–20 km²) | Every building as a simple block with a façade texture, every road as a flat strip, tree masses | Map, simplified |
| **Far** | To the horizon, 10–40 km | Terrain, water, skyline silhouettes, mountains | Silhouette |
| **Islands** | Patches of 100–300 m inside the Ring | A landmark that lies outside the Core, with its surroundings (a station, a monument on a hill, a TV tower) | As Core |

Flyable area: Core + Ring, ceiling 500 m above ground ❓. At the edge: a soft warning, then a reset, as on `Track_expo`.

**Nature**
| Zone | Size | Contains |
|---|---|---|
| **Hero** | 2 × 2 km (4 km²) ❓ | Detailed terrain, rocks, vegetation, water, signature formations |
| **Ring** | To 10 km | Terrain from elevation data with simpler cover |
| **Far** | To 40–60 km | Mountain and horizon silhouettes |

Ceiling 1,500 m above ground ❓.

## 5. Data sources: open maps and everything else
### 5.1 Used by default
| Source | What we take | Licence | What it obliges us to do | Access |
|---|---|---|---|---|
| **OpenStreetMap** | Streets with names (kk/ru/en), lanes and widths; building outlines, floors, heights, roof shapes; land use, parks, water, bridges; trees; power lines, fences; places of interest | ODbL 1.0 | Show "© OpenStreetMap contributors"; hand the derived database to anyone who asks | Geofabrik's daily Kazakhstan extract (one file for the whole country); Overpass only for small refreshes |
| **Overture Maps, buildings** | Outlines detected from imagery where OpenStreetMap has none; height, floors and roof shape where present | ODbL (it contains OpenStreetMap) | As above, plus credit to Overture | The `overturemaps` command-line tool, by bounding box |
| **Copernicus DEM GLO-30** | The shape of the terrain. It is a *surface* model at 30 m: it includes roofs and tree tops (handled in §7, step 5) | Copernicus free licence | The source notice and the no-liability sentence from the licence, copied exactly | Public bucket `copernicus-dem-30m`, no account |
| **NASADEM / SRTM** | Cross-check and gap filling | Public domain | Nothing | Free |
| **High Mountain Asia 8 m DEM** (NSIDC) | Finer mountains for Ile-Alatau, if its tiles cover the site | Open | Citation | Free NASA Earthdata login (mine) |
| **Meta + WRI canopy height, 1 m** | Where trees stand and how tall they are | CC BY 4.0 | Credit | Public bucket `dataforgood-fb-data`, no account |
| **ESA WorldCover, 10 m** | Ground type where nothing is mapped (grass, bare, shrub, water) | CC BY 4.0 | Credit | Public bucket `esa-worldcover` |
| **Copernicus Sentinel-2** | Ground colour for the Ring, the Far zone and nature | Free and open | Copernicus notice | Open archive |
| **Natural Earth** | The outline of Kazakhstan for the location menu | Public domain | Nothing | Free |
| **Wikidata** | Landmark facts: height, year, architect, coordinates | CC0 | Nothing | Free |
| **Poly Haven, ambientCG** | Materials, skies, some models | CC0 | Log in the asset list | Free |

### 5.2 Extra options that need the customer
| Option | What it gives | Condition |
|---|---|---|
| **State geoportal (map.gov.kz) and the national cartographic fund (nkgf.kz)** | The state holds 1:2,000 plans and aerial photo mosaics of cities and district centres: exact outlines, kerbs, heights, trees | A written permission that says what we may do with the data. Kept as a separate layer (D6) |
| **Akimats and building owners** | Drawings or 3D models of landmarks | One request can settle both the rights and the reference material |
| **A commercial data licence** (for example from 2GIS, whose maps show floor counts) | Floors for nearly every building | A contract; separate layer |
| **Photo walks by local people** | Reference photos of landmarks and typical streets | Appendix A; the photographer's written permission |
| **Drone photogrammetry by the customer's pilots** | 3D scans of monuments, rocks, old buildings | Flight permits. Kazakhstan's drone rules changed several times in 2026: check the current ones first |
| **Improving OpenStreetMap itself** | Floors, roof shapes and trees added on the spot with the StreetComplete Android app, or traced in an OpenStreetMap editor; they reach us with the next snapshot | Free; a good task for students in each city |
| **Bought or AI-generated 3D models** | A rough starting shape for a landmark | Check each licence; never a final asset without rework |

### 5.3 For reference only (looked at, never embedded)
Wikimedia Commons photos (licence per file; expect few photos of modern Kazakh buildings there, because of the panorama rule), Mapillary / KartaView / Panoramax street-level photos, the customer's photos and videos.

### 5.4 Not allowed
- **Google** (Maps, Earth, Street View, 3D Tiles), **Yandex**, **2GIS**, **Bing**, **Esri imagery**: no tracing, measuring, textures or data without a licence. (Inside OpenStreetMap editors, the imagery that OpenStreetMap is licensed to use may be traced *into OpenStreetMap*; it then reaches us as OpenStreetMap data.)
- **FABDEM**, **GlobalBuildingAtlas**, **Sentinel-2 cloudless 2018 and later**: non-commercial licences.
- Anything whose licence the agent could not read and record.

### 5.5 Licence rules
- `geo/sources.lock.json` records every download: URL, date, size, SHA-256, licence.
- `Docs/DATA_LICENSES.md` holds each licence's name, link, exact credit text and the date the agent read it. The credits screen is generated from it.
- **ODbL in practice.** The game is a "produced work": it needs the credit. The geodatabase is a "derived database": on request we hand it over under ODbL. `grgeo release <id>` writes that hand-over package.
- **Closed data never go into the open database.** Official or licensed data may replace a whole layer (for example an aerial photo as ground texture) but are not merged feature by feature with OpenStreetMap unless their terms allow release under ODbL. Stop and ask.
- I am not a lawyer. These are risk flags, not legal advice.

## 6. The 13 locations (proposal ❓)
Full starter list with coordinates, tiers and search names: `geo/locations.seed.yaml`. Its coordinates are approximate; L0 resolves them from the map.

| # | Location and district | Signature objects (hero objects in bold) | Character and special work | Rights picture |
|---|---|---|---|---|
| 1 | **Kyzylorda** (pilot): Central Square, Syr Darya embankment | **Aitbay mosque (1878)**, **railway station (1905)**, Central Square, embankment and bridges, Korkyt Ata monument, drama theatre | Flat, river, low-rise, large private-house areas | The two hero buildings are old and expected to be free |
| 2 | **Astana**: Nurzhol Boulevard, Khan Shatyr to Ak Orda (about 3.3 × 0.5 km) | **Baiterek**, **Khan Shatyr**, Ak Orda (outside shape only), Nur-Astana mosque, concert hall, golden towers; EXPO sphere and tall towers on the skyline | Flat steppe, wind, glass towers | All modern: permissions needed |
| 3 | **Almaty**: Abay Square, Dostyk Avenue, Republic Square (alternative: the historic centre around Panfilov Park with the 1907 cathedral) | **Hotel Kazakhstan**, **Kok-Tobe TV tower** (island), Palace of the Republic, cable car, Independence Monument | Steady slope, tree-lined streets, aryks, wires; **the mountain panorama** from real elevation data | Mostly Soviet-era: unclear, check each |
| 4 | **Shymkent**: Ordabasy Square, the citadel, Independence Park, Arbat | **Ordabasy Square**, **Shymkala citadel**, **Baidibek Bi monument** (island on its hill), Al-Farabi Square | Hills, private-house areas, aryks | Mostly modern |
| 5 | **Karaganda**: Bukhar-Zhyrau Avenue | **Miners' Palace of Culture (1952)**, **Miner's Glory monument**, Central Park, Karaganda hotel, Independence Stele | Stalin-era centre, wide avenue, long winter | Soviet-era: unclear |
| 6 | **Aktobe**: Abulkhair Khan Avenue | **Nur Gasyr mosque (2008)**, **St Nicholas Cathedral**, Shanyrak ensemble, First President's Park | Steppe city; mosque and cathedral face each other across the park | Modern |
| 7 | **Aktau**: seafront, microdistricts 1–4 | **Lighthouse on an apartment-block roof (1974)**, **Rock Trail and cliffs**, Eternal Flame, Yntymak Square | Caspian shore; panel microdistricts; most addresses are microdistrict and building numbers, not street names | Soviet-era and modern |
| 8 | **Oskemen**: the Strelka, where the Ulba meets the Irtysh | **Victory memorial on the Strelka**, Slavsky embankment, Republic Square, Zhastar park, city mosque | Two rivers, hills, trams | Mixed |
| 9 | **Pavlodar**: Irtysh embankment | **Mashkhur Zhusup mosque (2001)**, **Annunciation Cathedral**, embankment stairs and fountains, merchant houses | Wide river with a high bank, trams, long winter | Modern, plus old houses |
| 10 | **Turkistan**: Azret-Sultan reserve | **Mausoleum of Khoja Ahmed Yasawi (14th century)**, **citadel walls**, Rabia Sultan Begim mausoleum, Hilvet mosque; Karavan-Saray complex | Flat, historic, one dominant monument | Old monuments are free; the new complex is modern |
| 11 | **Charyn Canyon**: Valley of Castles | **Sandstone towers and walls**, the trail down to the river | 30 m elevation data cannot show the towers: sculpting, rock kits, scans | Natural |
| 12 | **Burabay**: Blue Bay | **Zhumbaktas rock**, **Okzhetpes cliff**, Bolektau hill | Lake, granite, pine forest from the canopy map | Natural |
| 13 | **Ile-Alatau**: Big Almaty Lake (alternative: Medeu to Shymbulak) | **The lake basin and the peak above it** | About 2,500 m up: thin air, spruce, scree, snow | Natural |

**Alternates.** Cities: Atyrau, Semey, Taraz, Kostanay, Oral, Petropavl, Taldykorgan, Kokshetau, Zhezkazgan, Temirtau, Ekibastuz. Nature: Bozzhyra (Mangystau), Kolsai and Kaindy lakes, Altyn-Emel, Bayanaul, Katon-Karagay, the former Aral seabed.

**How to choose the six.** (1) Where the customer's schools and pilots are: people fly best over places they know, and they are the reviewers. (2) Spread across the country. (3) Distinct looks. (4) Quality of the open data, from the L0 coverage table. (5) How many landmarks are free of rights.

## 7. `grgeo`: the data pipeline (Python, development PC only)
**Folders**
```
geo/
  grgeo/                      the tool: fetch, conflate, roads, terrain, trees, report, export
  tests/                      unit tests and fixtures: TestTown, DirtyTown, projection_fixtures.json
  locations.yaml              the 13 locations: the single source of truth (starts from locations.seed.yaml)
  overrides/<id>.yaml         manual fixes per location
  landmarks/<id>/<name>/      landmark.yaml, refs.md, generator script or source model
  cache/                      downloads (git-ignored; tens of GB)
  sources.lock.json           what was downloaded, from where, when, hash, licence
Assets/_Project/Data/Geo/<id>/              the built geodatabase (committed; a few MB)
Assets/_Project/Scripts/Geo/                GateRush.Geo: GeoProjection, GeoAnchor, LocationDatabase
Assets/_Project/Editor/Geo/                 GateRush.Geo.Editor: LocationBuilder and one generator per layer
Assets/_Project/Locations/_Kits/            shared kits: façades, roofs, street furniture, trees, materials
Assets/_Project/Locations/<id>/             authored scene, landmark prefabs, settings (committed)
Assets/_Project/Locations/<id>/Generated/   generated meshes and scene (git-ignored)
Tools/Blender/landmarks/, trees/, facades/  headless generators
Docs/locations/<id>/                        QA report, preview map, overlay, screenshots, review notes
Docs/locations/RIGHTS_REGISTER.md, Docs/DATA_LICENSES.md
```

**Test fixtures.** *TestTown* is a hand-written 400 × 400 m map that contains one of everything: a crossroads, a T-junction, a roundabout, a dual carriageway, a bridge over a river, a street on a 6% slope, a building with a courtyard, a building with no height, a tree row, a tram line, a power line. *DirtyTown* is the same map with deliberately broken data. Both pipeline and generators are developed test-first on them, because a real city takes minutes to build and TestTown takes seconds.

**Commands**
| Command | Does |
|---|---|
| `grgeo fetch <id or all>` | Downloads and verifies the sources into the cache; updates the lock file |
| `grgeo build <id or all>` | Cache → geodatabase. The same inputs give byte-identical output |
| `grgeo report <id or all>` | QA report and preview map |
| `grgeo check <id or all>` | Validates the schema, licences and overrides (reports orphans) and the output hash |
| `grgeo credits` | Writes the credit texts for the credits screen |
| `grgeo release <id>` | Writes the ODbL hand-over package |

**Steps of `build`**
1. **Clip and project.** Everything is cut to the Far radius and converted to local metres: east = +X, north = +Z, origin = the location's reference point, Y = height above sea level minus the origin's height. One definition of the projection, two implementations (Python and the existing C# `GeoProjection`), one shared fixture file. They must agree within 1 cm inside the Ring and 10 cm inside the Far radius, forward and back.
2. **Buildings.** OpenStreetMap polygons, including holes and `building:part`. Overture features that came from OpenStreetMap are joined by their source id. Overture's machine-detected outlines are added only where no OpenStreetMap building overlaps, and are marked as such.
   - *Height, first match wins:* (1) override → (2) OSM `height` → (3) OSM `building:levels` × floor height + roof → (4) Overture `height` → (5) Overture `num_floors` × floor height → (6) median of same-type neighbours within 150 m → (7) default for the type. The winner is stored as `height_source`.
   - *Floor heights (defaults in a config file):* Soviet housing 2.8 m; Stalin-era 3.3 m; modern housing 3.0 m; offices 3.6 m; shops 4.5 m; private houses 3.0 m plus roof. Add a 0.6 m plinth and a 0.6 m parapet.
   - *Type → style kit* (§8) from `building`, `amenity`, floors, outline shape, `start_date` and the surrounding land use.
3. **Streets.** The road graph with class, name, one-way, lanes, width, surface, sidewalks, lighting, bridge / tunnel / level, crossings, signals, bus stops, tram and rail tracks.
   - *Width, first match wins:* `width` → lanes × lane width (3.5 m main roads, 3.25 m tertiary, 3.0 m residential) → default by class: trunk 15, primary 14, secondary 10.5, tertiary 7, residential 6, living street 5.5, service 4, pedestrian 6, footway 2, path 1.2 m.
   - *Junctions:* the carriageway surface is the union of the buffered centre-lines; sidewalks are a second, wider buffer minus the carriageway; narrow gaps between parallel one-way roads become medians. L0 compares this with the `osm2streets` library and keeps the better one.
4. **Ground surfaces.** Exactly one class for every square metre: carriageway, sidewalk, paved square, yard, lawn, park, bare ground, sand, rock, water, rail, playground, parking. Mapped areas first; unmapped ground takes its class from the neighbourhood type and WorldCover. Stored as a raster: 0.5 m in the Core, 2 m in the Ring.
5. **Terrain.** The 30 m model includes roofs and tree tops, so ground height is estimated from samples at least 25 m from any building and outside tree canopy, then smoothed (about 80 m), with a low-percentile fallback where there is no open ground. Water is flat; rivers fall steadily downstream and are cut 2–4 m below their banks. Streets define the ground: terrain under a road follows the road's own smooth profile. Rasters: 1 m Core, 4 m Ring, 30 m Far.
6. **Trees.** Mapped trees and tree rows first. Then the 1 m canopy map: local height peaks outside buildings and roads become trees with a height and a crown size. Species come from a per-region table and the context (street row, yard, park, river bank, private garden).
7. **Water, lines, points.** Rivers, lakes, canals, fountains; power lines, cable cars, tram wires, fences, walls, above-ground pipes; lamps, signals, bus stops, benches, monuments. Where the map is silent, typical items (a lamp every 30 m on lit roads, fences around private plots) are generated and tagged "Look", not "Map".
8. **Names.** For every street and place: `name:kk`, `name:ru`, `name:en`; fallback kk → ru → en → `name`. `old_name` is kept as a second label, because people often use the old street names.
9. **Export and report.** The geodatabase (below) and `Docs/locations/<id>/report.md`: counts; the share of buildings by `height_source`; streets with and without names, lanes and widths; trees mapped versus detected; landmarks found by name; everything skipped or defaulted; data dates; a preview map coloured by data quality.

**Geodatabase, schema 1.** Fields may be added; a meaning never changes without a new schema number.
```
manifest.json             schema, id, origin {lat, lon, alt_msl}, zone outlines, source dates, content hash
cells/<cx>_<cz>.json.gz   200 m cells:
  buildings[] {id, outer[], holes[], height, min_height, levels, height_source, roof{shape, height},
               kit, colour, housenumber, name{kk,ru,en}, landmark, layer}
  roads[]     {id, class, centre[[x,y,z]], width, lanes_fwd, lanes_bwd, oneway, sidewalk, surface,
               bridge, tunnel, level, lit, name{kk,ru,en}, old_name}
  trees[]     {x, z, height, crown, species, source}
  points[]    {kind, x, z, heading}
  lines[]     {kind, path[], height}
  water[]     {kind, outer[], level, flow_dir}
rasters/                  height_core.r16, height_ring.r16, height_far.r16,
                          surface_core.png, surface_ring.png, canopy.r16
roads.graph.json          centre-line graph for maps, the autopilot and traffic
labels.json               street and place names with positions
```
Ids keep their origin: `osm:w123`, `overture:<id>`, `derived:<hash>`.

**Overrides** (`geo/overrides/<id>.yaml`): set a height, floors, kit or colour; delete, add or move a feature; mark an outline as a landmark. Each entry has a reason and a source. Entries are keyed by id **and** position, so a changed OpenStreetMap id is re-matched by position. Entries that match nothing are listed by `grgeo check`; they are never dropped silently.

## 8. Unity world generators
**Entry points**
- Menu `GateRush ▸ Locations ▸ Build…`, and the command line: `-executeMethod GateRush.Geo.Editor.LocationBuilder.BuildFromCommandLine -location <id> -layers <list or all>`.
- `LocationBuilder.Build(string locationId, LocationLayers layers, BuildOptions options)` returns a `BuildReport`. Each layer is an `ILayerGenerator` that can be re-run alone. The same geodatabase and generator version always give the same mesh hash.
- Authored content never points at generated assets directly: it refers to map features by id through `GeoAnchor` and the overrides. A clean clone plus one build command reproduces a location.
- If TRACK_EXPO's geo code already exists, keep its names, move it into `GateRush.Geo` without changing how `Track_expo` behaves, and record the mapping under Decisions.

**Layers**
| Layer | Must (acceptance) | Should (Standard) | Could (Plus) |
|---|---|---|---|
| Terrain and ground | Heights from data; surfaces per map | Material blend by surface class; flat pads under buildings; plinths on slopes | Puddles after rain, snow |
| Streets | Carriageways at the mapped place and width; junctions; bridges with clearance | Lane markings, kerbs (0.15 m), sidewalks, crossings, signals, bus stops | Manholes, patches, tram wires |
| Buildings | Every outline at the mapped place; height from data or default; the right type | Façade kit by type and era, roof by shape, entrances, balconies, house-number plates | Fake-interior windows, shop fronts from mapped shops, lit windows at night |
| Vegetation | Trees where the data show them, in the right height class | Species by region, tree rows, yard greenery | Seasons |
| Furniture and obstacles | Nothing | Lamps; power lines and cable cars with colliders; fences; generic parked cars | Wires between poles in private-house streets, moving traffic |
| Water | Rivers, lakes and sea at the mapped place | Flow direction, banks, embankment walls | Waves, ice |
| Names | Street-name plates and map labels in Kazakh and Russian | The typical blue plate; abbreviations for long names | Old names as a second line |
| Profile | `LocationProfile` exported from the geodatabase | Spawn points, benchmark path, map image | Teaching airspace layer |

**Style kits for Kazakhstan.** Each kit has a façade atlas baked from parametric Blender modules (windows, balconies, entrances, panel seams), a roof set, detail meshes and three colour palettes.
| Kit | Typical for | Signature details |
|---|---|---|
| `panel5` | 5-storey Soviet blocks, everywhere | Panel seams or pale silicate brick; 4–6 entrances with canopies; balconies glazed every which way; a gas pipe along the façade |
| `panel9` | 9-storey slabs, 12–16-storey point blocks | Loggias, lift-machine boxes on flat roofs, slabs 100–200 m long |
| `stalin` | 2–4-storey centres of the 1930s–50s (Karaganda, Almaty, Oskemen, Pavlodar) | Ochre and pink plaster, cornices, arches into yards, hip roofs, columned culture palaces |
| `modern_res` | Housing towers since 2000 (Astana, Almaty, Shymkent, Aktau) | Beige and brown cassette cladding, glazed balconies, shops in a podium |
| `glass_office` | Towers, business centres, malls | Curtain walls, tinted and gold glass |
| `private_house` | 1–2-storey houses on fenced plots (Shymkent, Kyzylorda, Turkistan, every Ring) | Metal hip and gable roofs in red, blue, green; gates; outbuildings; yellow gas pipes arching over driveways |
| `public_soviet` | Schools, hospitals, akimats, cinemas | H- and U-shaped schools, portico entrances |
| `industrial` | Sheds, plants, garage rows, boiler houses | Corrugated walls, chimneys, heating pipes on supports with U-loops |
| `religious_generic` | Neighbourhood mosques and churches that are not landmarks | Dome and minaret, or onion domes, as simple masses |
| `historic_south` | Old fabric in Turkistan, Shymkent, Kyzylorda | Fired brick, flat roofs, courtyards |

Street kit: lamps, signals, generic bus stops, blue name plates, benches, bins, kiosks, blank billboards, fences, playground sets, aryks (street ditches), poplar rows.

**Rendering and collision**
- Building detail by distance: full façade geometry near; flat walls with the façade atlas further out; merged plain blocks per 200 m cell in the Ring; skyline cards in the Far zone.
- One shared façade material with texture arrays, so thousands of buildings draw in a few batches. The L0 spike measures Unity's GPU Resident Drawer (it needs the Forward+ path) and GPU occlusion culling; keep them only where they measure faster. On integrated graphics they may cost more than they save.
- Trees: 8–10 species × 3 variants, three detail levels down to a card, instanced.
- Colliders: buildings as static mesh colliders from their plain shape; trees as trunk plus crown; lamps, poles, wires and cable-car cables as capsules. A quad at 40 m/s must not pass through a wire or a fence.
- Lighting: realtime sun, sky ambient, reflection probes at landmarks. No baked lightmaps, because the scene is generated.

## 9. Landmarks (by hand)
**What "by hand" means ❓** Each landmark is authored on its own from reference photos and dimensions; it does not come out of the generic building generator. *How* it is authored is chosen per object:

| Route | Best for | How |
|---|---|---|
| **Scripted** | Geometric and modern shapes: towers, domes, stelae, glass volumes | The agent writes a parametric Blender script from dimensions and photos and runs it headless; quick to correct |
| **Artist** | Ornate or organic shapes: carved façades, sculpture groups | A 3D artist (not the agent) works from the same reference pack |
| **Scan** | Rocks, statues, old masonry | Ground or drone photos → RealityScan, Meshroom or OpenDroneMap → clean-up, simplification, baked textures |
| **Stand-in** | No rights or no references yet | An "Inspired" variant or a plain mass, swapped later |

Limit to keep in mind: Scripted models reach a recognisable silhouette and correct proportions. Postcard quality on ornate buildings needs an artist or a scan.

**Tiers**
| Tier | What | Fidelity | Triangles (closest level) | Per city (minimum ❓) |
|---|---|---|---|---|
| A | The object people name first | Key dimensions within 2%; reads correctly from every side at 20 m; its own materials | 20–60k | 1–2 |
| B | Well-known buildings, large monuments | Massing and main façade features; dimensions within 5%; reads from 50 m | 5–20k | 3–5 |
| C | Small recognisable things: stelae, fountains, arches, city-name letters, a typical bus stop | Simple but individual | 0.5–5k | 5–10 |

**A landmark folder** (`geo/landmarks/<location>/<name>/`)
- `landmark.yaml`: names kk/ru/en; the map ids of the outlines it replaces; anchor (latitude, longitude, heading); tier; route; mode (faithful / inspired / mass); key dimensions with their sources; acceptance views.
- `refs.md`: every reference image with its source and licence. The images themselves are committed only if their licence allows it.
- The generator script or source model, the exported model, and the Unity prefab with detail levels, collider and night-lighting slots.

**Placement.** A `GeoAnchor` puts the prefab at its coordinates, and the generic building on the same outline is removed. An automated test checks that the model's ground outline overlaps the mapped outline (overlap ratio ≥ 0.8) and that the anchor is within 1 m.

**Rights register** (`Docs/locations/RIGHTS_REGISTER.md`). One row per landmark: type, year, author and year of death if known, status, who to ask, decision, permission document, reference sources, model author, reviewer sign-off.
- Rule of thumb: copyright lasts for the author's life plus 70 years. In 2026 that frees works whose author died in 1955 or earlier (transitional rules can differ; when unsure, treat the work as protected). Buildings from before 1917 are safe in practice; Soviet-era ones are unclear and treated as protected; modern ones are protected.
- Kazakhstan allows using images of protected buildings only incidentally and non-commercially. A simulator location built around a building is neither.
- Sculptures and monuments are works too. Statues of people need care with likeness and respect: good quality, or leave them out.
- State symbols (flag, emblem) only after the customer confirms, in the official proportions and colours.

**Who decides "recognisable".** Not the agent. Three to five local people per city answer the form in Appendix B from unlabelled screenshots.

## 10. Natural locations
- **Terrain:** Unity Terrain from elevation data resampled to 1–2 m, then a detail pass (erosion, rock strata, scree) that must stay close to the source: at the source's own resolution the difference is ≤ 3 m RMS ❓.
- **What 30 m data cannot show:** canyon towers, overhangs, boulders. They come from rock kits placed by slope rules, plus hand-made or scanned signature formations placed by anchors. Steep faces use triplanar materials.
- **Vegetation:** by rule (height, slope, aspect, land cover) and the canopy map; species per site.
- **Water:** lake levels, river beds and water colour per site.
- **Far zone:** real peaks from coarse elevation data out to 40–60 km; snow line by height.
- **Physics:** air density from height (standard atmosphere). At about 2,500 m the air is 22% thinner than at sea level, so the same quad has about a fifth less thrust. Temperature affects the battery through the existing weather system. Mountain wind presets.

| Site | Signature formations (by hand) | Special |
|---|---|---|
| Charyn | Towers and walls of the Valley of Castles | A sculpted canyon; scans if the customer can shoot there (national park rules) |
| Burabay | Zhumbaktas rock, Okzhetpes cliff | Dense forest from the canopy map; the lake |
| Ile-Alatau | The lake basin and the peak above it | 8 m data if available; thin air; snow |

## 11. Integration with the rest of the simulator
| With | What is added |
|---|---|
| **Menu** | A location screen with a map of Kazakhstan and 13 pins. A card per location: names in three languages, height above sea level, usual wind, Core area, landmark list, data date, size on disk |
| **Free flight** (ED3) | At least 6 spawn points per location: an open square or park for beginners, a rooftop, a landmark view, a street canyon. Boundaries and ceiling |
| **`LocationProfile`** (ED6) | Exported from the geodatabase: bounds, height map, surface types, open flat areas, tall structures, road paths, water, top-down map image. New fields: geographic origin, height above sea level, air density, climate defaults, capability flags, obstacle-height map (2 m), teaching no-fly zones. The Location Analyzer stays for hand-built venues |
| **Scenarios** (ED6) | The matrix grows to 10 scenarios × every location × 3 seeds. No "not applicable" results: placement rules adapt (no river → the flood fills the lowest streets). Full matrix nightly, a small subset per commit |
| **Mission map** (ED7) | Each location's offline map is rendered from our own data, with street names |
| **MAVLink** (ED7) | Home position = real latitude, longitude and height. Test: 500 m north in the simulator gives the right change in latitude within 0.5 m. Manual check in QGroundControl on two cities: the track runs along the real streets |
| **Racing and track editor** (ED5) | The editor works on every location; one sample course per location ❓ |
| **Weather** (F4) | Climate defaults per location (wind, temperature) and the lighting presets it has |
| **Teaching airspace layer** ❓ | No-fly zones (airports, government quarters) drawn on the map and enforced by the existing geofence rules. Boundaries are supplied or approved by the customer and labelled "for training, not for real flight planning" |
| **Installer** (ED9) | One content pack per location plus one shared kit pack; locations selectable at install; the game lists what is installed |
| **Languages** (F7) | Location, district and street names from data; UI strings through the tables; Kazakh marked "needs native review" |

## 12. Performance and size budgets
Targets, with the rows the L0 spike could measure replaced by measured limits; from L2 on they are regression tests.

| | High | Low | School PC (iGPU preset) |
|---|---|---|---|
| Frame rate on the benchmark path (1080p; 720p for iGPU) | ≥ 144 | ≥ 60 | ≥ 30 ❓ |
| Slowest 1% of frames | ≥ 90 | ≥ 45 | ≥ 24 |
| Triangles in view | ≤ 4 M | ≤ 2 M | ≤ 0.8 M |
| Things drawn a frame (draw calls) | ≤ 1,500 | ≤ 1,200 | ≤ 800 |
| Graphics memory | ≤ 4 GB (geometry ≤ 0.6 GB) | ≤ 2.5 GB (geometry ≤ 0.4 GB) | ≤ 1.5 GB (geometry ≤ 0.3 GB) |
| Process memory | ≤ 8 GB | ≤ 5 GB | ≤ 4 GB |
| Load time from SSD | ≤ 30 s | ≤ 45 s | ≤ 60 s |
| Full building detail out to | 250 m | 150 m | 100 m |
| Ring drawn | Full | Full, simpler | 800 m plus skyline |

**Measured in L0** (`Docs/spikes/performance.md`): a synthetic 19.4 km² city, in the editor, on a GTX 1650 Ti at 1080p: 164 frames a second on High (slowest 1%: 121) with 0.8 M triangles and 1,200 draw calls in view; 159 with 2.5 M triangles. The limit is the number of things drawn, not triangles. Draw-call and triangle rows above come from that run; the frame-rate rows are the targets, met there on High and Low. Memory rows with textures, load time and the Intel-graphics column are **not measured yet**: they need the pilot city's build (L2) and a PC whose Intel graphics can be selected.

- **Benchmark path:** a 90 s scripted flight per location, flown by the autopilot (a recorded camera path until the autopilot exists): street level through the Core at 100 km/h, a climb to 150 m, a full turn, a dive past the main landmark.
- **Disk:** ≤ 1.2 GB per location pack, ≤ 3 GB for the shared kits, ≤ 15 GB for all thirteen ❓.

## 13. Acceptance tests (proposed) and review focus
The TZ states no acceptance criteria, so these are proposed to the customer. They define the *Standard* level.

| # | Test | Passes when |
|---|---|---|
| 1 | Count | 10 city and 3 natural locations can be chosen and loaded in the build; Astana, Almaty, Shymkent and Kyzylorda are among them |
| 2 | Area | Each city Core is ≥ 1.00 km² by its outline; the value is on the card and in the report |
| 3 | Streets: complete | Every mapped street of the Core exists in the scene: all classes down to residential, pedestrian and living streets, and service roads longer than 30 m |
| 4 | Streets: position | Generated centre-lines lie within 1.5 m of the snapshot at 95% of sampled points; widths follow the rules of §7 |
| 5 | Streets: names | Names on plates and on the map equal the snapshot's Kazakh and Russian names |
| 6 | Buildings | ≥ 98% of Core outlines are present within 1 m; the report states the share with real heights |
| 7 | Overlay proof | `Docs/locations/<id>/overlay.png`: a top-down picture of the scene with the map drawn over it |
| 8 | Landmarks | Every agreed landmark is individually modelled, passes its dimension and outline tests, and has a rights-register row |
| 9 | Recognition | From 3 unlabelled screenshots, at least 4 of 5 local reviewers name the place ❓; their "what is wrong" lists are closed or answered |
| 10 | Nature | Hero area ≥ 4 km² ❓ from real elevation data within the tolerance; at least 2 signature formations by hand; side-by-side pictures with reference views |
| 11 | Performance | §12 on the benchmark path, on all presets |
| 12 | Modules | Free flight works; all 10 scenarios validate; the MAVLink position test passes |
| 13 | Offline and credits | No network use; every source that was used is on the credits screen |

**Review focus.** Five things the TZ implies that the tests above would not catch. Each gets its own test in the milestone that owns the code.
1. **Dirty or missing map data** (open polygons, self-crossing outlines, no heights, unnamed streets, duplicated ways). Expected: the build finishes, nothing crashes, every skipped or defaulted feature is in the report. → DirtyTown, L1 and L2.
2. **Slopes** (Almaty, Oskemen, mountains). Expected: no building floats or sinks (gap at the wall base ≤ 5 cm; the plinth covers the fall), and no road cuts through the ground. → TestTown's sloped street, L2.
3. **Things on several levels** (bridges, overpasses, underpasses, tunnels). Expected: a quad can fly under a bridge; surfaces on different levels never share a plane; tunnels are skipped with a note in the report. → TestTown's bridge, L2.
4. **Rebuilding after a new map snapshot.** Expected: overrides, landmark placements and authored work survive; orphaned overrides are reported, not dropped. → L1 and L3.
5. **Names.** Expected: fallback order kk → ru → en; all Kazakh letters (ә ғ қ ң ө ұ ү һ і) on plates and maps; very long names fit or abbreviate; Aktau's numbered microdistricts get sensible labels. → L2.

## 14. Milestones
| # | Milestone | Done when |
|---|---|---|
| L0 | Orientation, spikes, proposal | Project state written up; machine check; every licence read and `Docs/DATA_LICENSES.md` started; every seed coordinate resolved from the map; a data-coverage table and a proposal map for all 13 candidates and the alternates; spike results (data, streets, terrain, performance, façade, landmark, nature); rights register started; §16 questions sent; **the list, the Core outlines and the landmark lists confirmed by me** |
| L1 | `grgeo` pipeline | `fetch`, `build`, `report`, `check`, `credits`, `release` work for the pilot city and two more; a second run gives byte-identical output; projection fixtures agree with Unity to 1 cm; DirtyTown builds; QA report and preview map exist; every download is in the lock file |
| L2 | Unity generators | TestTown builds from a clean clone with one command and passes the generator tests; the pilot city's Core, Ring and Far zone are generated; acceptance tests 2–7 pass; first kits (`panel5`, `panel9`, `private_house`, `public_soviet`, street kit) and 4 tree species; budgets met on High and Low |
| L3 | Landmark workflow; pilot city complete | Landmark pipeline (spec → Blender → prefab → anchor → outline swap) with its tests; the pilot's agreed landmarks done; `LocationProfile` exported; free flight and the location card work; a review build and the form sent to locals; fixes applied; **measured hours per tier and per city, and a forecast for the other twelve, reported to me** |
| L4 | Astana, Almaty, Shymkent | Each passes §13. Adds the glass and modern kits; slopes proven on Almaty; the mountain Far zone; the cable car; private-house areas and a hill island on Shymkent |
| L5 | Six more cities | Each passes §13. Remaining kits (`stalin`, `industrial`, `historic_south`, `religious_generic`); sea and cliffs (Aktau); two rivers (Oskemen) |
| L6 | Natural locations | The nature pipeline (terrain detail, rock kits, vegetation rules, water) and the three sites pass §13; the thin-air effect is verified in flight |
| L7 | Integration and packaging | For all 13: scenario matrix, mission map, MAVLink check, sample course and airspace layer if approved, weather defaults; content packs and installer components; iGPU numbers; the *Plus* items that were approved |
| L8 | Local review and hand-over | Every city reviewed by locals and the fixes closed; credits screen complete; ODbL hand-over packages; rights register complete; a written yearly update procedure; the acceptance report per §13 |

L1 and L2 can run in parallel once schema 1 and TestTown exist. Landmarks (Blender) run in parallel with everything from L3 on. L6 shares only the projection, the canopy step and the profile export with the cities.

## 15. Changes to earlier plans
- **`TRACK_EXPO_PLAN.md`:** its geo code becomes the shared `GateRush.Geo` module. `Track_expo` and `Track_expo_v1` do not change.
- **`EDU_PLAN.md`:** the "not covered" note becomes "TZ items 1–3". §7: profiles of the 13 locations are exported from the geodatabase, and the scenario matrix includes them; question 7 in its §13 (real places of Kazakhstan?) is answered by this TZ item. §8: every location has real coordinates. §10: location packs in the installer; the iGPU preset must also cover the cities if the customer wants them on school PCs.
- **`PHASE3_PLAN.md`:** Strike Range stays off the real cities (D13).
- **If a prerequisite is not built yet** (`LocationProfile`, quality presets, the Blender pipeline, the three-language tables, the autopilot), build the smallest shared version here, in the form both plans need.

## 16. Вопросы заказчику (готово к отправке)
1. **Пункты 1–3 ТЗ.** Пришлите их, чтобы проверить, что все требования учтены.
2. **Шесть городов.** Какие города нужны кроме Астаны, Алматы, Шымкента и Кызылорды? Наше предложение: Караганда, Актобе, Актау, Усть-Каменогорск, Павлодар, Туркестан. Важно, где находятся ваши учебные центры и пилоты.
3. **Природные локации.** Наше предложение: Чарынский каньон (Долина замков), Бурабай (Голубой залив, Жумбактас и Окжетпес), Иле-Алатау (Большое Алматинское озеро или Медеу — Шымбулак). Подходит ли?
4. **Район в каждом городе.** Какой участок площадью от 1 кв. км нужен: центр, конкретные улицы? Можно отметить на карте. Для Астаны: бульвар Нуржол (Байтерек) или район ЭКСПО, который уже есть в симуляторе?
5. **Узнаваемые объекты.** Утвердите список по каждому городу (мы пришлём свой). Сколько объектов на город считается достаточным?
6. **Что значит «вручную».** Достаточно ли, что каждый узнаваемый объект моделируется отдельно по фотографиям и размерам (в том числе скриптами в Blender), или нужен 3D-художник? Допустима ли фотограмметрия (3D-модель по фотографиям)?
7. **Права на объекты.** В Казахстане нет «свободы панорамы», современные здания и памятники охраняются авторским правом. Кто получает разрешения правообладателей (акиматы, владельцы, архитекторы)? Если разрешения нет, согласны ли вы на «похожий по силуэту, но не копию»?
8. **Официальные данные.** Можете ли вы запросить планы городов масштаба 1:2000, ортофотопланы или 3D-модели объектов (геопортал НИПД map.gov.kz, Национальный фонд пространственных данных, акиматы)? На каких условиях их можно использовать в продукте?
9. **Открытые данные.** Основа — карта OpenStreetMap. По её лицензии собранную нами базу данных по городу нужно передавать любому, кто попросит. Есть ли возражения?
10. **Фотосъёмка.** Могут ли ваши люди в городах снять объекты по памятке (приложение А)? Есть ли возможность и разрешения на съёмку с дрона?
11. **Проверка узнаваемости.** Сможете ли дать по 3–5 местных жителей на каждый город для отзыва (приложение Б)?
12. **Время суток и сезоны.** Нужны ли ночь и зима? Для каких локаций?
13. **Движение и люди.** Нужны ли на улицах машины и пешеходы (стоящие или движущиеся)?
14. **Компьютеры.** Должны ли города работать на встроенной графике школьных компьютеров? Какая минимальная частота кадров допустима?
15. **Размер.** Допустимо ли 10–15 ГБ на все локации при установке локаций по выбору?
16. **Запретные зоны.** Показывать ли учебный слой зон, запретных для полётов (аэропорты, правительственные кварталы)? Кто предоставит границы зон?
17. **Сроки и приоритет.** Что важнее и к каким датам: локации, режим AI Bench, учебный комплекс (пункты 5–11)? Какие города нужны первыми?
18. **Государственные символы.** Можно ли показывать флаг и герб на зданиях?
19. **Обновление.** Как часто обновлять города по карте (например, раз в год)?
20. **Приёмка.** Согласны ли вы с критериями приёмки из раздела 13?

## 17. Risks
| Risk | Mitigation |
|---|---|
| Open data are thin in smaller cities (few heights, few trees, unmapped private houses) | The L0 coverage table before any promise; machine-detected outlines and the canopy map as fallback; student mapping with StreetComplete; overrides; official data if the customer can get them |
| Landmark rights | Rights register; faithful copies only with a record; Inspired stand-ins; the customer obtains permissions; old monuments first |
| Landmark effort and quality across about 120 objects | Pilot city first, then a forecast; tiers; three production routes; a 3D artist or scans for ornate hero objects |
| "Recognisable" is a matter of opinion | A fixed review form with local reviewers; the three-layer promise agreed up front |
| Big open cities cost frame rate | Zones, detail by distance, shared façade material, instancing, measured budgets, a benchmark path per location |
| School PCs with integrated graphics | iGPU preset with a short Ring; ask for the PC spec; cities may be an optional install there |
| 30 m elevation data are coarse (city bumps, canyon walls) | Ground estimated from open areas and streets; rock kits and hand-made formations; 8 m data in the mountains if available |
| Slopes, bridges and broken data break generators | TestTown and DirtyTown fixtures; the review-focus tests |
| Manual work lost on rebuild | Overrides keyed by id and position; authored scene kept apart; orphan report; rebuild test |
| The map changes or is wrong | Dated snapshots; fixes go into OpenStreetMap or the overrides; a yearly update procedure |
| Licence mistakes (closed data mixed into the open database, forbidden imagery) | §5 rules; lock file; licence texts read by the agent; stop-and-ask on any new source |
| Sensitive places and uses | D13; plain blocks for restricted sites; the teaching airspace layer; no combat modes on real cities |
| Repository and installer size | Generated meshes not committed; content packs per location; size budget |
| Schedule against AI Bench and the Education Suite | AI Bench first; ask the customer for priorities; pilot city gives real numbers before committing to dates |

## Appendix A. Памятка: как снять объект для 3D-модели
1. С земли, телефоном или камерой, разрешение обычно не нужно. Для съёмки с дрона сначала получите действующие разрешения.
2. Погода: пасмурно или ровный свет без резких теней, без дождя и снега.
3. Обойдите объект по кругу: кадр каждые 2–3 шага, соседние кадры перекрываются на 60–80 %. Три «этажа»: с уровня глаз, с поднятой руки или монопода, и общие планы издалека.
4. Отдельно снимите: общий вид с четырёх сторон и с углов; крупно — вход, орнамент, таблички, фактуру стен, крышу (если видна).
5. Один раз положите в кадр предмет известной длины (рулетка на 2 м у стены).
6. Не меняйте зум. Без сверхширокого объектива, портретного режима и HDR. Резкость важнее красоты.
7. Без людей крупным планом и без автомобильных номеров (или их потом размоют).
8. Здание: 80–300 фото. Памятник: 40–100 фото. Видео 4K с обходом — как дополнение.
9. Запишите: название, адрес или координаты, дату, автора съёмки и его согласие на использование снимков в проекте.
10. Сложите всё в папку `Docs/reference/locations/<город>/<объект>/`.

## Appendix B. Форма отзыва местного жителя
Показываются 3 снимка экрана без подписей и короткий пролёт.
1. Что это за место? (город, район, улица)
2. За сколько секунд вы его узнали? По чему именно?
3. Назовите три вещи, которые выглядят неправильно.
4. Какого объекта не хватает в первую очередь?
5. Улицы и перекрёстки на своих местах? Если нет — где ошибка?
6. Оценка сходства от 1 до 5 и любой комментарий.
