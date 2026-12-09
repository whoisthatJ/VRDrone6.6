# Prompt for the Claude Code agent: Locations (TZ item 4)

> Before pasting:
> 1. Put `LOCATIONS_PLAN.md` in the project root.
> 2. Put `LOCATIONS_TZ_ru.md` in `Docs/reference/`.
> 3. Put `locations.seed.yaml` in a new folder `geo/` in the project root.
> 4. On this PC you need: Python 3.11 or newer, Blender (the version already used for the quads, or a current LTS), about 40 GB of free disk space, and an internet connection. Internet is needed only while the agent downloads map data; the simulator itself stays offline.
> 5. Optional: photos of landmarks in `Docs/reference/locations/<city>/<object>/` (plan, Appendix A), and a free NASA Earthdata account (only for the finer mountain data).
> 6. Send the customer the questions in plan §16. The agent starts with the defaults meanwhile.
> 7. Paste everything below the line into Claude Code on the PC with the project.

---

You are a senior Unity engineer and technical artist continuing **GateRush**, a **desktop PC** drone simulator (no VR). This phase adds **13 real locations of Kazakhstan**: 10 city districts of at least 1 km² each and 3 natural areas.

- **Requirements:** `Docs/reference/LOCATIONS_TZ_ru.md` (TZ item 4 as received, in Russian). If anything conflicts with it, the TZ wins.
- **Design, decisions, data sources, budgets, tests, milestones:** `LOCATIONS_PLAN.md`. Follow it. If you deviate, update it in the same commit under "Decisions".
- **Starter list:** `geo/locations.seed.yaml`. It is a proposal with approximate coordinates. Nothing is built from it until L0 has resolved it and I have confirmed it.
- **Priority:** AI Bench milestones B1–B2 come first. If this work competes with them or with the Education Suite for time, stop and ask me which goes first.

## Process
- Use the **superpowers** skills if installed:
  - `superpowers:writing-plans` before each milestone. L1 (Python pipeline), L2 (Unity generators), L3 (landmark workflow) and L6 (nature) are separate sub-projects: write one task plan for each, carrying the plan's schema, names and test values;
  - `superpowers:test-driven-development` for all logic: projection, conflation, the height and width rules, junction geometry, the terrain estimate, tree detection, overrides, name fallback, and every generator on TestTown and DirtyTown;
  - `superpowers:dispatching-parallel-agents` for independent work: the L0 spikes; L1 and L2 once schema 1 and TestTown exist; landmarks alongside everything from L3 on;
  - `superpowers:systematic-debugging` for bugs;
  - `superpowers:verification-before-completion` before you report a milestone as done.
- Unity skills. Open the `using-unity` index and read a skill's page before acting on it. Skill names differ between versions; pick the closest.
  - `unity-cli` for everything in the Editor: `unity status` first, save the console cursor, drive the Editor with `unity command` (including `script eval`), and finish with zero console errors. Never hand-edit `.unity`, `.prefab`, `.mat` or `.asset` YAML. Make a restore point (a clean commit) before changing the project. Look up Unity APIs in the docs for **this project's Unity version**, not from memory.
  - `fix-3d-physics-collisions` for colliders on buildings, trees and wires; `localize-unity-project` and `optimize-text-mesh-pro` for names, street plates and Kazakh letters; `ui` / `ui-uitk` for the location screen; `unity-package-management` for packages; `urp-postprocessing` for haze and lighting presets; `initialize-ai-navigation` only if moving traffic is approved.
- All content is produced by **repeatable tools**: `grgeo` commands, Blender scripts run headless, and Editor generators with `-executeMethod` entry points. A clean clone plus the documented commands must rebuild every location.
- One commit per milestone (`L<n>: <summary>`), LFS for binaries. Generated location meshes are **not** committed (plan D5). Keep **all existing tests green**.

## First: orient (L0). No production content in this milestone.
1. Read `Docs/reference/LOCATIONS_TZ_ru.md`, then `LOCATIONS_PLAN.md`, then skim the plans it lists under "Builds on".
2. Inspect the project and update `Docs/project_state.md`. For this phase, list what exists of: the geo code from TRACK_EXPO (`GeoProjection`, importer, overrides, zones, cells, impostors), `LocationProfile` and the Location Analyzer, quality presets (including iGPU), the Blender pipeline, string tables, the autopilot, the rendering path (Forward or Forward+), and the Unity version.
3. Check the machine and tell me what is missing: Python version, Blender, free disk space, access to the data hosts, Git LFS, the graphics card.
4. **Licences.** Open the licence page of every source in plan §5.1, read it, and start `Docs/DATA_LICENSES.md`: name, link, what it obliges us to do, the exact credit text, the date you read it. If a licence differs from the plan's table, stop and tell me.
5. **Resolve the starter list.** Download the Kazakhstan extract once. For every location in the seed file, find the places by name, write exact coordinates and map ids to `geo/locations.yaml`, and list what you could not find. Do the same for the city centres of the alternates.
6. **Coverage table** for all candidates (the 13 and the alternates): buildings in a 1 km² centre and in the Ring; the share with a height or floor count; named streets; streets with lanes or width; mapped trees; outlines found only in Overture; whether canopy data exist. Render a **proposal map** per location (`Docs/locations/<id>/proposal.png`) with a suggested Core outline of at least 1.00 km², the Ring, and the landmarks you found. These go to the customer.
7. Run these **spikes in parallel**, each in a small time box, and write each result to `Docs/spikes/<name>.md`:
   - **Data.** The pilot city end to end, by hand: every §5.1 source fetched, clipped and overlaid; what is missing.
   - **Streets.** The plan's buffer-union junctions against the `osm2streets` library on three real junctions of the pilot city: a crossroads, a dual carriageway with a roundabout, a bridge. Pictures; pick one.
   - **Terrain.** The ground estimate of plan §7 step 5 on a sloped, dense part of Almaty and on flat Kyzylorda; residuals and pictures.
   - **Performance.** A synthetic 20 km² city at the plan's densities (plain blocks, trees, lamps) on High, Low and the iGPU preset; GPU Resident Drawer and GPU occlusion culling on and off; memory; whether cell streaming is needed. Replace the proposed budgets in plan §12 with measured ones.
   - **Façade.** One 5-storey and one 9-storey panel block from a first kit at three detail levels, next to a reference photo.
   - **Landmark.** One old building of the pilot city (the railway station or the Aitbay mosque) end to end: reference list → Blender script → prefab → anchor → outline swap. Report the hours spent.
   - **Nature.** 2 × 2 km of Charyn from the elevation data, to show what is missing; whether the 8 m data cover Ile-Alatau; canopy data on Burabay.
8. Start `Docs/locations/RIGHTS_REGISTER.md` from the seed list. For each landmark find the year and the author (Wikidata, Wikipedia), set a status, and mark what needs permission.
9. Post the coverage table and proposal maps, the spike results with your recommendation for each open choice, the rights register, and the L1 task plan. **Then wait for me** to confirm the list of 13, the Core outlines and the landmark lists. While you wait you may build L1 and L2 on TestTown and on the map layer of the pilot city (the city is fixed by the TZ; only its Core outline can still move).

## Hard rules
- **Sources.** Only the sources in plan §5.1. Before using anything else (another dataset, a paid tool, an account, official data, a bought model), ask me. Never use Google, Yandex, 2GIS, Bing or Esri imagery or data: not for tracing, measuring, textures or reference geometry. No scraping of map tiles. Use the Geofabrik extract for bulk data and keep Overpass for small queries within its fair-use policy.
- **Licences.** Read each licence yourself when you download; record it in `Docs/DATA_LICENSES.md` and `geo/sources.lock.json`; generate the credits screen from that file. Do not rely on the plan's table.
- **The open database stays open.** The geodatabase contains open data only and must be publishable under ODbL at any time. Official or licensed data, if I ever provide them, live in a separate layer and are never merged feature by feature with OpenStreetMap unless I confirm their terms allow it.
- **Offline product.** No map tiles, geocoding, elevation services or downloads at runtime. Everything is baked. Extend the existing no-internet test to load every location.
- **Regenerate, never hand-edit.** Generated content is never edited by hand. Manual work goes into `geo/overrides/`, the landmark folders and the authored scene. A rebuild must keep it; orphaned overrides are reported, never dropped. Before any rebuild that could lose manual work, stop and ask.
- **Deterministic.** The same inputs give the same geodatabase bytes and the same mesh hashes. No timestamps in outputs; every random choice uses a fixed seed derived from the feature id.
- **Streets follow the map.** Never move, straighten, widen or drop a street to make generation easier. If the map is wrong, fix it through an override with a source, or propose an OpenStreetMap edit to me.
- **Core area.** A city Core never falls below 1.00 km².
- **Landmarks.** No faithful copy without a rights-register row I approved; meanwhile use an Inspired stand-in or a plain mass, as swappable prefabs. Reference images only from allowed sources, each listed with its licence in `refs.md`. No real brands, logos or shop names. State symbols only after I confirm. Statues of people: good quality or leave them out, and ask me.
- **Sensitive places.** Military sites, prisons and the like are plain low blocks with no labels and no detail beyond the open map. No combat or strike modes on real-city locations.
- **Privacy.** No readable faces or number plates in any texture, including scans.
- **Credentials.** Never ask me to paste a password or token into the chat. Use environment variables or a local credentials file outside the repo, and never commit them.
- **Same physics.** Collisions, wind and thin air go through the existing flight model. Air density comes from the location's height.
- **Three languages.** Names come from the data with the fallback order of plan §7; UI strings go through the string tables; write Russian first and mark Kazakh "needs native review". Check that every Kazakh letter renders on plates and maps.
- **Performance.** Meet the budgets of plan §12 on the benchmark path of every location. Profile every milestone from L2 on and report the numbers per preset.
- **Visual verification.** For every kit, landmark and location, take screenshots from saved camera bookmarks, put them next to the reference, open them yourself and tell me what you see, including what looks wrong. Never report a place as "recognisable": local reviewers decide that.
- **Existing work.** `Track_expo`, `Track_expo_v1` and all other venues, tests and records keep working unchanged.
- **Assets.** CC0 or our own generated assets only, logged in `Assets/_Project/Art/ASSET_LICENSES.md`.

## Milestones (details and "done when" in LOCATIONS_PLAN.md §14)
### L1: `grgeo` pipeline (plan §7)
- A pinned Python environment under `geo/` that installs with pip on Windows without a compiler. If a package has no Windows build, pick another and tell me.
- Schema 1 with a validator; the TestTown and DirtyTown fixtures; the shared projection fixture file.
- `fetch`, `build`, `report`, `check`, `credits`, `release`; the lock file; the cache layout. Read only the needed window from cloud-optimised raster files and cache the cut-outs; do not download whole continents.
- All nine build steps, with the plan's rules as values in a config file; overrides keyed by id and position.
- Done for the pilot city and two more; a byte-identical second run; QA report and preview map.

### L2: Unity generators (plan §8)
- `GateRush.Geo` (keep or adopt the TRACK_EXPO code) and `LocationBuilder` with one generator per layer; menu and command-line entry points.
- Terrain and ground, streets, buildings with the first kits (`panel5`, `panel9`, `private_house`, `public_soviet`), roofs, 4 tree species, the street kit, water, name plates, colliders, detail levels.
- TestTown and DirtyTown tests, including the review-focus tests for slopes, levels and names (plan §13).
- The pilot city's Core, Ring and Far zone; acceptance tests 2–7; the overlay picture; budgets on High and Low.

### L3: Landmark workflow and the pilot city (plan §9)
- The landmark folder format, a Blender helper library, the headless build, import, a prefab with detail levels and collider, `GeoAnchor`, the outline swap, the overlap and anchor tests.
- The pilot city's agreed landmarks; `LocationProfile` export; spawn points; benchmark path; location card and menu entry; free flight.
- A review build, the screenshots and the form of plan Appendix B for me to send to locals. Then the fixes.
- Report the **measured hours** per tier and per city, and a forecast for the other twelve locations.

### L4: Astana, Almaty, Shymkent
- Kits `modern_res` and `glass_office`; slopes on Almaty; the mountain Far zone; the cable car as an obstacle; islands (Kok-Tobe, Baidibek Bi); private-house areas with fences and gas pipes.
- Each city passes plan §13 and goes to local review.

### L5: Six more cities
- Kits `stalin`, `industrial`, `historic_south`, `religious_generic`; sea, shore and cliffs for Aktau; two rivers for Oskemen; tram lines.
- Each city passes plan §13 and goes to local review.

### L6: Natural locations (plan §10)
- The terrain detail pass with its tolerance test; rock kits by slope; vegetation rules with the canopy map; water; far mountains; signature formations by hand or from scans.
- Thin-air test: maximum thrust at Ile-Alatau divided by maximum thrust at sea level equals the air-density ratio within 2%.
- The three sites pass plan §13.

### L7: Integration and packaging (plan §11)
- The scenario matrix on every location (nightly) with adapted placement rules; mission maps; the MAVLink position test and the QGroundControl check on two cities with me; weather defaults.
- Content packs per location and the shared kit pack; installer components; iGPU numbers.
- Only the *Plus* items I approved (night, winter, traffic, airspace layer, sample courses).

### L8: Local review and hand-over
- Reviews of every city closed; credits screen; ODbL hand-over packages; rights register complete; the yearly update procedure; the acceptance report against plan §13.

## Stop and ask me
- At the end of L0: the list of 13, each Core outline, each landmark list with tiers and routes, and faithful or Inspired for each landmark.
- Before any data source, tool, account or purchase that is not in plan §5.1.
- Before any faithful landmark without an approved rights row, and before any state symbol or statue of a person.
- At the end of L3, with the pilot city ready for local review and the effort forecast.
- When each further location is ready for review.
- If a budget cannot be met without cutting a Core below 1 km² or dropping streets.
- If the open data for a chosen district are too thin to meet plan §13. Propose another district, or say what extra data would fix it.
- Before a rebuild or migration that could lose manual work.
- If this work would delay AI Bench or Education Suite milestones.

Otherwise decide, record the decision in `LOCATIONS_PLAN.md` under "Decisions", and keep going.
