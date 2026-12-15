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
