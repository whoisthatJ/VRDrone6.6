# kz_nature_charyn: performance

Flown by `LocationBenchmark` in editor play mode on the development PC (not a player build).

## With the nature pipeline (D-L60, 16 Dec 2026)

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (L6, nature) | 1920×1080 | 179 | 113 | 1.28 M (most 1.72 M) | 745 (most 995) | 576 MB | 1435 MB |
| High (L6, nature) | 1920×1080 | 179 | 113 | 1.28 M (most 1.72 M) | 745 (most 994) | 576 MB | 1435 MB |
| Low (L6, nature) | 1920×1080 | 188 | 120 | 0.94 M (most 1.35 M) | 624 (most 830) | 467 MB | 1495 MB |
| Low (L6, nature) | 1920×1080 | 187 | 97 | 0.94 M (most 1.35 M) | 624 (most 830) | 467 MB | 1494 MB |

In the order flown. Data builds and tests ran on the PC during some of these flights. Both Low flights are inside the school budget of §12 (60 frames a second, 45 in the slowest 1%, 2 M triangles, 1,200 draw calls), on this PC; a school PC with built-in graphics has not been measured. Medium was not flown.
The generated files take 224 MB on disk.

Where the last High flight's time went (`PlayerLoop` is the game's main-thread work; the rest of the frame is outside it, mostly the editor):

```
High (L6, nature): 15568 frames; median 5.45 ms, 99th 7.69 ms, longest 19 16 15 15 14 14 14 14
  all frames, ms: PlayerLoop 3.03, EditorLoop 0.00, GC.Collect 0.01, Gfx.WaitForPresentOnGfxThread 0.00, Gfx.WaitForCommands 0.00
  slowest 1%, ms: frame 8.84, PlayerLoop 4.95, EditorLoop 0.00, GC.Collect 0.51, Gfx.WaitForPresentOnGfxThread 0.00, Gfx.WaitForCommands 0.00
```

### After the work on the visuals (16 December 2026)

Faithful landmarks, façades after photographs, the mixed ground and the new sky. One flight in the editor's play mode, in an editor that had been open for many hours (the process held 2 GB), so compare with the rows above with care.

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (visuals) | 1920×1080 | 148 | 59 | 1.27 M (most 1.72 M) | 758 (most 1026) | 621 MB | 2315 MB |
