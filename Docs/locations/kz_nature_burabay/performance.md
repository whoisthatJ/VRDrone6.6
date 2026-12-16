# kz_nature_burabay: performance

Flown by `LocationBenchmark` in editor play mode on the development PC (not a player build).

## With the nature pipeline (D-L60, 16 Dec 2026)

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (L6, nature) | 1920×1080 | 168 | 94 | 2.07 M (most 2.81 M) | 992 (most 1363) | 609 MB | 1470 MB |
| High (L6, nature) | 1920×1080 | 174 | 114 | 2.07 M (most 2.81 M) | 990 (most 1363) | 609 MB | 1471 MB |
| Low (L6, nature) | 1920×1080 | 173 | 71 | 1.32 M (most 1.78 M) | 864 (most 1176) | 499 MB | 1489 MB |
| Low (L6, nature) | 1920×1080 | 185 | 118 | 1.33 M (most 1.78 M) | 867 (most 1176) | 499 MB | 1488 MB |

In the order flown. Data builds and tests ran on the PC during some of these flights. Both Low flights are inside the school budget of §12 (60 frames a second, 45 in the slowest 1%, 2 M triangles, 1,200 draw calls), on this PC; a school PC with built-in graphics has not been measured. Medium was not flown.
The generated files take 257 MB on disk.

Where the last High flight's time went (`PlayerLoop` is the game's main-thread work; the rest of the frame is outside it, mostly the editor):

```
High (L6, nature): 15149 frames; median 5.62 ms, 99th 7.72 ms, longest 18 16 16 16 16 15 15 15
  all frames, ms: PlayerLoop 3.19, EditorLoop 0.00, GC.Collect 0.00, Gfx.WaitForPresentOnGfxThread 0.00, Gfx.WaitForCommands 0.00
  slowest 1%, ms: frame 8.78, PlayerLoop 4.78, EditorLoop 0.00, GC.Collect 0.42, Gfx.WaitForPresentOnGfxThread 0.00, Gfx.WaitForCommands 0.00
```

### After the work on the visuals (16 December 2026)

Faithful landmarks, façades after photographs, the mixed ground and the new sky. One flight in the editor's play mode, in an editor that had been open for many hours (the process held 2 GB), so compare with the rows above with care.

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (visuals) | 1920×1080 | 139 | 66 | 2.06 M (most 2.76 M) | 1045 (most 1430) | 654 MB | 2377 MB |
