# L1: the `grgeo` data pipeline: implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** One command turns pinned open data into a small, deterministic geodatabase per location (schema 1), with a QA report, for TestTown, DirtyTown and the pilot city.

**Architecture:** A Python package `geo/grgeo` run only on the development PC. `fetch` fills a git-ignored cache and a lock file; `build` reads only the cache and writes `Assets/_Project/Data/Geo/<id>/` in local metres, in 200 m cells; `report`, `check`, `credits` and `release` read what `build` wrote. Each build step is one module with one function that takes and returns plain data, so each is tested alone on the hand-written TestTown map.

**Tech Stack:** Python 3.11 in `geo/.venv` (`geo/requirements.txt`: osmium 4.3, shapely 2.2, pyproj, rasterio, numpy, scipy, PyYAML, Pillow, overturemaps, pyarrow), pytest. Unity side: only the projection fixture test (EditMode, NUnit).

**Spec:** `LOCATIONS_PLAN.md` §7 (pipeline), §5 (sources), §13 tests 1 and 4; `Docs/reference/LOCATIONS_TZ_ru.md`; the L0 spike reports in `Docs/spikes/`.

## Global Constraints

- Sources: only those of `LOCATIONS_PLAN.md` §5.1. Bulk map data from the Geofabrik extract; Overpass only for small queries; no map-tile scraping; never Google, Yandex, 2GIS, Bing or Esri imagery or data.
- Every download is recorded in `geo/sources.lock.json`: URL, date, size, SHA-256, licence. `build` never touches the network.
- The geodatabase holds open data only. Overture features keep their `sources` dataset name; features from "Google Open Buildings" or "Esri Community Maps" are dropped unless the lock file lists their licence as accepted (D-L3 below).
- Deterministic: the same cache gives byte-identical output. No timestamps in outputs; random choices are seeded from feature ids; JSON is written with sorted keys and fixed number formatting (`round(v, 2)` for metres); gzip with `mtime=0`.
- Units and axes: metres; east = +X, north = +Z; origin = the location's reference point; Y = height above sea level minus the origin's height.
- Projection: `geo/grgeo/projection.py` and C# `Ushqyr.Track.Geo.GeoProjection` agree within 1 cm inside the Ring and 10 cm inside the Far radius, forward and back.
- A city Core is never smaller than 1.00 km²; `check` fails if it is.
- Ids keep their origin: `osm:w123`, `osm:r45`, `osm:n6`, `overture:<id>`, `derived:<hash>`.
- Names: `name:kk`, `name:ru`, `name:en`; fallback kk → ru → en → `name`; `old_name` kept.
- Generated content is regenerated, never edited by hand. Manual fixes live in `geo/overrides/<id>.yaml`, each with a reason and a source.
- Namespaces and names use `Ushqyr`, not `GateRush` (Decision D-L1).
- Console output is UTF-8: run with `PYTHONUTF8=1`. Paths are relative to the repository root.
- `Track_expo`, `Track_expo_v1`, every venue and all 539 existing tests stay unchanged and green.

## Review Focus

1. **A bridge over a street or a river** must stay a separate level: the L0 spike showed the plain union welds it to the road below. Test in Task 6.
2. **A building with no height and no floors** (96% of Kyzylorda's): the height chain must end in a stored `height_source`, never in zero or a crash. Test in Task 5.
3. **Names only in Kazakh, only in Russian, or with no name at all**: every label has all three keys, filled by the fallback rule, and an unnamed street has no label instead of an empty one. Test in Task 9.
4. **An elevation window that crosses two tiles** must have no seam of zero heights (found in L0). Test in Task 3.
5. **A broken map** (a self-crossing outline, a street of one point, a building of two points, a hole outside its outline, a duplicate id): `build` finishes, skips the feature, and lists it in the report. DirtyTown, Task 10.

## File Structure

```
geo/grgeo/__main__.py      command line: fetch | build | report | check | credits | release
geo/grgeo/config.py        loads locations.yaml and defaults; Location dataclass; zone outlines in local metres
geo/grgeo/projection.py    (exists) Projection(origin_lat, origin_lon): to_local, to_latlon
geo/grgeo/lock.py          sources.lock.json: record(), verify()
geo/grgeo/fetch.py         downloads per source into geo/cache
geo/grgeo/rasters.py       (exists) elevation, land cover and canopy windows; seam fix
geo/grgeo/osmread.py       extract or .osm file -> RawMap (buildings, roads, trees, water, lines, points, named)
geo/grgeo/buildings.py     outlines, holes, parts, Overture conflation, height chain, kit choice
geo/grgeo/streets.py       widths, graph, per-level surfaces (carriageway, sidewalk, median)
geo/grgeo/terrain.py       ground estimate, water levels, road profiles
geo/grgeo/trees.py         mapped trees and rows; canopy peaks
geo/grgeo/names.py         three-language labels
geo/grgeo/overrides.py     apply and report overrides
geo/grgeo/export.py        cells, rasters, graph, labels, manifest, content hash
geo/grgeo/report.py        report.md and preview.png
geo/grgeo/defaults.yaml    floor heights, lane widths, class widths, kit rules
geo/tests/                 pytest; fixtures/testtown.osm, dirtytown.osm, projection_fixtures.json, testtown_dem.npy
Assets/_Project/Tests/EditMode/Geo/GeoProjectionFixtureTests.cs
```

---

### Task 1: Configuration and the command line

**Files:** Create `geo/grgeo/config.py`, `geo/grgeo/__main__.py`, `geo/grgeo/defaults.yaml`, `geo/tests/test_config.py`, `geo/tests/conftest.py`, `geo/pytest.ini`. Modify `geo/requirements.txt` (add `pytest`).

**Interfaces — produces:**
- `config.load(path='geo/locations.yaml') -> dict[str, Location]`
- `Location`: `id: str`, `kind: 'city'|'nature'|'test'`, `origin: tuple[float, float]` (lat, lon), `core: shapely Polygon` (local metres), `ring_radius: float`, `far_radius: float`, `source: str` (path of a `.osm` file for test towns, else `''`), `names: dict`.
- `config.defaults() -> dict` (from `defaults.yaml`).
- `python -m grgeo <command> <id|all>` returns exit code 0 on success, 2 on a usage error, 1 on a failed check.

- [ ] Test `test_core_is_at_least_one_square_km`: loading a location whose `core.area_km2` is 0.99 raises `ConfigError` with the id in the message; 1.00 loads.
- [ ] Test `test_all_thirteen_load`: `config.load()` returns 13 ids and every city has `core.area >= 1_000_000`.
- [ ] Test `test_unknown_command_exits_2` (subprocess).
- [ ] Implement; run `geo/.venv/Scripts/python -m pytest geo/tests -q`; commit `L1: grgeo configuration and command line`.

### Task 2: Projection fixtures shared with Unity

**Files:** Create `geo/tests/fixtures/projection_fixtures.json`, `geo/tests/test_projection.py`, `geo/tests/make_projection_fixtures.py`, `Assets/_Project/Tests/EditMode/Geo/GeoProjectionFixtureTests.cs`.

**Interfaces — consumes:** `Projection.to_local(lat, lon) -> (east, north)`, `Projection.to_latlon(east, north) -> (lat, lon)`; C# `GeoProjection` (read its public methods before writing the test).

- [ ] Fixture file: for the origins of Kyzylorda, Almaty and Burabay (from `geo/locations.yaml`), 40 points each at 0, 500, 2,500, 12,000 and 50,000 m in eight directions, as `{origin, lat, lon, east, north}`, computed with `pyproj` (ECEF → ENU), not with our own class.
- [ ] Test `test_matches_fixtures`: error < 0.01 m where the distance ≤ 2,500 m, < 0.10 m where ≤ 12,000 m; `test_round_trip`: back to lat/lon within 1e-7°.
- [ ] The same two assertions in NUnit against the same file (path from the project root).
- [ ] Run both; commit `L1: projection fixtures agree in Python and Unity`.

### Task 3: Lock file, fetch and the raster seam

**Files:** Create `geo/grgeo/lock.py`, `geo/grgeo/fetch.py`, `geo/tests/test_lock.py`, `geo/tests/test_rasters.py`. Modify `geo/grgeo/rasters.py`. Replace `geo/l0/lock.py`'s output.

**Interfaces — produces:**
- `lock.record(source: str, url: str, path: str, licence: str, credit: str, date: str) -> None` (computes size and SHA-256; entries sorted by `path`).
- `lock.verify() -> list[str]` (problems: missing file, changed hash).
- `fetch.fetch(location: Location) -> None`: the Geofabrik extract (once), elevation, land cover and canopy windows for the Far radius, the Overture buildings for the Ring box (with `--connect_timeout 60 --request_timeout 300`: the default times out here), each recorded.
- `rasters.dem(key, bounds)`, `worldcover`, `canopy`: unchanged signatures.

- [ ] Test `test_window_across_two_tiles_has_no_zero_seam`: build two 10 × 10 synthetic GeoTIFF tiles that share an edge, read a window across it through `cutout`, assert no value is 0 and the seam column equals the mean of its neighbours within 0.5 m.
- [ ] Test `test_record_is_sorted_and_stable`: two `record` calls in either order give the same file bytes.
- [ ] Test `test_verify_reports_changed_file`.
- [ ] Fix the seam (merge with `rasterio.merge.merge(..., nodata=None, method='first')` after reading each tile with its own nodata masked; then fill masked cells from neighbours); implement; commit `L1: fetch with a lock file; elevation windows without seams`.

### Task 4: TestTown and reading the map

**Files:** Create `geo/tests/fixtures/testtown.osm`, `geo/tests/fixtures/testtown.md` (a drawing of what is where), `geo/grgeo/osmread.py`, `geo/tests/test_osmread.py`.

TestTown, 400 × 400 m around origin 45.0000 N, 65.0000 E, hand-written OSM XML with: a crossroads; a T-junction; a roundabout; a dual carriageway of two one-way roads 8 m apart; a bridge (`bridge=yes`, `layer=1`) over a river; a street rising 6% (from the elevation fixture); a building with a courtyard (a multipolygon with one hole); a building with `building:levels=5`; one with `height=12`; one with neither; a `building:part`; a tree row and three single trees; a tram line; a power line; streets named only in Kazakh, only in Russian, in all three languages, and unnamed; one street with `old_name`.

**Interfaces — produces:** `osmread.read(path, proj: Projection, radius: float) -> RawMap` with lists `buildings`, `roads`, `trees`, `tree_rows`, `water`, `lines`, `points`, `named`; each item a dict with `id`, `tags`, and `outer`/`holes` or `path` in local metres. Reads `.osm` and `.osm.pbf`.

- [ ] Tests: counts of each list for TestTown; the courtyard building has exactly one hole; the bridge road has `tags['layer'] == '1'`; ids are prefixed `osm:w`, `osm:r`, `osm:n`.
- [ ] Implement with `osmium` (areas through its area handler, so multipolygons come out assembled); commit `L1: TestTown and the map reader`.

### Task 5: Buildings

**Files:** Create `geo/grgeo/buildings.py`, `geo/tests/test_buildings.py`.

**Interfaces — produces:** `buildings.build(raw: RawMap, overture: list[dict], cfg: dict, overrides: Overrides) -> list[dict]` with the schema-1 fields `id, outer, holes, height, min_height, levels, height_source, roof, kit, colour, housenumber, name, landmark, layer`.

- [ ] Test the height chain, one test per rung, in order: override → `height` → `levels` × floor height + 0.6 plinth + 0.6 parapet → Overture `height` → Overture `num_floors` → median of same-type neighbours within 150 m → type default; `height_source` is one of `override, osm_height, osm_levels, overture_height, overture_floors, neighbours, default`.
- [ ] Test `test_no_height_never_zero`: every TestTown building has `height >= 3.0`.
- [ ] Test conflation: an Overture outline overlapping an OSM building by more than 30% of the smaller area is dropped; a non-overlapping one is added with an `overture:` id and `source_dataset`; one whose dataset is not in the accepted list is dropped and counted.
- [ ] Test kit choice on five cases: 5 floors + `apartments` → `panel5`; 9 → `panel9`; `detached`/`house`/area < 200 m² and ≤ 2 floors → `private_house`; `school`/`public`/`civic` → `public_soviet`; else `generic`.
- [ ] Implement; commit `L1: buildings with a height source and a kit`.

### Task 6: Streets

**Files:** Create `geo/grgeo/streets.py`, `geo/tests/test_streets.py`.

**Interfaces — produces:** `streets.build(raw: RawMap, cfg: dict) -> Streets` with `roads: list[dict]` (schema-1 fields; `width_source` one of `width, lanes, class`), `graph: dict` (nodes, edges), `surfaces: dict[int, dict[str, MultiPolygon]]` keyed by level (0 = ground) with `carriageway`, `sidewalk`, `median`.

Rules fixed by the L0 spike (`Docs/spikes/streets.md`): union **per level**; a closed gap is a median only between two one-way roads of the same name or class, otherwise it joins the carriageway; flat caps at free ends, round joins elsewhere; sidewalks 2.5 m, tagged `look` unless the map has `sidewalk=*`.

- [ ] Tests on TestTown: width by each of the three rules with the plan's numbers (3.5 / 3.25 / 3.0 m lanes; class defaults 15, 14, 10.5, 7, 6, 5.5, 4, 6, 2, 1.2); the crossroads is one polygon; the roundabout carriageway has exactly one hole; the dual carriageway yields a median 8 m minus the two half-widths wide; **the bridge is on level 1 and the ground-level carriageway under it has no junction with it** (their intersection area equals the plain crossing, and the graph has no shared node); the T-junction corner is carriageway, not median.
- [ ] Test acceptance 4 in small: every map centre-line lies inside its own level's carriageway.
- [ ] Implement; commit `L1: street surfaces per level`.

### Task 7: Terrain

**Files:** Create `geo/grgeo/terrain.py`, `geo/tests/test_terrain.py`, `geo/tests/fixtures/testtown_dem.npy`.

**Interfaces — produces:** `terrain.ground(dem: ndarray, transform, buildings: list[dict], canopy: ndarray|None, loc: Location) -> Heights` with `core` (1 m), `ring` (4 m), `far` (30 m) arrays and `sample(x, z) -> float`; `terrain.fit_roads(heights, streets) -> None` sets `centre[i][2]` and flattens the ground under each carriageway.

- [ ] Test on a synthetic plane tilted 6% with 15 m "roofs" added over the buildings: the estimate is within 0.5 m of the plane everywhere, including under buildings.
- [ ] Test the fallback: where no sample is 25 m from a building, the 10th percentile in a 150 m window is used and the result is within 1.5 m.
- [ ] Test water is flat and a river's level never rises downstream.
- [ ] Test a road's profile: no step greater than 0.15 m between samples 1 m apart.
- [ ] Implement (the L0 spike's method, `Docs/spikes/terrain.md`); commit `L1: ground estimate and road profiles`.

### Task 8: Trees, water, lines, points

**Files:** Create `geo/grgeo/trees.py`, `geo/grgeo/features.py`, tests beside them.

**Interfaces — produces:** `trees.build(raw, canopy, transform, buildings, streets, cfg) -> list[dict]` (`x, z, height, crown, species, source` with source `map`, `map_row`, `canopy` or `look`); `features.build(raw, streets, cfg) -> dict` with `water`, `lines`, `points`.

- [ ] Tests: the three mapped trees and the row (one tree every 8 m along it) come out with `source` set; canopy peaks inside a building outline or a carriageway are rejected; the same input gives the same trees (species chosen by a hash of the position, not by `random`); with **no canopy data** the function still returns the mapped trees (Burabay finding).
- [ ] Tests: a lamp every 30 m on roads with `lit=yes`, tagged `look`; the power line and tram line arrive as `lines`.
- [ ] Implement; commit `L1: trees, water, lines and points`.

### Task 9: Names and overrides

**Files:** Create `geo/grgeo/names.py`, `geo/grgeo/overrides.py`, tests, `geo/overrides/testtown.yaml`.

**Interfaces — produces:** `names.label(tags: dict) -> dict|None` (`{kk, ru, en, old_name?}`; `None` when there is no name at all); `overrides.load(id) -> Overrides`; `Overrides.apply(kind: str, items: list[dict]) -> list[dict]`; `Overrides.orphans() -> list[dict]`.

- [ ] Tests for the four naming cases of TestTown and `old_name`.
- [ ] Tests: set a height; delete a feature; add one; an entry whose id is gone but whose position is within 5 m of a feature of the same kind is re-matched; an entry that matches nothing appears in `orphans()` and nothing is dropped silently; an entry with no `reason` fails to load.
- [ ] Implement; commit `L1: three-language names and overrides`.

### Task 10: Export, determinism, DirtyTown

**Files:** Create `geo/grgeo/export.py`, `geo/tests/test_export.py`, `geo/tests/fixtures/dirtytown.osm`, `geo/tests/test_dirtytown.py`. Wire `build` in `__main__.py`.

**Interfaces — produces:** `export.write(loc, layers, out_dir) -> str` (the content hash); the layout of plan §7 "Geodatabase, schema 1"; a feature belongs to the cell that holds its first point; rasters as little-endian uint16 decimetres above `min_height` written in the manifest.

- [ ] Test `test_build_twice_is_byte_identical`: build TestTown into two folders, compare every file's SHA-256.
- [ ] Test `test_manifest`: schema 1, origin, zone outlines, source dates, content hash equal to the hash of all other files in sorted order.
- [ ] Test `test_no_timestamps`: no file contains today's date and gzip headers have mtime 0.
- [ ] DirtyTown = TestTown plus: a self-crossing outline, a street of one point, a building of two points, a hole outside its outline, a duplicate id, a height of `"tall"`, lanes of `-1`, a name of 300 characters. Test: `build` exits 0; each of the eight appears in `skipped` with its id and reason; everything else equals TestTown's output.
- [ ] Implement; commit `L1: schema-1 export, byte-identical`.

### Task 11: Report, check, credits, release

**Files:** Create `geo/grgeo/report.py`, `geo/grgeo/check.py`, `geo/grgeo/credits.py`, `geo/grgeo/release.py`, tests.

- [ ] `report`: `Docs/locations/<id>/report.md` with the items of plan §7 step 9 and `preview.png` coloured by `height_source` and `width_source`. Test: the TestTown report's counts equal the fixture's known counts.
- [ ] `check`: schema, Core ≥ 1.00 km², lock file verified, override orphans, output hash equals the manifest's. Test each failure exits 1 and names the cause.
- [ ] `credits`: `Assets/_Project/Resources/Geo/credits.txt` from the lock file, with the exact credit lines of `Docs/DATA_LICENSES.md` (OpenStreetMap with the ODbL and `https://www.openstreetmap.org/copyright`; Copernicus DEM; ESA WorldCover; Meta + WRI canopy with the Maxar line; Overture and its upstream datasets). Test: one line per source in the lock file, none missing.
- [ ] `release`: a zip of the geodatabase, the lock file, the licence texts and a note on how it was made (ODbL 4.6). Test: the zip holds no file outside those, and no cache path.
- [ ] Commit `L1: report, check, credits and release`.

### Task 12: The pilot city and two more

- [ ] `python -m grgeo fetch kz_kyzylorda_centre`, `build`, `report`, `check`. Read the report; fix what it shows in code or in `geo/overrides/kz_kyzylorda_centre.yaml`.
- [ ] The same for `kz_almaty_centre` (slope) and `kz_nature_burabay` (no canopy data).
- [ ] Build each twice; hashes equal. Commit the three geodatabases (`Assets/_Project/Data/Geo/<id>/`), the reports and the lock file.
- [ ] Run the Unity test suite (539 + the projection test green). Commit `L1: grgeo pipeline; pilot city and two more build byte-identically`.

## Self-review notes

- Spec coverage: §7 steps 1–9 → Tasks 2, 4–10; commands → Tasks 1, 3, 10, 11; test fixtures → Tasks 4, 10; L1 "done when" → Task 12. Ground surfaces (§7 step 4) are written by Task 6 (`surfaces`) and rasterised in Task 10; land cover fills the rest there.
- Left for L2 on purpose: everything in Unity except the projection test.
