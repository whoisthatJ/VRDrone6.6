# kz_astana_nurzhol: performance

Flown by `LocationBenchmark` in editor play mode on the development PC (not a player build), 14 Dec 2026.

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (first generation) | 1920×1080 | 159 | 85 | 1.36 M (most 1.92 M) | 998 (most 1479) | 486 MB | 1163 MB |
| Low (first generation) | 1920×1080 | 176 | 120 | 1.14 M (most 1.71 M) | 805 (most 1187) | 377 MB | 1163 MB |
| High (modern and glass kits, repeating floors) | 1920×1080 | 161 | 114 | 1.38 M (most 1.96 M) | 994 (most 1479) | 496 MB | 1282 MB |
| Low (modern and glass kits, repeating floors) | 1920×1080 | 175 | 122 | 1.16 M (most 1.75 M) | 804 (most 1187) | 386 MB | 1283 MB |

## With the L5 kits (D-L58, 15 Dec 2026)

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (L5 kits) | 1920×1080 | 148 | 85 | 1.39 M (most 1.99 M) | 994 (most 1479) | 488 MB | 1121 MB |
| Low (L5 kits) | 1920×1080 | 158 | 84 | 1.16 M (most 1.77 M) | 797 (most 1187) | 378 MB | 1122 MB |
| High (L5, after a warm-up flight) | 1920×1080 | 144 | 88 | 1.39 M (most 1.99 M) | 995 (most 1479) | 488 MB | 1349 MB |
| High (L5, after a warm-up flight) | 1920×1080 | 147 | 94 | 1.40 M (most 1.99 M) | 999 (most 1479) | 488 MB | 1348 MB |
| High (L5, quiet PC) | 1920×1080 | 138 | 47 | 1.39 M (most 1.99 M) | 996 (most 1479) | 488 MB | 1433 MB |
| High (L5, quiet PC) | 1920×1080 | 146 | 82 | 1.39 M (most 1.99 M) | 995 (most 1479) | 488 MB | 1433 MB |
| Low (L5, quiet PC) | 1920×1080 | 156 | 91 | 1.16 M (most 1.77 M) | 803 (most 1187) | 379 MB | 1433 MB |

In the order flown. "L5 kits" rows are first flights after opening the scene. "Quiet PC" rows were flown 11:06 to 12:01 in an editor open for many hours; the graphics card was about 40% busy, so the processor side was the limit. Scenes did not change between rows, yet the rates fell during the day: these numbers are not accepted as final, and a run in a freshly started editor is still to be done.

### After restarting the editor (same day, afternoon)

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (L5, split) | 1920×1080 | 155 | 72 | 1.38 M (most 1.99 M) | 989 (most 1479) | 486 MB | 1153 MB |
| High (L5, split) | 1920×1080 | 153 | 103 | 1.40 M (most 1.99 M) | 999 (most 1479) | 486 MB | 1153 MB |

Where the last flight's time went (`PlayerLoop` is the game's main-thread work; the rest of the frame is outside it, mostly the editor):

```
High (L5, split): 13313 frames; median 6.52 ms, 99th 8.73 ms, longest 16 16 16 16 15 15 14 14
  all frames, ms: PlayerLoop 3.92, GC.Collect 0.00
  slowest 1%, ms: frame 9.75, PlayerLoop 5.89, GC.Collect 0.43
```

### After the work on the visuals (16 December 2026)

Faithful landmarks, façades after photographs, the mixed ground and the new sky. One flight in the editor's play mode, in an editor that had been open for many hours (the process held 2 GB), so compare with the rows above with care.

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (visuals) | 1920×1080 | 142 | 69 | 1.57 M (most 2.25 M) | 1010 (most 1504) | 559 MB | 2122 MB |
