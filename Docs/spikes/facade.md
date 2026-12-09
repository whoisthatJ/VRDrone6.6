# Spike: façade kit (L0)

**Question.** Can a parametric Blender script make a believable Soviet panel block at three detail levels, with the
middle level drawn from a picture of the first (the "façade atlas" of `LOCATIONS_PLAN.md` §8)?

**What was done.** `Tools/Blender/facades/panel_spike.py`, run without Blender's window (Blender 3.3, 16 seconds for
both blocks):

| | 5-storey (`panel5`) | 9-storey (`panel9`) |
|---|---|---|
| Size | 76.8 × 11.6 × 15.2 m, 4 entrances | 99.0 × 12.6 × 26.4 m, 5 entrances |
| Near level: real geometry (window recesses, balconies or loggias, entrances with canopies, plinth, parapet, roof boxes) | 11,004 triangles | 12,572 triangles |
| Middle level: a plain box carrying a picture of the near level | 10 triangles, atlas 2457 × 1458 px (32 px a metre) | 10 triangles, atlas 3168 × 2532 px |
| Far level: a plain box in the wall colour | 10 triangles | 10 triangles |

Pictures: `facade/lods_panel5.jpg`, `lods_panel9.jpg` (the three levels side by side), `close_*.jpg` (near level),
`close_*_lod1.jpg` (middle level from the same place), `yard_*.jpg`, `atlas_*_preview.jpg`.

**What I see in the pictures.**
- The blocks read as panel housing: the grid of panels with dark seams, the staircase bays with smaller windows
  between floors, balconies partly glazed at random (5-storey) and recessed loggias with parapets (9-storey), lift
  boxes on the 9-storey roof.
- From 150 m the middle level cannot be told from the near one except by the missing balcony shadows.
- **Wrong or missing:** the atlas has a blue cast (it was lit by the sky colour only; it must be baked as plain colour
  plus corner shade); entrances are bare boxes; no ground-floor variety (shops, bars on windows); no drain pipes, gas
  pipe, air conditioners or satellite dishes; every panel has the same colour (real blocks have patched and repainted
  panels); the glass is one flat colour.
- **Not done:** the comparison with a reference photo. No photo with a recorded licence is in the project yet
  (plan §5.3). The proportions come from the usual dimensions of these series (2.8 m floors, 3.2 m bays), not from a
  measured building.

**Numbers that matter for the budget.** A near-level block is about 11–13 thousand triangles. At the plan's "full
detail out to 250 m" a dense housing area shows 30–60 such blocks at once: 0.4–0.8 million triangles, inside the
4 million budget for High. For Low and the school preset the near level needs a lighter variant (no window recess
geometry: about 3 thousand triangles) or a shorter distance.

**Recommendation.**
1. Keep the approach: one parametric module set per kit, the near level generated per building from the outline in
   Unity (not in Blender: buildings differ in length, floors and shape), and Blender used to bake the atlas of
   modules (one bay × one floor per module variant), not whole façades. A whole-façade atlas per building, as in this
   spike, would not scale: 2 MB per building.
2. The atlas of modules is then a texture array shared by all buildings of a kit, and the middle level is a wall
   quad per bay-run with repeating UVs.
3. Colour variation per panel and per building comes from vertex colours, not from more textures.
