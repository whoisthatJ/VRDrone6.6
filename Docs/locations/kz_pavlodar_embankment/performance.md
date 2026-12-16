# kz_pavlodar_embankment: performance

Flown by `LocationBenchmark` in editor play mode on the development PC (not a player build).

## With the L5 kits (D-L58, 15 Dec 2026)

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (L5 kits) | 1920×1080 | 153 | 58 | 0.96 M (most 1.52 M) | 608 (most 968) | 438 MB | 1171 MB |
| Low (L5 kits) | 1920×1080 | 165 | 58 | 0.72 M (most 1.19 M) | 450 (most 732) | 328 MB | 1172 MB |
| High (L5, after a warm-up flight) | 1920×1080 | 101 | 61 | 0.93 M (most 1.52 M) | 589 (most 968) | 438 MB | 1308 MB |
| High (L5, after a warm-up flight) | 1920×1080 | 101 | 60 | 0.93 M (most 1.52 M) | 590 (most 968) | 438 MB | 1309 MB |
| High (L5, quiet PC) | 1920×1080 | 137 | 49 | 0.95 M (most 1.52 M) | 602 (most 968) | 438 MB | 1466 MB |
| High (L5, quiet PC) | 1920×1080 | 145 | 74 | 0.96 M (most 1.52 M) | 608 (most 968) | 438 MB | 1465 MB |
| Low (L5, quiet PC) | 1920×1080 | 155 | 74 | 0.71 M (most 1.19 M) | 449 (most 732) | 328 MB | 1465 MB |

In the order flown. "L5 kits" rows are first flights after opening the scene. "Quiet PC" rows were flown 11:06 to 12:01 in an editor open for many hours; the graphics card was about 40% busy, so the processor side was the limit. Scenes did not change between rows, yet the rates fell during the day: these numbers are not accepted as final, and a run in a freshly started editor is still to be done.

### After restarting the editor (same day, afternoon)

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (L5, split) | 1920×1080 | 163 | 104 | 0.96 M (most 1.52 M) | 608 (most 968) | 436 MB | 1170 MB |
| High (L5, split) | 1920×1080 | 164 | 103 | 0.95 M (most 1.52 M) | 606 (most 968) | 436 MB | 1169 MB |

Where the last flight's time went (`PlayerLoop` is the game's main-thread work; the rest of the frame is outside it, mostly the editor):

```
High (L5, split): 14304 frames; median 5.99 ms, 99th 8.56 ms, longest 17 16 16 15 15 15 15 14
  all frames, ms: PlayerLoop 3.53, GC.Collect 0.01
  slowest 1%, ms: frame 9.75, PlayerLoop 5.84, GC.Collect 0.46
```

### After the work on the visuals (16 December 2026)

Faithful landmarks, façades after photographs, the mixed ground and the new sky. One flight in the editor's play mode, in an editor that had been open for many hours (the process held 2 GB), so compare with the rows above with care.

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (visuals) | 1920×1080 | 155 | 69 | 1.00 M (most 1.62 M) | 616 (most 1000) | 481 MB | 2040 MB |
