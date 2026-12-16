# kz_aktau_seafront: performance

Flown by `LocationBenchmark` in editor play mode on the development PC (not a player build).

## With the L5 kits (D-L58, 15 Dec 2026)

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (L5 kits) | 1920×1080 | 154 | 56 | 0.75 M (most 1.22 M) | 533 (most 877) | 417 MB | 1078 MB |
| Low (L5 kits) | 1920×1080 | 173 | 72 | 0.57 M (most 1.58 M) | 403 (most 1058) | 308 MB | 1073 MB |
| High (L5 kits) | 1920×1080 | 154 | 69 | 0.74 M (most 1.18 M) | 528 (most 877) | 417 MB | 1187 MB |
| Low (L5 kits) | 1920×1080 | 153 | 98 | 0.58 M (most 0.92 M) | 407 (most 644) | 308 MB | 1187 MB |
| High (L5, after a warm-up flight) | 1920×1080 | 147 | 72 | 0.74 M (most 1.18 M) | 529 (most 877) | 417 MB | 1210 MB |
| High (L5, after a warm-up flight) | 1920×1080 | 139 | 56 | 0.74 M (most 1.18 M) | 525 (most 877) | 417 MB | 1210 MB |
| High (L5, quiet PC) | 1920×1080 | 139 | 86 | 0.74 M (most 1.18 M) | 529 (most 877) | 418 MB | 1376 MB |
| High (L5, quiet PC) | 1920×1080 | 132 | 44 | 0.75 M (most 1.18 M) | 532 (most 877) | 418 MB | 1375 MB |
| Low (L5, quiet PC) | 1920×1080 | 140 | 79 | 0.57 M (most 0.92 M) | 402 (most 644) | 308 MB | 1376 MB |

In the order flown. "L5 kits" rows are first flights after opening the scene. "Quiet PC" rows were flown 11:06 to 12:01 in an editor open for many hours; the graphics card was about 40% busy, so the processor side was the limit. Scenes did not change between rows, yet the rates fell during the day: these numbers are not accepted as final, and a run in a freshly started editor is still to be done.

### After restarting the editor (same day, afternoon)

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (L5, split) | 1920×1080 | 165 | 109 | 0.74 M (most 1.18 M) | 527 (most 877) | 416 MB | 1118 MB |
| High (L5, split) | 1920×1080 | 167 | 112 | 0.74 M (most 1.18 M) | 527 (most 877) | 416 MB | 1119 MB |

Where the last flight's time went (`PlayerLoop` is the game's main-thread work; the rest of the frame is outside it, mostly the editor):

```
High (L5, split): 14505 frames; median 5.89 ms, 99th 8.00 ms, longest 17 15 14 14 14 13 13 13
  all frames, ms: PlayerLoop 3.41, GC.Collect 0.01
  slowest 1%, ms: frame 8.97, PlayerLoop 5.43, GC.Collect 0.50
```

### After the work on the visuals (16 December 2026)

Faithful landmarks, façades after photographs, the mixed ground and the new sky. One flight in the editor's play mode, in an editor that had been open for many hours (the process held 2 GB), so compare with the rows above with care.

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (visuals) | 1920×1080 | 158 | 75 | 0.78 M (most 1.25 M) | 539 (most 886) | 459 MB | 1992 MB |
