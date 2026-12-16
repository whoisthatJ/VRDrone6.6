# kz_turkistan_azret_sultan: performance

Flown by `LocationBenchmark` in editor play mode on the development PC (not a player build).

## With the L5 kits (D-L58, 15 Dec 2026)

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (L5 kits) | 1920×1080 | 166 | 105 | 0.81 M (most 1.19 M) | 532 (most 872) | 469 MB | 1216 MB |
| Low (L5 kits) | 1920×1080 | 179 | 115 | 0.49 M (most 0.74 M) | 395 (most 651) | 360 MB | 1216 MB |
| High (L5, quiet PC) | 1920×1080 | 148 | 67 | 0.81 M (most 1.19 M) | 532 (most 872) | 470 MB | 1509 MB |
| High (L5, quiet PC) | 1920×1080 | 140 | 48 | 0.81 M (most 1.19 M) | 539 (most 872) | 470 MB | 1508 MB |
| Low (L5, quiet PC) | 1920×1080 | 151 | 56 | 0.49 M (most 0.74 M) | 397 (most 651) | 360 MB | 1509 MB |

In the order flown. "L5 kits" rows are first flights after opening the scene. "Quiet PC" rows were flown 11:06 to 12:01 in an editor open for many hours; the graphics card was about 40% busy, so the processor side was the limit. Scenes did not change between rows, yet the rates fell during the day: these numbers are not accepted as final, and a run in a freshly started editor is still to be done.

### After restarting the editor (same day, afternoon)

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (L5, fresh editor) | 1920×1080 | 155 | 70 | 0.81 M (most 1.19 M) | 531 (most 872) | 468 MB | 996 MB |
| High (L5, fresh editor) | 1920×1080 | 151 | 65 | 0.81 M (most 1.19 M) | 533 (most 872) | 468 MB | 996 MB |
| Low (L5, fresh editor) | 1920×1080 | 167 | 79 | 0.49 M (most 0.74 M) | 395 (most 651) | 358 MB | 997 MB |
| High (L5, split) | 1920×1080 | 150 | 67 | 0.81 M (most 1.19 M) | 531 (most 872) | 468 MB | 1048 MB |
| High (L5, split) | 1920×1080 | 148 | 80 | 0.81 M (most 1.19 M) | 531 (most 872) | 468 MB | 1049 MB |

Where the last flight's time went (`PlayerLoop` is the game's main-thread work; the rest of the frame is outside it, mostly the editor):

```
High (L5, split): 12861 frames; median 6.59 ms, 99th 10.81 ms, longest 24 23 19 18 18 18 17 17
  all frames, ms: PlayerLoop 3.90, GC.Collect 0.00
  slowest 1%, ms: frame 12.57, PlayerLoop 7.18, GC.Collect 0.26
```

### After the work on the visuals (16 December 2026)

Faithful landmarks, façades after photographs, the mixed ground and the new sky. One flight in the editor's play mode, in an editor that had been open for many hours (the process held 2 GB), so compare with the rows above with care.

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (visuals) | 1920×1080 | 158 | 75 | 0.85 M (most 1.23 M) | 552 (most 913) | 512 MB | 2082 MB |
