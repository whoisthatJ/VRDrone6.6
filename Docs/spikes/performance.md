# Spike: performance of a big city (L0)

**Question.** Can this engine draw a 20 km² city at the plan's densities at the plan's frame rates, and do the GPU
Resident Drawer and cell streaming help?

**What was done.** `Assets/_Project/Editor/Geo/Spikes/CityPerfSpike.cs` builds a synthetic city in an unsaved scene:
19.4 km² in 484 cells of 200 m, 12,976 buildings, 38,720 trees (two crossed cards and a trunk each), 15,488 lamp
posts. Each cell is three merged meshes (buildings, trees, lamps), so 1,452 meshes and three materials in all. A
camera flies a fixed 60-second path (street level through the centre at 100 km/h, a climb to 150 m, a full turn, a
dive) and every frame time after the first 3 seconds is kept.

Measured **in the editor's play mode**, Game view 1920 × 1080, on this PC: i5-10300H, GeForce GTX 1650 Ti 4 GB,
16 GB. Unity 6000.6.0f1, URP Forward+, no vertical sync.

| City | Preset | Resident Drawer | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|---|
| Plain blocks (0.98 M triangles in all) | High | off | 164 | 121 | 811 k | 1,209 | 358 MB | 812 MB |
| Plain blocks | Low | off | 169 | 114 | 783 k | 1,162 | 250 MB | 814 MB |
| Plain blocks | School PC | off | 175 | 104 | 786 k | 1,162 | 233 MB | 813 MB |
| Plain blocks | High | **on** | 148 | 114 | 817 k | 1,218 | 360 MB | 841 MB |
| Plain blocks | Low | **on** | 160 | 76 | 777 k | 1,153 | 252 MB | 844 MB |
| Window geometry on every block within 600 m, no detail levels (2.32 M triangles in all) | High | off | 159 | 106 | 2,552 k | 1,214 | 433 MB | 930 MB |
| The same | Low | off | 168 | 118 | 1,983 k | 1,161 | 326 MB | 930 MB |

**What the numbers say.**
- **The limit is the processor, not the graphics card.** High and Low give nearly the same frame rate, and tripling
  the triangles costs 3%. What costs time is the number of things drawn: about 1,200 a frame here.
- **The GPU Resident Drawer made it slower** (164 → 148 on High; the slowest 1% on Low fell from 114 to 76). Every
  cell mesh is different, so it has nothing to draw as instances. It also needs a project setting changed (shader
  variants for it kept in builds, which makes builds bigger). **Recommendation: leave it off**, and merge by cell.
  It could be tried again only for repeated props kept as separate objects, which the plan does not need.
- **Cell streaming is not needed for memory:** the whole city is under 1 GB of process memory and under 0.5 GB of
  graphics memory as plain geometry. Textures will add to that (façade arrays, ground), and they are the thing to
  budget. Loading by distance is still wanted for the near detail level, to keep the count of drawn things down.
- **The Ring can be drawn in full** on every preset: culling by the camera's view already keeps a 19 km² city to
  about 1,200 draws.

**What this did not measure.**
- **A built program.** The editor adds its own cost; a build is usually faster. The budgets below are therefore
  floors, to be measured again on the pilot city's build in L2.
- **Built-in graphics.** The School PC row ran on the GTX card at 1080p, not on Intel graphics at 720p. This PC's
  Intel graphics can only be used through a Windows setting that is the owner's to change.
- **The "recommended PC" of the plan.** This PC is nearer the minimum. 144 frames a second on High was met here.
- GPU occlusion culling (it rides on the Resident Drawer, which lost), shadows from thousands of trees with real
  crowns, transparent glass, post-processing, and the flight model running: all come with the real city.

**Budgets for plan §12, from these measurements** (replacing the proposed values where they differ):
| | High | Low | School PC |
|---|---|---|---|
| Things drawn a frame (draw calls) | ≤ 1,500 | ≤ 1,200 | ≤ 800 |
| Triangles in view | ≤ 4 M (2.5 M measured at 159 fps) | ≤ 2 M | ≤ 0.8 M |
| Graphics memory, geometry only | ≤ 0.6 GB | ≤ 0.4 GB | ≤ 0.3 GB |
| Cell size | 200 m, three to five merged meshes a cell | the same | the same |
