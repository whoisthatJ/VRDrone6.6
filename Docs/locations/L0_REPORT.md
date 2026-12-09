# Locations, milestone L0: report and what waits for the owner

10 December 2026. Nothing here is production content: L0 is orientation, measurements and proposals.

## Where everything is

| Thing | File |
|---|---|
| Exact coordinates, map ids, proposed Core outlines | `geo/locations.yaml` (written by `geo/l0/coverage.py`) |
| Coverage table for the 13 and the 11 alternate cities; what was not found | `Docs/locations/COVERAGE.md` |
| One proposal map per location | `Docs/locations/<id>/proposal.png` |
| Rights register, 79 rows, with corrections to the starter list | `Docs/locations/RIGHTS_REGISTER.md` |
| Every licence, read | `Docs/DATA_LICENSES.md` |
| Every download, with hash | `geo/sources.lock.json` |
| Spikes | `Docs/spikes/data.md`, `streets.md`, `terrain.md`, `performance.md`, `facade.md`, `landmark.md`, `nature.md` |
| Decisions and measured budgets | `LOCATIONS_PLAN.md` §2 (D-L1 to D-L10) and §12 |
| Task plan for L1 | `Docs/locations/L1_PLAN.md` |

## The short version

1. **The open map is good enough for streets and outlines in all ten cities, and says almost nothing about
   heights.** Buildings with floors or a height: Pavlodar 72%, Aktau 64%, Astana 43%, Almaty 37%, Aktobe 27%;
   Kyzylorda 4%, Turkistan 1%. Heights will come from rules, so the customer's local knowledge of each quarter
   matters more than expected.
2. **Of the 70 named landmarks: 49 are on the map under a name that matches, 13 are probable and need a local to
   confirm, 8 are not on the map at all.** Worst is Oskemen (1 of 6 certain). In the pilot city the main hero, the
   Aitbay mosque, is not on the map, and no central square or embankment is mapped.
3. **Reference material from allowed sources is thin.** For the Kyzylorda station there are two free photos, one of
   them of a different object. The photo guide (plan Appendix A) has to reach the customer before L3.
4. **Performance is not the risk.** A synthetic 19 km² city ran at 164 frames a second in the editor on a
   GTX 1650 Ti. The limit is the count of drawn things; merge by 200 m cell; leave the GPU Resident Drawer off.
5. **Nature is a sculpting job.** 30 m elevation shows Charyn as a smooth valley and none of Burabay's rocks; the
   canopy map is nearly empty at Burabay.
6. **Rights:** 10 objects free by age, 8 natural, 27 modern and protected, 17 Soviet-era (protected until checked),
   17 unknown. Several "old" objects were rebuilt in the 20th century (Turkistan; the Kyzylorda station's second
   building is from 1969).

## Recommendations from the spikes

| Spike | Recommendation |
|---|---|
| Data | Fetch by window; use Microsoft's machine-detected outlines in private-house areas (they double the count); expect rule-based heights |
| Streets | Keep the simple buffer-union, done per level, with a stricter median rule. `osm2streets` not compared: it needs a tool chain outside the plan |
| Terrain | The 25 m rule removes the roof bias; smoothing width must follow the relief (80 m flat, 30 m on slopes); fill by interpolation |
| Performance | Merge per cell, Resident Drawer off, budgets in plan §12. Built-program and Intel-graphics numbers still to measure in L2 |
| Façade | Generate the near level per building in Unity from a baked atlas of bay × floor modules |
| Landmark | The mechanical pipeline takes seconds; reference and rights are the bottleneck. Hours per landmark can only be measured in L3 |
| Nature | Start L6 with Ile-Alatau; ask early for photos of Charyn and Burabay |

## Waiting for the owner (nothing below was decided for you)

1. **Confirm the list of 13**, or swap from the alternates (their coverage is in `COVERAGE.md`).
2. **Confirm or redraw each Core** on its proposal map. They were placed by a rule (the 1.05 km square holding the
   most named landmarks; Astana is a strip from Khan Shatyr to Ak Orda), not by someone who knows the city.
3. **Confirm the landmark lists, tiers and which are faithful or "Inspired"**, using the register. Nothing may be
   modelled faithfully before its row has a decision.
4. **Kyzylorda as the pilot:** its main hero is not on the map and has no free reference. Either the customer sends
   photos and the position of the Aitbay mosque, or another pilot is chosen (Pavlodar and Aktobe have the best data
   and their heroes are on the map, but those are modern and protected).
5. **Licence differences from the plan's table** (D-L2 to D-L5): accept Overture's other upstream datasets or not;
   longer credit lines; no EOX imagery.
6. **NASA Earthdata login** (yours): needed for the 8 m mountain model at Big Almaty Lake and for NASADEM. Also ask
   NSIDC for the 8 m model's licence.
7. **`osm2streets`:** may a Rust or Node.js tool chain be added to compare it? My advice: no need.
8. **Disk:** 16 GB free on this PC; the plan assumed about 40 GB for all locations.
9. **Send the customer** plan §16 (questions) and Appendix A (photo guide), plus the "to confirm" and "not on the
   map" list at the end of `COVERAGE.md`.
10. A PC whose Intel graphics can be selected, for the School PC numbers.

## What I may do without waiting (per the prompt)

L1 (`Docs/locations/L1_PLAN.md`) and L2 on TestTown and on Kyzylorda's map layer.
