# TestTown

400 × 400 m around 45.0° N, 65.0° E. Written by `geo/tests/make_testtown.py`; do not edit the `.osm` files by hand.
Coordinates are metres east and north of the origin. The ground rises 6% to the north (100 m at the origin).

```
 north
  200 ┬──────────────── power line (y ≈ 180) ─────────────────
      │                         B (Kazakh name only, tertiary)
  150 │                         │              C ──── service road, dead end
  100 │      ( roundabout )     │              │ (Russian name, width 5, old name)
      │           │             │   school h=12│
   50 │ courtyard │    office   │   [9 floors] │ [yes][house][2 fl]
    0 ┼═══════════╧═════════════╪══════════════╧══════════  A (three names, 2 lanes, lit) + tram
      │ trees ···               │   square            pond
 -100 │═════════════════════════╪═════════════════════════  dual carriageway (two one-way, 8 m apart)
 -148 │ ────────────────────────┼──────────────── bank road (passes under the bridge)
 -160 │ ~~~~~~~~~~~~~~~~~~~~~~ bridge ~~~~~~~~~~~~~~~~~~~~  river
 -200 ┴
     -200                       0                        200  east
```

DirtyTown adds eight broken features in the corners (ids 9001–9008 and relation 9104): a self-crossing outline,
a street of one point, a building of two points, a hole outside its outline, one id used twice, a height of
"tall", a lane count of −1, a name of 300 characters.
