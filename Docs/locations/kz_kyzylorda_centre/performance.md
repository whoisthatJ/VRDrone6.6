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

## With detail by distance (D-L52)

The same flight after the generators learnt what Almaty's slopes asked of them: ground and trees drawn simpler
from afar, street runs without the points that say nothing, no shadow from what lies on the ground. The pilot is
flat and was inside the budgets already; it simply got lighter. 1.25 M triangles in 1,145 objects (stand-ins
included), now with the two Inspired landmark models.

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High | 1920×1080 | 161 | 111 | 0.89 M (most 1.36 M) | 576 (most 846) | 515 MB | 1447 MB |
| Low | 1920×1080 | 178 | 112 | 0.71 M (most 1.11 M) | 391 (most 566) | 406 MB | 1446 MB |

Same conditions (editor play mode, GeForce GTX 1650 Ti, 10 December 2026), geodatabase `836b9f32…`. Not a player
build; the Intel-graphics preset is still not measured.

**How the slowest 1% is measured now.** Until this run the script that waited for a flight asked the editor every
ten seconds whether it had ended, and each question cost the editor a few frames: three flights of this very scene
gave 82, 93 and 86. The flight's result is now read from the file it writes (`Temp/location_benchmark_<id>.txt`)
and nothing touches the editor meanwhile; the same scene then gave 115 and 108. The "slowest 1%" figures in the
tables above were taken the old way and are low by about that much. A flight that follows another preset's in one
play session can still show a low figure (Almaty's Low gave 66 and 75 after High, 116 and 115 alone).

## With the world kept outside the scenes (D-L53)

Same flight, editor play mode, same PC. Columns: preset, screen, frames a second, slowest 1%, triangles, draw calls, graphics memory, all memory. The pilot's first High flight after opening the scene gave 147 / 42; the two after it 169 / 112 and 166 / 112.

| High (shared world) | 1920×1080 | 169 | 112 | 0.89 M (most 1.36 M) | 573 (most 872) | 469 MB | 1644 MB |
| Low (shared world) | 1920×1080 | 181 | 119 | 0.71 M (most 1.11 M) | 389 (most 559) | 352 MB | 1625 MB |

These rows were flown while the ground had no material (D-L53, fixed since); the pilot was not flown again after the fix. Almaty was: see its file.

## Lit in play mode again (D-L55)

Every row since D-L53 above was flown with the city drawn unlit: Unity's static batching dropped the packed directions of the meshes in play mode. The generated objects are now left out of static batching; these rows are the same flight with the city lit.

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (no static batching, lit) | 1920×1080 | 165 | 104 | 0.89 M (most 1.36 M) | 612 (most 953) | 427 MB | 913 MB |
| Low (no static batching, lit) | 1920×1080 | 179 | 117 | 0.71 M (most 1.11 M) | 452 (most 716) | 318 MB | 914 MB |

## With the L5 kits (D-L58, 15 Dec 2026)

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (L5 kits) | 1920×1080 | 148 | 58 | 0.90 M (most 1.36 M) | 621 (most 957) | 468 MB | 1181 MB |
| Low (L5 kits) | 1920×1080 | 158 | 76 | 0.71 M (most 1.11 M) | 450 (most 720) | 359 MB | 1181 MB |
| High (L5, after a warm-up flight) | 1920×1080 | 133 | 67 | 0.90 M (most 1.36 M) | 617 (most 957) | 429 MB | 1236 MB |
| High (L5, after a warm-up flight) | 1920×1080 | 142 | 68 | 0.90 M (most 1.36 M) | 619 (most 957) | 429 MB | 1235 MB |
| High (L5, quiet PC) | 1920×1080 | 116 | 36 | 0.89 M (most 1.36 M) | 607 (most 957) | 428 MB | 1342 MB |
| High (L5, quiet PC) | 1920×1080 | 132 | 79 | 0.90 M (most 1.36 M) | 618 (most 957) | 428 MB | 1342 MB |
| Low (L5, quiet PC) | 1920×1080 | 137 | 51 | 0.72 M (most 1.11 M) | 454 (most 720) | 319 MB | 1342 MB |

In the order flown. "L5 kits" rows are first flights after opening the scene. "Quiet PC" rows were flown 11:06 to 12:01 in an editor open for many hours; the graphics card was about 40% busy, so the processor side was the limit. Scenes did not change between rows, yet the rates fell during the day: these numbers are not accepted as final, and a run in a freshly started editor is still to be done.

### After restarting the editor (same day, afternoon)

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (L5, split) | 1920×1080 | 159 | 96 | 0.90 M (most 1.36 M) | 618 (most 957) | 428 MB | 1080 MB |
| High (L5, split) | 1920×1080 | 165 | 109 | 0.89 M (most 1.36 M) | 611 (most 957) | 428 MB | 1080 MB |

Where the last flight's time went (`PlayerLoop` is the game's main-thread work; the rest of the frame is outside it, mostly the editor):

```
High (L5, split): 14351 frames; median 5.98 ms, 99th 8.26 ms, longest 15 15 15 15 14 14 14 14
  all frames, ms: PlayerLoop 3.54, GC.Collect 0.00
  slowest 1%, ms: frame 9.18, PlayerLoop 5.65, GC.Collect 0.40
```

### After the work on the visuals (16 December 2026)

Faithful landmarks, façades after photographs, the mixed ground and the new sky. One flight in the editor's play mode, in an editor that had been open for many hours (the process held 2 GB), so compare with the rows above with care.

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (visuals) | 1920×1080 | 150 | 59 | 0.93 M (most 1.43 M) | 625 (most 984) | 471 MB | 2052 MB |
