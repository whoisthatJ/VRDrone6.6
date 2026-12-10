# kz_kyzylorda_centre: benchmark flight

Measured by `LocationBenchmark.Fly` (in `Assets/_Project/Editor/Geo/LocationScenes.cs`) on the scene that
`LocationScenes.Save` writes: the whole location (Core, Ring to 2.5 km, far view to 12 km), 16,310 buildings,
1,659 streets (with kerbs and centre-lines over the Core), 7,091 trees, 2,429 pieces of street furniture with their
capsule colliders, 586 name plates; 1.42 M triangles in 1,068 objects.

The flight is the one of LOCATIONS_PLAN.md §12, 90 seconds, by a scripted camera: street level through the Core at
100 km/h, a climb to 150 m, a full turn, a dive back. The first three seconds are not counted.

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High | 1920×1080 | 156 | 95 | 1.32 M (most 1.88 M) | 598 (most 851) | 498 MB | 1613 MB |
| Low | 1920×1080 | 177 | 119 | 1.00 M (most 1.53 M) | 398 (most 584) | 390 MB | 1613 MB |

Budgets of §12: High ≥ 144 and ≥ 90, ≤ 4 M triangles, ≤ 1,500 draw calls; Low ≥ 60 and ≥ 45, ≤ 2 M, ≤ 1,200. Both
presets are inside them.

**What this run is and is not.** In the Unity editor, in play mode, on this development PC (GeForce GTX 1650 Ti),
on 10 December 2026, geodatabase `5c31645b…`, with nothing else running. Not a player build; no drone, no interface, no
weather. No landmark models yet. The Intel-graphics preset was not measured: there is no such PC here (§16).

An earlier run the same night, before chunks outside the Core were doubled and the name plates were baked into
shared meshes, gave High 137 frames a second with up to 1,718 draw calls: over the draw-call budget.

## After the look pass (D-L49)

The same flight on the same scene, now with the city shader (surface detail, façade relief, glass), a real sky,
fog, the tone curve, shadows out to 375 m on High, rounded tree crowns and the two landmark masses: 1.47 M
triangles in 1,070 objects. Pictures: `look_street.jpg`, `look_blocks.jpg`.

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High | 1920×1080 | 154 | 107 | 1.53 M (most 2.21 M) | 682 (most 941) | 536 MB | 1886 MB |
| Low | 1920×1080 | 165 | 102 | 1.04 M (most 1.61 M) | 413 (most 592) | 426 MB | 1887 MB |

Both presets are inside the budgets of §12. Same conditions as above (editor play mode, GeForce GTX 1650 Ti,
10 December 2026, nothing else running), geodatabase `5c4983d6…`. Still not a player build, and still no drone
or interface in this scene; the Intel-graphics preset is still not measured.
