# Spike: one landmark end to end (L0)

**Question.** How long does one landmark take from reference to a placed object, and what stops it?

**Object:** the Kyzylorda railway station (seed list: tier A, "1905, old"). The Aitbay mosque could not be tried: it
is not on the map at all (`Docs/locations/COVERAGE.md`).

**What was done, and the time each step took.**

| Step | Result | Time |
|---|---|---|
| Find it on the map | `osm:w452054205`, tagged `train_station`; Wikidata Q99564744 | seconds |
| Rights | The register says the 1905 date is true only of the first building; a second, three-storey building dates from 1969 (`Docs/locations/RIGHTS_REGISTER.md`). So "old, free" is **not settled** | from the register |
| Reference from allowed sources | Wikimedia Commons, category "Kyzylorda train station": **two photos** (both CC BY-SA 4.0, N. Bulykin, 2022). One shows the platform side at a sharp angle from 150 m; the other is the wooden water tower, a different object. No front view, no plan, no measurements | 10 min |
| Outline from the map | **A plain rectangle, 66 × 13 m, four corners, no floors tagged.** The photo shows a long building with projecting bays, turrets and a second building beside it. The map outline is not a basis for a model | seconds |
| Model | `Tools/Blender/landmarks/mass_spike.py`: a stand-in mass from the outline (plinth, walls, parapet, roof block), three detail levels and a collider mesh, exported as FBX. **Not a model of the building** | 2 s to run; 20 min to write |
| Into Unity | Imported; Unity made the LOD group from the `_LOD0/1/2` names by itself; placed from latitude and longitude with the existing `GeoProjection` at 313.8 m east, 1,451.4 m north of the proposed Core centre, the same as the Python projection gives | 0.3 s; 15 min to write |
| Picture | `landmark/station_mass_in_unity.png` | |

**What this measured, and what it did not.**
- The mechanical half of the workflow (outline → Blender → FBX with detail levels and collider → Unity → placed by
  coordinates) works and takes seconds per object once scripted. About an hour of my time went into writing it.
- **The modelling half was not measured, because it could not start.** A faithful model of this building needs
  what the open sources do not have: photos of all four sides, a few measured widths, and the rights question
  answered. My time is also not the unit the plan needs: hours of a person modelling in Blender are measured in L3
  on the first real landmark, as the plan already says.

**Findings for the plan.**
1. **Reference is the bottleneck, not modelling.** For the pilot city's two hero objects the allowed sources give two
   photos of one and nothing of the other. The photo guide in plan Appendix A has to go to the customer **before**
   L3, not during it. Without customer photos the pilot's heroes can only be "Inspired" stand-ins.
2. **Map outlines of landmarks are coarse.** The landmark's own model must bring its outline; the map outline is
   only the anchor and the thing to hide. The plan's "outline swap" step is needed for every landmark.
3. The station is 1.45 km north of the proposed Core: an island, as the seed list expected.
4. The stand-in script is the "plain mass" of decision D7 and can serve every landmark until its model exists.
