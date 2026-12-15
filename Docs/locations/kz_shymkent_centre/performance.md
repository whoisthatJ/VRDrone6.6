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
