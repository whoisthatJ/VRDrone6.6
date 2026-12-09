# Spike: natural locations from open data (L0)

**Question.** What do the open elevation and tree data show at the three natural sites, and what is missing?

**What was done.** `geo/l0/nature_spike.py` read windows of the Copernicus 30 m elevation model and the Meta + WRI
1 m canopy-height map around each seed coordinate (approximate ones: the sites are not resolved yet), and drew
shaded-relief pictures: `nature/<site>_relief_2km.jpg` (the 2 × 2 km hero area), `_relief_20km.jpg` (the Ring),
`_canopy.jpg`. Numbers: `nature/stats.json`.

| Site | Hero area 2 × 2 km: samples | Height range | Relief | Share steeper than 45° | Canopy map |
|---|---|---|---|---|---|
| Charyn, Valley of Castles | 65 × 89 (one every 22 × 31 m) | 898–1,195 m | 297 m | 3.6% | covered; 0.6% over 3 m (desert: correct) |
| Burabay, Blue Bay | 65 × 72 | 320–385 m | 65 m | 0% | **nearly empty**: 3% of the area over 3 m, nothing at all in the middle 1.2 km |
| Ile-Alatau, Big Almaty Lake | 65 × 89 | 2,479–3,110 m | 630 m | 0.6% | 6.9% over 3 m, trees to 34 m (spruce on the slopes: plausible) |
| Ile-Alatau, Medeu to Shymbulak | 65 × 89 | 1,582–2,279 m | 697 m | 1.1% | 21.7% over 3 m, trees to 37 m |

**What the pictures show.** The Charyn hero picture is a blocky, smooth V-shaped valley about 300 m deep with one
side gully: the river canyon's course is right, and nothing of the towers is there.

**What is missing.**
- **Charyn.** The Valley of Castles is 20–80 m wide. At one sample every 22–31 m the model shows a smooth V-shaped
  valley with slopes up to 61°: no towers, no vertical walls, no overhangs. Everything that makes the place
  recognisable has to be added: sculpted walls, rock kits, and hand-made or scanned formations. The data give only
  the valley's course, its depth and the plateau.
- **Burabay.** The seed point's 2 × 2 km has only 65 m of relief: the signature rocks (Okzhetpes, Zhumbaktas) are
  small objects that 30 m data cannot show, and the seed point may not be the right centre. **The canopy map is nearly empty
  here** (3% of a pine-forest shore counted as trees, and the middle of the window is all zero: lake, or cloud in
  the source picture), so tree positions cannot safely come from it as the plan assumes: they need the land-cover
  map (forest class) and rules, and the map's cloud mask checked. To be settled
  before L6.
- **Ile-Alatau.** The 30 m model gives the basin and the ridges well at the Ring's scale (3–4 km of relief within
  20 km). **The 8 m High Mountain Asia model covers the lake** (its coverage box is 26–46° N, 67–103° E, and NASA's
  catalogue lists a tile for the point), but it needs a NASA Earthdata login, which is the owner's, and its page
  names no licence beyond "you must cite": ask NSIDC before shipping it. Not downloaded.
- **A fault found in my reader:** where a window crosses two elevation tiles, a line of zero heights appears at the
  seam (seen in the 20 km windows of Burabay and Medeu). To be fixed in L1 (`grgeo/rasters.py`) with a test.

**Recommendation.** Nature is a sculpting job on top of a coarse base, as the plan expects. Plan L6 around one site
first (Ile-Alatau: the data serve it best), and ask the customer early whether anyone can photograph Charyn and
Burabay, because the open data carry almost none of their look.
