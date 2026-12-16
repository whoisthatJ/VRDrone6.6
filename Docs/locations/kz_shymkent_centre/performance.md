# kz_shymkent_centre: performance

Flown by `LocationBenchmark` in editor play mode on the development PC (not a player build), 14 Dec 2026.

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (first generation) | 1920×1080 | 169 | 118 | 1.26 M (most 1.86 M) | 728 (most 1212) | 463 MB | 1153 MB |
| Low (first generation) | 1920×1080 | 177 | 116 | 0.89 M (most 1.34 M) | 570 (most 986) | 354 MB | 1153 MB |

## With the L5 kits (D-L58, 15 Dec 2026)

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (L5 kits) | 1920×1080 | 144 | 54 | 1.28 M (most 1.86 M) | 736 (most 1212) | 464 MB | 1115 MB |
| Low (L5 kits) | 1920×1080 | 162 | 88 | 0.90 M (most 1.35 M) | 565 (most 984) | 355 MB | 1117 MB |
| High (L5 kits) | 1920×1080 | 159 | 101 | 1.27 M (most 1.86 M) | 729 (most 1212) | 465 MB | 1254 MB |
| Low (L5 kits) | 1920×1080 | 172 | 108 | 0.90 M (most 1.35 M) | 567 (most 986) | 356 MB | 1255 MB |
| High (L5, quiet PC) | 1920×1080 | 142 | 45 | 1.25 M (most 1.86 M) | 721 (most 1212) | 465 MB | 1468 MB |
| High (L5, quiet PC) | 1920×1080 | 144 | 58 | 1.28 M (most 1.86 M) | 745 (most 1212) | 465 MB | 1469 MB |
| Low (L5, quiet PC) | 1920×1080 | 152 | 60 | 0.90 M (most 1.35 M) | 571 (most 986) | 356 MB | 1469 MB |

In the order flown. "L5 kits" rows are first flights after opening the scene. "Quiet PC" rows were flown 11:06 to 12:01 in an editor open for many hours; the graphics card was about 40% busy, so the processor side was the limit. Scenes did not change between rows, yet the rates fell during the day: these numbers are not accepted as final, and a run in a freshly started editor is still to be done.

### After restarting the editor (same day, afternoon)

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (L5, fresh editor) | 1920×1080 | 147 | 58 | 1.27 M (most 1.86 M) | 727 (most 1212) | 463 MB | 1041 MB |
| High (L5, fresh editor) | 1920×1080 | 144 | 61 | 1.27 M (most 1.86 M) | 732 (most 1212) | 463 MB | 1041 MB |
| Low (L5, fresh editor) | 1920×1080 | 160 | 79 | 0.89 M (most 1.35 M) | 565 (most 984) | 354 MB | 1042 MB |
| High (L5, split) | 1920×1080 | 150 | 76 | 1.28 M (most 1.86 M) | 733 (most 1212) | 463 MB | 1096 MB |
| High (L5, split) | 1920×1080 | 148 | 64 | 1.27 M (most 1.86 M) | 727 (most 1212) | 463 MB | 1096 MB |

Where the last flight's time went (`PlayerLoop` is the game's main-thread work; the rest of the frame is outside it, mostly the editor):

```
High (L5, split): 12906 frames; median 6.62 ms, 99th 10.55 ms, longest 56 55 43 36 35 33 33 32
  all frames, ms: PlayerLoop 3.97, GC.Collect 0.01
  slowest 1%, ms: frame 15.71, PlayerLoop 9.74, GC.Collect 0.42
```

### After the work on the visuals (16 December 2026)

Faithful landmarks, façades after photographs, the mixed ground and the new sky. One flight in the editor's play mode, in an editor that had been open for many hours (the process held 2 GB), so compare with the rows above with care.

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (visuals) | 1920×1080 | 146 | 70 | 1.32 M (most 1.95 M) | 739 (most 1247) | 507 MB | 2070 MB |
