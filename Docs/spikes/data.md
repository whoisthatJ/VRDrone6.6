# Spike: all default data sources for the pilot city (L0)

**Question.** Can every source of plan §5.1 be fetched without an account, clipped to one city and laid over the
others, and what does each add?

**What was done.** For Kyzylorda, 2.5 km around the proposed Core centre: the OpenStreetMap extract (through
`geo/l0/scan.py`), Overture buildings (release 2026-11-18.0, `overturemaps download`), Copernicus GLO-30 elevation,
ESA WorldCover and the Meta + WRI canopy map (through `geo/grgeo/rasters.py`, which reads only the window it needs
from the cloud files). `geo/l0/data_spike.py` compares them. Numbers: `data/stats.json`. Pictures:
`data/kyzylorda_buildings_core.png`, `data/kyzylorda_buildings_private_houses.png`, `data/kyzylorda_canopy.jpg`.

| Source | What arrived for the Ring (19.6 km²) | Time | Notes |
|---|---|---|---|
| OpenStreetMap | 8,506 buildings; 343 with floors (4%), none with a height; 308 with a type other than "yes"; median outline 142 m² | 7.5 min for one pass over the whole country (229 MB) | The outlines are good. Almost nothing says how tall anything is |
| Overture buildings | 15,627: 8,496 are OpenStreetMap's own; **7,131 more from Microsoft's machine-detected set**, of which 532 are larger than 150 m². None has a height; 346 have floors (OpenStreetMap's) | 30 s | Only two upstream datasets here (OpenStreetMap, Microsoft; both ODbL). The default network timeout of the tool is too short on this line: it needs `--connect_timeout 60 --request_timeout 300` |
| Copernicus elevation | 162 × 228 samples; 122–143 m | 2 s | Flat; see `terrain.md` |
| WorldCover | 539 × 760 cells: built 65%, shrub 15%, bare 11%, water 3%, grass 2%, crop 2%, trees 0.6% | 2 s | Good for the ground between buildings |
| Canopy height | 5,904 × 5,904 cells at 1 m; 5.1% of the area has canopy over 3 m; tallest 32 m | 8 s | Trees can be placed from it. The map itself has 23 mapped trees |

**What the pictures show.** The blue outlines (in Overture only) are mostly sheds, garages and summer kitchens in the
yards of private houses, plus a number of whole houses the map misses at the edges. They fill the private-house
quarters in a believable way. A few are long thin shapes along fences: false detections.

**Recommendations.**
1. **Use the Microsoft outlines in private-house areas**, as the plan says, marked as machine-detected, and drop
   those under 12 m² or thinner than 2.5 m. They roughly double the building count of the Ring.
2. **Heights will be rule-based almost everywhere** (96% of buildings have neither floors nor height, and Overture
   adds none). The height chain ends in "neighbours" and "default by type" for nearly every building, so those two
   rules and the type guess deserve the most care and the customer's local knowledge (typical floors per quarter).
   The canopy map does not help: it masks buildings out.
3. **Fetch by window.** Nothing but the map extract had to be downloaded whole: the pilot city's cache is 0.3 GB
   including the country extract. The plan's "tens of GB" is not needed for the pilot.
4. **The canopy map's coverage must be checked per site** (it is nearly empty at Burabay; see `nature.md`).

**Not done.** Sentinel-2 ground colour was not fetched (the bucket is reachable; it is L2's material). Overture was
compared for buildings only.
