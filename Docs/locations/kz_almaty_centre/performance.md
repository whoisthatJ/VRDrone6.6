# kz_almaty_centre: benchmark flight

The first city on a slope: the Core's ground spans 70 m (highest in the south), the Ring's 386 m, with its
highest ground 283 m over the origin in the south-east; mountains fill the far view to the south. 11,736 buildings, 11,389 streets (834 km; 150 tunnels
are not generated), 40,127 trees, 5,125 pieces of street furniture, 1,746 name plates. No landmark models yet
(its rights rows are undecided). Pictures: `look_south.jpg`, `look_west.jpg`, `look_street.jpg`.

Measured by `LocationBenchmark.Fly` on the scene `LocationScenes.Save` writes, the 90-second flight of
LOCATIONS_PLAN.md §12 (see the pilot's `performance.md`), whose heights are now over the ground under the camera.

## As the generators stood after the pilot

4.51 M triangles in 1,400 objects. A flat city's ground is drawn coarse (the pilot's Core every 4 m, its Ring
every 16 m); Almaty's is nowhere even enough for that, and stayed at 2 m and 8 m.

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High | 1920×1080 | 147 | 41 | 3.39 M (most 6.14 M) | 752 (most 1179) | 803 MB | 1378 MB |
| Low | 1920×1080 | 160 | 68 | 2.54 M (most 5.63 M) | 482 (most 826) | 693 MB | 1378 MB |

**Outside the budgets**: High's slowest frames (limit 90) and its heaviest view (limit 4 M); Low's triangles in
view (limit 2 M) on average and at the peak.

Where the heaviest view's 4.85 M went (looking west over the whole city from 150 m; the counter counts a triangle
once for each pass that draws it, so twice for most): ground 1.95 M, trees 1.32 M, streets 1.23 M, buildings 0.24 M.

## With detail by distance (D-L52)

| What | Before | After |
|---|---|---|
| Ground | every chunk at its zone's step | a Core chunk is drawn every 8 m from beyond 250 m, a Ring chunk on a slope every 32 m from beyond 600 m (lowered so it never rises over what stands on the ground); even Ring chunks are coarser to begin with; no shadow |
| Streets | a point every 4.4 m: 960,514 triangles | runs in one line keep their ends and a point every 24 m at most: 366,460 triangles; no shadow, except bridges |
| Trees | 31 triangles each on average | over the Core and near it, simple shapes from beyond 280 m; further than 400 m outside the Core, simple always; not drawn from beyond 3.6 km on High and 1.7 km on Low |

The distances are for a detail setting of 1; High's is 1.5 and Low's 0.7, so High swaps later and Low sooner.
3.75 M triangles in 1,642 objects, stand-ins included.

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High | 1920×1080 | 159 | 105 | 1.38 M (most 2.31 M) | 666 (most 1147) | 733 MB | 1688 MB |
| Low | 1920×1080 | 171 | 106 | 0.89 M (most 1.67 M) | 470 (most 825) | 624 MB | 1688 MB |

Budgets of §12: High ≥ 144 and ≥ 90, ≤ 4 M triangles, ≤ 1,500 draw calls; Low ≥ 60 and ≥ 45, ≤ 2 M, ≤ 1,200.
**Both presets are inside them.** High's slowest 1% over five flights, the first four while the distances
were still being set: 84 (the first of a session), 104, 103, 103, then 105.

**What this run is and is not.** In the Unity editor, in play mode, on this development PC (GeForce GTX 1650 Ti),
on 10 December 2026, geodatabase `c0e04152…`. Not a player build; no drone, no interface, no weather. Load time,
the Intel-graphics preset and memory against their budgets were not measured. The flight scene that the menu
loads (with the drone and the interface) was flown once by hand at about 120 frames a second, not benchmarked.

**Seen and not put right.** A canal (aryk) drawn as a ribbon shows blue through the ground at the foot of a house
at about (−100, 0). Some streets stand a metre or two over the street beside them on a steep side slope; whether
the map or the generator is at fault has not been looked into.

## With the world kept outside the scenes (D-L53)

Same flight, editor play mode, same PC. Columns: preset, screen, frames a second, slowest 1%, triangles, draw calls, graphics memory, all memory. The pilot's first High flight after opening the scene gave 147 / 42; the two after it 169 / 112 and 166 / 112.

| High (shared world) | 1920×1080 | 163 | 111 | 1.38 M (most 2.31 M) | 660 (most 1115) | 651 MB | 1856 MB |
| Low (shared world) | 1920×1080 | 177 | 119 | 0.90 M (most 1.67 M) | 475 (most 810) | 524 MB | 1838 MB |

## Trees as instances of shared models: tried, not kept (D-L54)

| High (ground restored, trees merged) | 1920×1080 | 172 | 116 | 1.38 M (most 2.31 M) | 666 (most 1147) | 670 MB | 2038 MB |
| Low (ground restored, trees merged) | 1920×1080 | 180 | 107 | 0.90 M (most 1.67 M) | 480 (most 829) | 561 MB | 2037 MB |
| High (instanced trees, 12 models a cell) | 1920×1080 | 70 | 43 | 1.26 M (most 2.29 M) | 2183 (most 4192) | 520 MB | 1905 MB |
| Low (instanced trees, 12 models a cell) | 1920×1080 | 100 | 64 | 0.85 M (most 1.66 M) | 1246 (most 2180) | 411 MB | 1906 MB |
| High (instanced trees, one model) | 1920×1080 | 123 | 80 | 1.36 M (most 2.30 M) | 671 (most 1227) | 508 MB | 1932 MB |
| Low (instanced trees, one model) | 1920×1080 | 146 | 102 | 0.89 M (most 1.66 M) | 484 (most 853) | 399 MB | 1933 MB |

The "shared world" rows of the section above were flown while the ground had no material (it was drawn in the error colour); the first two rows here are the same flight with the ground as it should be.

## Lit in play mode again (D-L55)

Every row since D-L53 above was flown with the city drawn unlit: Unity's static batching dropped the packed directions of the meshes in play mode. The generated objects are now left out of static batching; these rows are the same flight with the city lit.

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (no static batching, lit) | 1920×1080 | 159 | 102 | 1.38 M (most 2.31 M) | 705 (most 1269) | 467 MB | 2130 MB |
| High (no static batching, lit) | 1920×1080 | 159 | 104 | 1.38 M (most 2.31 M) | 704 (most 1269) | 467 MB | 2130 MB |
| Low (no static batching, lit) | 1920×1080 | 173 | 113 | 0.90 M (most 1.67 M) | 542 (most 1032) | 357 MB | 2131 MB |

## With the L5 kits (D-L58, 15 Dec 2026)

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (L5 kits) | 1920×1080 | 150 | 65 | 1.41 M (most 2.41 M) | 703 (most 1269) | 518 MB | 1159 MB |
| Low (L5 kits) | 1920×1080 | 161 | 62 | 0.93 M (most 1.78 M) | 545 (most 1032) | 408 MB | 1159 MB |
| High (L5, after a warm-up flight) | 1920×1080 | 129 | 46 | 1.42 M (most 2.41 M) | 709 (most 1269) | 519 MB | 1341 MB |
| High (L5, after a warm-up flight) | 1920×1080 | 126 | 51 | 1.46 M (most 2.41 M) | 723 (most 1269) | 519 MB | 1340 MB |
| High (L5, quiet PC) | 1920×1080 | 134 | 82 | 1.42 M (most 2.41 M) | 707 (most 1269) | 545 MB | 1550 MB |
| High (L5, quiet PC) | 1920×1080 | 135 | 84 | 1.42 M (most 2.41 M) | 706 (most 1269) | 545 MB | 1550 MB |
| Low (L5, quiet PC) | 1920×1080 | 141 | 85 | 0.93 M (most 1.78 M) | 544 (most 1032) | 436 MB | 1550 MB |

In the order flown. "L5 kits" rows are first flights after opening the scene. "Quiet PC" rows were flown 11:06 to 12:01 in an editor open for many hours; the graphics card was about 40% busy, so the processor side was the limit. Scenes did not change between rows, yet the rates fell during the day: these numbers are not accepted as final, and a run in a freshly started editor is still to be done.

### After restarting the editor (same day, afternoon)

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (L5, split) | 1920×1080 | 148 | 60 | 1.43 M (most 2.41 M) | 711 (most 1269) | 517 MB | 1181 MB |
| High (L5, split) | 1920×1080 | 155 | 63 | 1.40 M (most 2.41 M) | 696 (most 1269) | 517 MB | 1182 MB |

Where the last flight's time went (`PlayerLoop` is the game's main-thread work; the rest of the frame is outside it, mostly the editor):

```
High (L5, split): 13522 frames; median 6.24 ms, 99th 10.25 ms, longest 233 73 57 47 42 29 28 24
  all frames, ms: PlayerLoop 3.77, GC.Collect 0.00
  slowest 1%, ms: frame 15.93, PlayerLoop 7.87, GC.Collect 0.30
```

### After the work on the visuals (16 December 2026)

Faithful landmarks, façades after photographs, the mixed ground and the new sky. One flight in the editor's play mode, in an editor that had been open for many hours (the process held 2 GB), so compare with the rows above with care.

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (visuals) | 1920×1080 | 145 | 72 | 1.55 M (most 2.59 M) | 713 (most 1306) | 565 MB | 2143 MB |
