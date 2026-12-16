# kz_oskemen_strelka: performance

Flown by `LocationBenchmark` in editor play mode on the development PC (not a player build).

## With the L5 kits (D-L58, 15 Dec 2026)

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (L5 kits) | 1920×1080 | 153 | 84 | 0.88 M (most 1.36 M) | 613 (most 969) | 445 MB | 1181 MB |
| Low (L5 kits) | 1920×1080 | 158 | 58 | 0.65 M (most 1.01 M) | 497 (most 784) | 336 MB | 1181 MB |
| High (L5, after a warm-up flight) | 1920×1080 | 145 | 90 | 0.87 M (most 1.36 M) | 613 (most 969) | 445 MB | 1319 MB |
| High (L5, after a warm-up flight) | 1920×1080 | 150 | 78 | 0.87 M (most 1.36 M) | 608 (most 969) | 445 MB | 1319 MB |
| High (L5, quiet PC) | 1920×1080 | 146 | 72 | 0.88 M (most 1.36 M) | 613 (most 969) | 445 MB | 1477 MB |
| High (L5, quiet PC) | 1920×1080 | 147 | 65 | 0.88 M (most 1.36 M) | 615 (most 969) | 445 MB | 1477 MB |
| Low (L5, quiet PC) | 1920×1080 | 148 | 49 | 0.64 M (most 1.01 M) | 489 (most 784) | 335 MB | 1432 MB |

In the order flown. "L5 kits" rows are first flights after opening the scene. "Quiet PC" rows were flown 11:06 to 12:01 in an editor open for many hours; the graphics card was about 40% busy, so the processor side was the limit. Scenes did not change between rows, yet the rates fell during the day: these numbers are not accepted as final, and a run in a freshly started editor is still to be done.

### After restarting the editor (same day, afternoon)

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (L5, split) | 1920×1080 | 157 | 66 | 0.87 M (most 1.36 M) | 611 (most 969) | 443 MB | 1178 MB |
| High (L5, split) | 1920×1080 | 159 | 92 | 0.87 M (most 1.36 M) | 610 (most 969) | 443 MB | 1178 MB |

Where the last flight's time went (`PlayerLoop` is the game's main-thread work; the rest of the frame is outside it, mostly the editor):

```
High (L5, split): 13839 frames; median 6.15 ms, 99th 9.04 ms, longest 33 24 22 17 17 16 15 15
  all frames, ms: PlayerLoop 3.67, GC.Collect 0.01
  slowest 1%, ms: frame 10.89, PlayerLoop 6.69, GC.Collect 0.45
```

### After the work on the visuals (16 December 2026)

Faithful landmarks, façades after photographs, the mixed ground and the new sky. One flight in the editor's play mode, in an editor that had been open for many hours (the process held 2 GB), so compare with the rows above with care.

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (visuals) | 1920×1080 | 156 | 72 | 0.92 M (most 1.43 M) | 621 (most 998) | 486 MB | 2049 MB |
