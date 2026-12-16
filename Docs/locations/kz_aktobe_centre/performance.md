# kz_aktobe_centre: performance

Flown by `LocationBenchmark` in editor play mode on the development PC (not a player build).

## With the L5 kits (D-L58, 15 Dec 2026)

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (L5 kits) | 1920×1080 | 153 | 98 | 1.20 M (most 1.81 M) | 653 (most 1080) | 465 MB | 1183 MB |
| Low (L5 kits) | 1920×1080 | 162 | 83 | 0.82 M (most 1.23 M) | 483 (most 822) | 354 MB | 1137 MB |
| High (L5, quiet PC) | 1920×1080 | 127 | 46 | 1.21 M (most 1.81 M) | 667 (most 1080) | 465 MB | 1447 MB |
| High (L5, quiet PC) | 1920×1080 | 128 | 44 | 1.20 M (most 1.81 M) | 654 (most 1080) | 465 MB | 1448 MB |
| Low (L5, quiet PC) | 1920×1080 | 136 | 48 | 0.83 M (most 1.23 M) | 486 (most 822) | 356 MB | 1449 MB |

In the order flown. "L5 kits" rows are first flights after opening the scene. "Quiet PC" rows were flown 11:06 to 12:01 in an editor open for many hours; the graphics card was about 40% busy, so the processor side was the limit. Scenes did not change between rows, yet the rates fell during the day: these numbers are not accepted as final, and a run in a freshly started editor is still to be done.

### After restarting the editor (same day, afternoon)

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (L5, split) | 1920×1080 | 164 | 107 | 1.20 M (most 1.81 M) | 650 (most 1080) | 463 MB | 1180 MB |
| High (L5, split) | 1920×1080 | 165 | 103 | 1.19 M (most 1.81 M) | 648 (most 1080) | 463 MB | 1181 MB |

Where the last flight's time went (`PlayerLoop` is the game's main-thread work; the rest of the frame is outside it, mostly the editor):

```
High (L5, split): 14391 frames; median 5.97 ms, 99th 8.57 ms, longest 16 15 15 15 15 15 15 14
  all frames, ms: PlayerLoop 3.53, GC.Collect 0.00
  slowest 1%, ms: frame 9.68, PlayerLoop 5.90, GC.Collect 0.35
```

### After the work on the visuals (16 December 2026)

Faithful landmarks, façades after photographs, the mixed ground and the new sky. One flight in the editor's play mode, in an editor that had been open for many hours (the process held 2 GB), so compare with the rows above with care.

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (visuals) | 1920×1080 | 133 | 19 | 1.23 M (most 3.25 M) | 669 (most 1657) | 507 MB | 2018 MB |
| High (visuals, again) | 1920×1080 | 152 | 72 | 1.24 M (most 1.90 M) | 662 (most 1106) | 508 MB | 2167 MB |
