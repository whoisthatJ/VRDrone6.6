# kz_nature_ile_alatau: performance

Flown by `LocationBenchmark` in editor play mode on the development PC (not a player build).

## With the nature pipeline (D-L60, 16 Dec 2026)

| Preset | Picture | Frames a second | Slowest 1% | Triangles in view | Draw calls | Graphics memory | Process memory |
|---|---|---|---|---|---|---|---|
| High (L6, nature) | 1920×1080 | 161 | 98 | 1.60 M (most 2.16 M) | 996 (most 1395) | 680 MB | 1564 MB |
| High (L6, nature) | 1920×1080 | 172 | 101 | 1.59 M (most 2.16 M) | 991 (most 1395) | 680 MB | 1563 MB |

In the order flown. Data builds and tests ran on the PC during some of these flights. The other presets were not flown.
The generated files take 304 MB on disk.

Where the last flight's time went (`PlayerLoop` is the game's main-thread work; the rest of the frame is outside it, mostly the editor):

```
High (L6, nature): 14926 frames; median 5.64 ms, 99th 8.44 ms, longest 39 20 18 17 16 16 16 16
  all frames, ms: PlayerLoop 3.24, EditorLoop 0.00, GC.Collect 0.01, Gfx.WaitForPresentOnGfxThread 0.00, Gfx.WaitForCommands 0.00
  slowest 1%, ms: frame 9.93, PlayerLoop 5.67, EditorLoop 0.00, GC.Collect 0.51, Gfx.WaitForPresentOnGfxThread 0.00, Gfx.WaitForCommands 0.00
```
