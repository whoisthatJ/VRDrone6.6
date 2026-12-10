# L3: landmarks, free flight and the pilot's review: task plan

**Goal:** the pilot city (`kz_kyzylorda_centre`) can be chosen in the menu and flown freely, with its agreed landmarks standing where the map has them, and is ready to show to locals.

**Spec:** `LOCATIONS_PLAN.md` §9 (landmarks), §11 (integration), §14 (L3), §13; decisions D-L38…D-L43.

## Constraints

- No faithful landmark without an approved row in `Docs/locations/RIGHTS_REGISTER.md` (all rows are "to decide"): stand-ins and masses only.
- Reference images only from allowed sources, each with its licence in `refs.md`. No brands, state symbols or statues of people without asking.
- Generated meshes and scenes are not committed; landmark models are. Everything deterministic.
- `Track_expo`, `Track_expo_v1`, every venue and every existing test stay unchanged and green.
- Nothing is sent to anyone and no versioned build is made without the user.

## Tasks

1. **Landmark pipeline.** `geo/grgeo/landmarks.py` (read, check, rights rule, `landmarks.json`, `make` with Blender), `Tools/Blender/landmarks/build_landmark.py` (kit of helpers; plain mass), `GeoAnchor`, `LandmarkLayer`, the outline swap, overlap ≥ 0.8 and anchor within 1 m. Tests: `geo/tests/test_landmarks.py`, `LandmarkTests.cs`. Fixture: TestTown's school (model committed), DirtyTown's (no model).
2. **Free flight.** A flyable scene for a location (pilot rig, `TrackSceneController`, colliders on the `TrackGeometry` layer), a free-flight track with at least six spawn points taken from the geodatabase (open square or park, rooftop, landmark view, street canyon), a boundary and a ceiling per location. Catalogue entry only when the generated scene exists.
3. **Location card.** Names in three languages, height above sea level, usual wind, Core area, landmark list, data date, size on disk.
4. **`LocationProfile`** exported from the geodatabase (not scanned), with the fields of §11.
5. **The pilot's landmarks** as stand-ins: station and theatre (masses or Inspired), museum, monument, park where the map places them. Mosque, Central Square and embankment need a position and photos from the user.
6. **Look pass** (D-L43): façade textures with depth, ground and roof materials, modelled trees, light and post-processing; budgets of §12 measured again.
7. **Review.** A review build and the Appendix B form: prepared here, sent by the user. Fixes applied. Hours per tier and per city measured and a forecast for the other twelve.

## Review focus

- A landmark listed with a map id that is not a building, or far from its anchor: named in `check`, never silently dropped.
- A model missing on a clean clone: the generic building stays, with a note.
- A spawn point inside a building or under a wire: each spawn is tested against the generated colliders.
- A location scene that does not exist (clean clone): the menu does not list it and no test fails.
- The Ring's and Far zone's edge in free flight: the boundary warns before the world ends.
