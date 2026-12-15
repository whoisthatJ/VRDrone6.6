# kz_nature_charyn: performance

Flown by `LocationBenchmark` in editor play mode on the development PC (not a player build).

## With the nature pipeline (D-L60, 16 Dec 2026)

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (L6, nature) | 1920×1080 | 179 | 113 | 1.28 M (most 1.72 M) | 745 (most 995) | 576 MB | 1435 MB |
| High (L6, nature) | 1920×1080 | 179 | 113 | 1.28 M (most 1.72 M) | 745 (most 994) | 576 MB | 1435 MB |

In the order flown. Data builds and tests ran on the PC during some of these flights. The other presets were not flown.
The generated files take 224 MB on disk.

Where the last flight's time went (`PlayerLoop` is the game's main-thread work; the rest of the frame is outside it, mostly the editor):

```
High (L6, nature): 15568 frames; median 5.45 ms, 99th 7.69 ms, longest 19 16 15 15 14 14 14 14
  all frames, ms: PlayerLoop 3.03, EditorLoop 0.00, GC.Collect 0.01, Gfx.WaitForPresentOnGfxThread 0.00, Gfx.WaitForCommands 0.00
  slowest 1%, ms: frame 8.84, PlayerLoop 4.95, EditorLoop 0.00, GC.Collect 0.51, Gfx.WaitForPresentOnGfxThread 0.00, Gfx.WaitForCommands 0.00
```
