# Spike: ground height under a city (L0)

**Question.** The 30 m elevation model includes roofs and tree tops. Does the plan's rule (keep samples at least 25 m
from any building, fill the rest, smooth over about 80 m) give usable ground on a flat city and on a slope?

**What was done.** `geo/l0/terrain_spike.py` on the 5 × 5 km around the proposed Cores of Kyzylorda (flat) and Almaty
(the city rises south towards the mountains; Kok-Tobe hill is in the window), on a 10 m working grid. Pictures:
`terrain/kyzylorda.png`, `terrain/almaty.png` (model | estimate | difference). Numbers: `terrain/stats.json`.

| | Kyzylorda | Almaty |
|---|---|---|
| Height range in the window | 123–143 m | 767–1,155 m |
| Samples at least 25 m from a building | 39% | 34% |
| Model minus estimated ground, on buildings: mean / 95th percentile | +0.6 m / +2.6 m | +1.5 m / +7.4 m |
| Plan's rule (80 m smoothing): error on open ground, 95th percentile | 0.9 m | **5.9 m** |
| Lighter smoothing (30 m): the same | 0.4 m | 1.4 m |
| Roughness left over 100 m, 30 m smoothing | 0.29 m (model: 0.63 m) | 1.66 m (model: 2.0 m) |
| Mean slope of the estimate, 30 m smoothing | 1.5% | 12% |

**What the numbers and pictures say.**
- **The roof bias is real but small in a low city** (0.6 m on average in Kyzylorda, up to 2.6 m), larger among
  Almaty's taller buildings (1.5 m, up to 7.4 m). The 25 m rule removes it: on open ground the estimate and the
  model agree on average to the centimetre.
- **One smoothing width does not fit both cities.** 80 m is right for Kyzylorda, where what remains of the model
  after the roofs is noise (the 30 m variant still leaves 1.5% random slope on a city that is flat). In Almaty 80 m
  planes off real relief: banks of the river valleys and the foot of the hill move by up to 6 m.
  **Recommendation:** make the width depend on the relief: 80 m where the ground changes by less than 2 m per 100 m,
  30 m elsewhere, blended; keep it a per-location setting in `locations.yaml`.
- **Filling from the nearest open sample leaves creases** (the cracked pattern in the middle picture). L1 must fill
  by interpolation (a weighted average of the open samples around), not by the nearest one. The plan's text does
  not say which; this fixes it.
- **The low-percentile fallback** reads 0.6 m low in Kyzylorda and 6.7 m low in Almaty: usable only on flat ground.
  On slopes the fallback must first remove the trend (fit a plane, take the percentile of what is left).
- Tree canopy was not masked in this spike (Kyzylorda has 5% canopy over 3 m; Almaty's street trees will matter).
  L1 adds it, as the plan says.

**Not measured.** There is no ground truth here: these are comparisons of the model with itself. The real check is
plan acceptance test 6 on the generated city (no floating or buried buildings, street slopes that look right), and a
few surveyed heights if the customer can give any.
