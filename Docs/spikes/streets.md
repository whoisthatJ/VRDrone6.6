# Spike: street surfaces at junctions (L0)

**Question.** Does the plan's simple rule (carriageway = the union of the buffered centre-lines; sidewalk = a wider
buffer minus the carriageway; narrow gaps become medians) give usable junctions on real map data, or is the
`osm2streets` library needed?

**What was done.** `geo/l0/streets_spike.py` on Kyzylorda (1,885 street segments within 3 km of the seed point), with
the plan's width rules, drew four 240 m windows: `streets/kyzylorda_crossroads.png`, `_roundabout.png`,
`_dual_carriageway.png`, `_bridge.png`.

**Where widths came from:** 1 segment has a mapped width, 73 have a lane count, **1,624 use the default for their
class**. So in this city "widths follow the map" means "widths follow the class of the street".

**What I see in the pictures.**
- **Roundabout with dual carriageways:** good. The ring is a clean annulus, the split approaches join it without
  gaps, and the strips between the two directions of each approach come out as medians.
- **Ordinary crossroads:** good. One continuous surface, round corners from the buffer.
- **Wrong 1, medians.** The gap-closing rule also paints small green triangles in the corners of ordinary T-junctions
  and inside tight service-road bends. Those should be carriageway (a corner fillet) or sidewalk, not median. Fix:
  call a closed gap a median only if it lies between two one-way roads of the same name or class; other closed gaps
  join the carriageway.
- **Wrong 2, bridges.** The bridge and the road under it are merged into one flat crossroads. The union must be done
  **per level**: segments tagged `bridge` or with a `layer` are buffered on their own level and never merged with
  the ground level. This is the plan's review-focus item 3, and the rule as written in the plan does not cover it.
- **Wrong 3, dead ends** end in a half circle (the round cap). Harmless, but a flat end is truer; use flat caps at
  ends that touch nothing.
- Sidewalks follow every street at a constant 2.5 m, whether or not the map says there is one: in private-house
  streets that is a guess, and it is tagged "Look", not "Map".

**The `osm2streets` comparison was not done.** The library is written in Rust and published for JavaScript; there is
no ready-made Python package for it (checked on the Python package index today), so using it means either a
compiler or a second tool chain (Node.js) inside the pipeline. That is a tool outside plan §5.1, so it waits for the
owner's word.

**Recommendation.** Keep the buffer-union rule with the three fixes above. It is 60 lines of code, it is
deterministic, and it meets acceptance test 4 by construction (the surface is built around the map's own
centre-lines). Look at `osm2streets` again only if lane-level detail (turn lanes, stop lines by lane) is asked for.
