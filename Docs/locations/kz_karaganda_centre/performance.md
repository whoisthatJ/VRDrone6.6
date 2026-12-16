# kz_karaganda_centre: performance

Flown by `LocationBenchmark` in editor play mode on the development PC (not a player build).

## With the L5 kits (D-L58, 15 Dec 2026)

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (L5 kits) | 1920×1080 | 149 | 70 | 0.94 M (most 1.34 M) | 612 (most 1012) | 451 MB | 1147 MB |
| Low (L5 kits) | 1920×1080 | 160 | 78 | 0.65 M (most 0.97 M) | 463 (most 780) | 341 MB | 1147 MB |
| High (L5, after a warm-up flight) | 1920×1080 | 151 | 94 | 0.93 M (most 1.34 M) | 604 (most 1012) | 451 MB | 1314 MB |
| High (L5, after a warm-up flight) | 1920×1080 | 139 | 52 | 0.93 M (most 1.34 M) | 605 (most 1012) | 451 MB | 1313 MB |
| High (L5, quiet PC) | 1920×1080 | 140 | 43 | 0.94 M (most 1.34 M) | 610 (most 1012) | 450 MB | 1411 MB |
| High (L5, quiet PC) | 1920×1080 | 132 | 34 | 0.92 M (most 1.34 M) | 597 (most 1012) | 450 MB | 1412 MB |
| Low (L5, quiet PC) | 1920×1080 | 137 | 41 | 0.65 M (most 0.97 M) | 464 (most 780) | 341 MB | 1412 MB |

In the order flown. "L5 kits" rows are first flights after opening the scene. "Quiet PC" rows were flown 11:06 to 12:01 in an editor open for many hours; the graphics card was about 40% busy, so the processor side was the limit. Scenes did not change between rows, yet the rates fell during the day: these numbers are not accepted as final, and a run in a freshly started editor is still to be done.

### After restarting the editor (same day, afternoon)

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (L5, split) | 1920×1080 | 164 | 102 | 0.93 M (most 1.34 M) | 605 (most 1012) | 449 MB | 1135 MB |
| High (L5, split) | 1920×1080 | 163 | 74 | 0.93 M (most 1.34 M) | 606 (most 1012) | 449 MB | 1135 MB |

Where the last flight's time went (`PlayerLoop` is the game's main-thread work; the rest of the frame is outside it, mostly the editor):

```
High (L5, split): 14203 frames; median 5.98 ms, 99th 9.00 ms, longest 48 38 33 32 31 29 29 27
  all frames, ms: PlayerLoop 3.54, GC.Collect 0.01
  slowest 1%, ms: frame 13.45, PlayerLoop 8.43, GC.Collect 0.38
```

### After the work on the visuals (16 December 2026)

Faithful landmarks, façades after photographs, the mixed ground and the new sky. One flight in the editor's play mode, in an editor that had been open for many hours (the process held 2 GB), so compare with the rows above with care.

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (visuals) | 1920×1080 | 145 | 63 | 0.98 M (most 1.43 M) | 617 (most 1035) | 492 MB | 2042 MB |
