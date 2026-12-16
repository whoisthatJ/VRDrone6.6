using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ushqyr.EditorTools.Geo
{
    /// <summary>The ground: the Core at 2 m, the Ring at 8 m, the far view at the far raster's own step. Coloured by the surface rasters.</summary>
    public sealed class TerrainLayer : ILayerGenerator
    {
        public const float CoreLift = 0.02f;      // the Core mesh lies this much over the data, so nothing coarser shows through
        public const float PondDepth = 0.5f;      // the ground inside a water outline lies at least this far under the water
        public const float ChunkSkirt = 1.5f;     // the wall under a Ring chunk's edge, where a neighbour of another step may not meet it
        public const float Sunk = 0.75f;          // a coarser zone lies this far under the finer zone that covers it
        public LocationLayers Layer => LocationLayers.Terrain;

        public void Generate(BuildContext ctx, LayerReport report)
        {
            var db = ctx.Db;
            var parent = new GameObject("Terrain").transform;
            parent.SetParent(ctx.Root, false);
            ulong hash = 1469598103934665603UL;

            int coarsened = 0, standIns = 0;
            var ponds = db.Waters.Where(w => w.Outer != null && w.Outer.Length >= 3).Select(w => (water: w, level: db.Y(w.Levels[0]), min: new Vector2(w.Outer.Min(p => p.x), w.Outer.Min(p => p.y)), max: new Vector2(w.Outer.Max(p => p.x), w.Outer.Max(p => p.y)))).ToArray();

            // The elevation data know nothing of a small pond: its bed would lie in the very plane of the water, or above it on a slope.
            // A coarse mesh would miss the shore by half a step, so there the hollow reaches that much further out.
            float Hollowed(float x, float z, float y, float at)
            {
                foreach (var (water, level, min, max) in ponds)
                {
                    float reach = at >= 4f ? at * 0.7f : 0f;
                    if (y <= level - PondDepth || x < min.x - reach || z < min.y - reach || x > max.x + reach || z > max.y + reach) continue;
                    bool In(Vector2 p) => GeoPolygon.Contains(water.Outer, p) && !(water.Holes ?? Array.Empty<Vector2[]>()).Any(hole => GeoPolygon.Contains(hole, p));
                    bool wet = In(new Vector2(x, z));
                    for (int k = 0; k < 8 && !wet && reach > 0f; k++) wet = In(new Vector2(x + Mathf.Cos(k * Mathf.PI / 4f) * reach, z + Mathf.Sin(k * Mathf.PI / 4f) * reach));
                    if (wet) y = level - PondDepth;
                }
                return y;
            }
            void Zone(string name, Geodatabase.HeightRaster h, Geodatabase.SurfaceRaster s, float zoneStep, Rect area, Rect? hole, float lift,
                      Geodatabase.HeightRaster finer = null, Rect finerRect = default, float tolerance = 0f, float farBeyond = 0f)
            {
                float step = zoneStep;
                if (h == null) return;
                Material material = s != null ? GeoCityLook.Terrain(GeoGround.From(db, s, ClassColour), name) : GeoPalette.Material();
                if (s != null && name != "Far") ctx.GroundLooks.Add((s, material));
                Vector2 flat = GeoPalette.Uv("ground");
                float chunk = Mathf.Max(ctx.Options.ChunkSize, step * 50f);
                for (float z0 = area.yMin; z0 < area.yMax - 0.01f; z0 += chunk)
                    for (float x0 = area.xMin; x0 < area.xMax - 0.01f; x0 += chunk)
                    {
                        float x1 = Mathf.Min(x0 + chunk, area.xMax), z1 = Mathf.Min(z0 + chunk, area.yMax);
                        if (hole.HasValue && x0 >= hole.Value.xMin && x1 <= hole.Value.xMax && z0 >= hole.Value.yMin && z1 <= hole.Value.yMax) continue;
                        // On a slope the zone as a whole keeps its fine step; a chunk of it that is even ground still gets a coarser
                        // one. Not beside the finer zone, whose edge the zone's own step is cut to.
                        step = zoneStep;
                        var own = new Rect(x0, z0, x1 - x0, z1 - z0);
                        bool free = tolerance > 0f && !(finer != null && own.xMax > finerRect.xMin - chunk && own.xMin < finerRect.xMax + chunk && own.yMax > finerRect.yMin - chunk && own.yMin < finerRect.yMax + chunk);
                        if (free) step = StepFor(h, own, zoneStep, tolerance, ctx.Options.Coarsen, 4f);
                        if (step > zoneStep) coarsened++;

                        // The chunk's mesh at a step. Inner points may be sunk (a far stand-in must never rise over what stands on the ground).
                        GeoMeshBuilder Lattice(float at, float sink)
                        {
                            int nx = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / at)), nz = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / at));
                            var b = new GeoMeshBuilder();
                            for (int j = 0; j <= nz; j++)
                                for (int i = 0; i <= nx; i++)
                                {
                                    float x = Mathf.Lerp(x0, x1, i / (float)nx), z = Mathf.Lerp(z0, z1, j / (float)nz);
                                    Vector2 uv = s != null ? new Vector2((x - s.West) / (s.Width * s.Step), (z - s.South) / (s.Height * s.Step)) : flat;
                                    // under a finer zone this mesh follows that zone's own heights, sunk out of sight
                                    bool under = finer != null && x > finerRect.xMin && x < finerRect.xMax && z > finerRect.yMin && z < finerRect.yMax;
                                    float y = under ? db.Y(finer.Sample(x, z)) - Sunk : db.Y(h.Sample(x, z)) + lift;
                                    if (!under && name != "Far") y = Hollowed(x, z, y, at);
                                    if (i > 0 && i < nx && j > 0 && j < nz) y -= sink;
                                    b.Vertex(new Vector3(x, y, z), Vector3.up, uv);
                                }
                            for (int j = 0; j < nz; j++)
                                for (int i = 0; i < nx; i++)
                                {
                                    float cx = Mathf.Lerp(x0, x1, (i + 0.5f) / nx), cz = Mathf.Lerp(z0, z1, (j + 0.5f) / nz);
                                    if (hole.HasValue && hole.Value.Contains(new Vector2(cx, cz))) continue;
                                    int a = j * (nx + 1) + i, c = a + nx + 1;
                                    b.Triangles.Add(a); b.Triangles.Add(c); b.Triangles.Add(a + 1);
                                    b.Triangles.Add(a + 1); b.Triangles.Add(c); b.Triangles.Add(c + 1);
                                }
                            if (b.IsEmpty || (tolerance <= 0f && farBeyond <= 0f)) return b;
                            // chunks of different steps meet at edges that do not match point for point: a short wall under each edge closes the slits
                            void Hang(int a, int c)
                            {
                                Vector3 pa = b.Vertices[a], pc = b.Vertices[c];
                                // its own corners, so that the ground's shading at the edge is not bent by the wall
                                int ta = b.Vertex(pa, Vector3.up, b.Uvs[a]), tc = b.Vertex(pc, Vector3.up, b.Uvs[c]);
                                int v = b.Vertex(pa + Vector3.down * (ChunkSkirt + sink), Vector3.up, b.Uvs[a]), w = b.Vertex(pc + Vector3.down * (ChunkSkirt + sink), Vector3.up, b.Uvs[c]);
                                b.Triangles.Add(ta); b.Triangles.Add(tc); b.Triangles.Add(v);
                                b.Triangles.Add(tc); b.Triangles.Add(w); b.Triangles.Add(v);
                            }
                            // each wall faces out of its chunk
                            for (int i = 0; i < nx; i++) { Hang(i, i + 1); Hang(nz * (nx + 1) + i + 1, nz * (nx + 1) + i); }
                            for (int j = 0; j < nz; j++) { Hang((j + 1) * (nx + 1), j * (nx + 1)); Hang(j * (nx + 1) + nx, (j + 1) * (nx + 1) + nx); }
                            return b;
                        }

                        var near = Lattice(step, 0f);
                        if (near.IsEmpty) continue;
                        string chunkName = $"Terrain_{name}_{Mathf.RoundToInt(x0)}_{Mathf.RoundToInt(z0)}";
                        var go = BuildContext.AddObject(parent, chunkName, near, material, ctx.Options.Colliders);
                        BuildContext.NoShadow(go);
                        GeoMeshBuilder.SmoothNormals(go.GetComponent<MeshFilter>().sharedMesh);
                        report.Objects++;
                        report.Triangles += near.TriangleCount;
                        unchecked { hash = (hash ^ near.Hash()) * 1099511628211UL; }

                        // A chunk on a slope keeps the fine step where it is flown over, and from afar is drawn four times
                        // coarser, lowered by as much as that mesh would otherwise rise over the data.
                        float wide = zoneStep * 4f;
                        if ((free || tolerance <= 0f) && step == zoneStep && farBeyond > 0f && own.width >= wide * 4f && own.height >= wide * 4f)
                        {
                            int fx = Mathf.Max(1, Mathf.RoundToInt(own.width / wide)), fz = Mathf.Max(1, Mathf.RoundToInt(own.height / wide));
                            float cw = own.width / fx, cd = own.height / fz, over = 0f;
                            for (float z = z0 + zoneStep; z < z1; z += zoneStep)
                                for (float x = x0 + zoneStep; x < x1; x += zoneStep)
                                {
                                    int i = Mathf.Min(fx - 1, Mathf.FloorToInt((x - x0) / cw)), j = Mathf.Min(fz - 1, Mathf.FloorToInt((z - z0) / cd));
                                    float u = (x - x0) / cw - i, v = (z - z0) / cd - j;
                                    float coarse = Mathf.Lerp(Mathf.Lerp(h.Sample(x0 + i * cw, z0 + j * cd), h.Sample(x0 + (i + 1) * cw, z0 + j * cd), u),
                                                              Mathf.Lerp(h.Sample(x0 + i * cw, z0 + (j + 1) * cd), h.Sample(x0 + (i + 1) * cw, z0 + (j + 1) * cd), u), v);
                                    over = Mathf.Max(over, coarse - h.Sample(x, z));
                                }
                            // only the inner points sink, so on broken ground a deep sink would show every chunk as a tray with a rim;
                            // a natural place has next to nothing standing on it that such ground could cover
                            float sunk = over * 1.15f + 0.1f;
                            if (db.Kind == "nature") sunk = Mathf.Min(sunk, 0.4f);
                            var far = Lattice(wide, sunk);
                            var stand = BuildContext.AddObject(go.transform, chunkName + "_far", far, material, false);
                            BuildContext.NoShadow(stand);
                            GeoMeshBuilder.SmoothNormals(stand.GetComponent<MeshFilter>().sharedMesh);
                            BuildContext.SwapBeyond(go, stand, farBeyond);
                            report.Objects++;
                            report.Triangles += far.TriangleCount;
                            unchecked { hash = (hash ^ far.Hash()) * 1099511628211UL; }
                            standIns++;
                        }
                    }
            }

            // A wall hanging from the edge of a zone, so that the step down to the coarser zone under it is never a slit.
            void Skirt(string name, Geodatabase.HeightRaster h, Rect area, float step, float lift)
            {
                var b = new GeoMeshBuilder();
                Vector2 uv = GeoPalette.Uv("ground");
                var corners = new[] { new Vector2(area.xMin, area.yMin), new Vector2(area.xMin, area.yMax), new Vector2(area.xMax, area.yMax), new Vector2(area.xMax, area.yMin) };
                for (int side = 0; side < 4; side++)
                {
                    Vector2 from = corners[side], to = corners[(side + 1) % 4];
                    int n = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(from, to) / step));
                    for (int i = 0; i < n; i++)
                    {
                        Vector2 p = Vector2.Lerp(from, to, i / (float)n), q = Vector2.Lerp(from, to, (i + 1) / (float)n);
                        var pt = new Vector3(p.x, db.Y(h.Sample(p.x, p.y)) + lift, p.y);
                        var qt = new Vector3(q.x, db.Y(h.Sample(q.x, q.y)) + lift, q.y);
                        b.Quad(pt + Vector3.down * (Sunk * 2f), pt, qt, qt + Vector3.down * (Sunk * 2f), uv);
                    }
                }
                BuildContext.NoShadow(BuildContext.AddObject(parent, $"Terrain_{name}_Skirt", b, GeoPalette.Material(), false));
                report.Objects++;
                report.Triangles += b.TriangleCount;
                unchecked { hash = (hash ^ b.Hash()) * 1099511628211UL; }
            }

            var core = db.HeightCore;
            var coreRect = new Rect(core.West, core.South, core.Width * core.Step, core.Height * core.Step);
            float limit = ctx.Limit;
            var ringRect = new Rect(-limit, -limit, 2 * limit, 2 * limit);
            bool coreFits = ringRect.Contains(coreRect.min) && ringRect.Contains(coreRect.max);
            var coreArea = coreFits ? coreRect : Intersect(coreRect, ringRect);
            float coreStep = StepFor(core, coreArea, ctx.Options.CoreStep, ctx.Options.CoreError, ctx.Options.Coarsen);
            Zone("Core", core, db.SurfaceCore, coreStep, coreArea, null, CoreLift, null, default, 0f, coreStep < 4f ? ctx.Options.CoreFarBeyond : 0f);
            int coreStandIns = standIns;
            standIns = 0;
            if (coreStandIns > 0) ctx.Report.Notes.Add($"ground mesh: {coreStandIns} chunks of the Core are drawn every {coreStep * 4f:0.#} m from beyond {ctx.Options.CoreFarBeyond:0} m");
            Skirt("Core", core, coreArea, coreStep, CoreLift);
            ctx.Report.Notes.Add($"ground mesh: Core every {coreStep:0.#} m");
            // the Ring leaves out the cells that lie wholly under the Core mesh
            float rs = db.HeightRing != null ? StepFor(db.HeightRing, ringRect, ctx.Options.RingStep, ctx.Options.RingError, ctx.Options.Coarsen) : ctx.Options.RingStep;
            if (db.HeightRing != null) ctx.Report.Notes.Add($"ground mesh: Ring every {rs:0.#} m");
            var inner = new Rect(coreRect.xMin + rs, coreRect.yMin + rs, coreRect.width - 2 * rs, coreRect.height - 2 * rs);
            if (db.HeightRing != null && limit > Mathf.Max(coreRect.xMax, coreRect.yMax))
            {
                Zone("Ring", db.HeightRing, db.SurfaceRing, rs, ringRect, inner.width > 0 && inner.height > 0 ? inner : null, 0f, core, coreArea, ctx.Options.RingError, ctx.Options.RingFarBeyond);
                if (coarsened > 0) ctx.Report.Notes.Add($"ground mesh: {coarsened} even chunks of the Ring are coarser");
                if (standIns > 0) ctx.Report.Notes.Add($"ground mesh: {standIns} chunks of the Ring are drawn every {rs * 4f:0.#} m from beyond {ctx.Options.RingFarBeyond:0} m");
                Skirt("Ring", db.HeightRing, ringRect, rs, 0f);
            }
            if (ctx.Options.FarZone && db.HeightFar != null && ctx.Options.RingLimit <= 0)
            {
                var f = db.HeightFar;
                float half = f.Width * f.Step / 2f;
                // mountains are the view of a natural place: their skyline gets twice the points and the colours of rock and snow
                float farStep = f.Step * (db.SurfaceFar != null ? 2f : 4f);
                Zone("Far", f, db.SurfaceFar, farStep, new Rect(-half, -half, 2 * half, 2 * half), new Rect(-limit + f.Step * 4f, -limit + f.Step * 4f, 2 * limit - f.Step * 8f, 2 * limit - f.Step * 8f), 0f,
                     db.HeightRing, ringRect);
            }
            report.Features = report.Objects;
            report.MeshHash = hash.ToString("x16");
        }

        /// <summary>
        /// The mesh step for a zone: the wanted step, doubled (at most <paramref name="doublings"/> times) while a mesh
        /// that coarse still lies within <paramref name="tolerance"/> metres of the data at 97% of places.
        /// </summary>
        public static float StepFor(Geodatabase.HeightRaster h, Rect area, float step, float tolerance, int doublings, float least = 8f)
        {
            for (int d = 0; d < doublings; d++)
            {
                float coarse = step * 2f;
                if (area.width < coarse * least || area.height < coarse * least) break;
                // a regular lattice of cell middles, where a coarser mesh is furthest from the data
                int nx = Mathf.Min(96, Mathf.FloorToInt(area.width / coarse)), nz = Mathf.Min(96, Mathf.FloorToInt(area.height / coarse));
                int bad = 0, all = 0;
                for (int j = 0; j < nz; j++)
                    for (int i = 0; i < nx; i++)
                    {
                        float x0 = area.xMin + Mathf.Floor(i * (area.width / coarse) / nx) * coarse, z0 = area.yMin + Mathf.Floor(j * (area.height / coarse) / nz) * coarse;
                        float mid = h.Sample(x0 + step, z0 + step);
                        float flat = 0.25f * (h.Sample(x0, z0) + h.Sample(x0 + coarse, z0) + h.Sample(x0, z0 + coarse) + h.Sample(x0 + coarse, z0 + coarse));
                        all++;
                        if (Mathf.Abs(mid - flat) > tolerance) bad++;
                    }
                if (all == 0 || bad > all * 0.03f) break;
                step = coarse;
            }
            return step;
        }

        private static Rect Intersect(Rect a, Rect b)
        {
            float x0 = Mathf.Max(a.xMin, b.xMin), z0 = Mathf.Max(a.yMin, b.yMin), x1 = Mathf.Min(a.xMax, b.xMax), z1 = Mathf.Min(a.yMax, b.yMax);
            return new Rect(x0, z0, Mathf.Max(0, x1 - x0), Mathf.Max(0, z1 - z0));
        }

        /// <summary>Scree is ground only: it has no swatch in the palette that the meshes share.</summary>
        internal static Color32 ClassColour(string entry) => entry == "scree" ? new Color32(142, 139, 133, 255) : entry == "cliff" ? GeoPalette.Colour("rock_granite") : GeoPalette.Colour(entry);
    }

    /// <summary>Water bodies at their levels: outlines as flat sheets, rivers as ribbons that follow the levels downstream.</summary>
    public sealed class WaterLayer : ILayerGenerator
    {
        public LocationLayers Layer => LocationLayers.Water;

        public void Generate(BuildContext ctx, LayerReport report)
        {
            var db = ctx.Db;
            Vector2 uv = GeoPalette.Uv(db.LookOf("water"));
            foreach (var w in db.Waters)
            {
                if (w.Outer != null)
                {
                    if (w.Outer.Length < 3 || !w.Outer.Any(c => ctx.InReach(c.x, c.y))) continue;
                    var b = ctx.Chunk(w.Outer[0].x, w.Outer[0].y);
                    float y = db.Y(w.Levels[0]);
                    var tris = GeoPolygon.Triangulate(w.Outer, w.Holes, out var pts);
                    for (int i = 0; i < tris.Count; i += 3)
                        b.Triangle(At(pts[tris[i]], y), At(pts[tris[i + 2]], y), At(pts[tris[i + 1]], y), uv);
                    if (w.Kind == "sea") Offing(b, w.Outer, y, uv);
                    report.Features++;
                }
                else if (w.Path != null && w.Path.Length >= 2 && w.Width > 0.5f && w.Path.Any(c => ctx.InReach(c.x, c.y)))
                {
                    var centre = new Vector3[w.Path.Length];
                    for (int i = 0; i < centre.Length; i++) centre[i] = new Vector3(w.Path[i].x, db.Y(w.Levels[Mathf.Min(i, w.Levels.Length - 1)]), w.Path[i].y);
                    StreetLayer.Ribbon(ctx.Chunk(w.Path[0].x, w.Path[0].y), centre, w.Width, 0f, uv);
                    report.Features++;
                }
            }
            ctx.Flush("Water", report, GeoPalette.Material(), false, 0f, false);
        }

        public const float OffingScale = 6f;

        /// <summary>
        /// The open sea beyond the far view: every stretch of a sea's outline that lies on the edge of the data is
        /// drawn on outwards, away from the origin, so that the water meets the sky and not the end of the map.
        /// </summary>
        public static void Offing(GeoMeshBuilder b, Vector2[] outer, float y, Vector2 uv)
        {
            float limit = 0f;
            foreach (var p in outer) limit = Mathf.Max(limit, Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)));
            // 1 to 4: on which side of the square of the data a point lies (0 = on none)
            int Side(float v, int low) => v < -limit + 60f ? low : v > limit - 60f ? low + 1 : 0;
            for (int i = 0; i < outer.Length; i++)
            {
                Vector2 p = outer[i], q = outer[(i + 1) % outer.Length];
                bool same = (Side(p.x, 1) != 0 && Side(p.x, 1) == Side(q.x, 1)) || (Side(p.y, 3) != 0 && Side(p.y, 3) == Side(q.y, 3));
                if (!same) continue;
                Vector3 a = At(p, y), c = At(q, y), a1 = At(p * OffingScale, y), c1 = At(q * OffingScale, y);
                // whichever way the outline runs, the sheet faces up
                if (Vector3.Cross(c - a, a1 - a).y > 0f) b.Quad(a, c, c1, a1, uv); else b.Quad(a, a1, c1, c, uv);
            }
        }

        private static Vector3 At(Vector2 p, float y) => new(p.x, y, p.y);
    }

    /// <summary>
    /// Streets as ribbons along the mapped centre-lines, at the mapped or derived width. Ground-level streets lie just
    /// over the ground, which the pipeline has already cut flat under them; a bridge is a slab at its own height.
    /// </summary>
    public sealed class StreetLayer : ILayerGenerator
    {
        public const float Lift = 0.06f;          // over the ground mesh, so the two never share a plane
        public const float RingLift = 0.25f;      // the same outside the Core, where the ground mesh is four times coarser
        public const float Slab = 0.5f;           // thickness of a bridge deck
        public const float Parapet = 1.0f;
        public const float BatterReach = 3f;      // a side slope ends this far out from the street's edge
        public const float BatterFrom = 0.3f;     // and exists where the ground there is this much lower than the street
        public LocationLayers Layer => LocationLayers.Streets;

        /// <summary>How far a ground-level street lies over the data at a place: a little in the Core, more over the Ring's coarse ground.</summary>
        public static float LiftAt(Geodatabase db, float x, float z)
        {
            var c = db.HeightCore;
            float outside = Mathf.Max(Mathf.Max(c.West - x, x - (c.West + c.Width * c.Step)), Mathf.Max(c.South - z, z - (c.South + c.Height * c.Step)));
            return Mathf.Lerp(Lift, RingLift, Mathf.Clamp01((outside + 10f) / 10f));
        }

        public static bool IsWalk(string cls) => cls == "footway" || cls == "path" || cls == "steps" || cls == "cycleway";

        public void Generate(BuildContext ctx, LayerReport report)
        {
            Vector2 road = GeoPalette.Uv("carriageway"), walk = GeoPalette.Uv("footway"), paved = GeoPalette.Uv("paved"), concrete = GeoPalette.Uv("concrete");
            string onGround = "0";
            var banks = new List<(Vector3 a, Vector3 b, Vector3 c, Vector3 d)>();
            foreach (bool bridges in new[] { false, true })
            {
            foreach (var r in ctx.Db.Roads.OrderBy(r => r.Id, StringComparer.Ordinal))
            {
                if (r.Centre.Length < 2 || !r.Centre.Any(c => ctx.InReach(c.x, c.z))) continue;   // a street that only passes through still counts
                if (r.Tunnel) continue;                                  // counted in the report's notes
                if (!bridges) { ctx.StreetIds.Add(r.Id); report.Features++; }
                if (r.Level > 0 != bridges) continue;
                var b = ctx.Chunk(r.Centre[0].x, r.Centre[0].z);
                var centre = new Vector3[r.Centre.Length];
                for (int i = 0; i < centre.Length; i++)
                    centre[i] = new Vector3(r.Centre[i].x, ctx.Db.Y(r.Centre[i].y) + (r.Level > 0 ? 0f : LiftAt(ctx.Db, r.Centre[i].x, r.Centre[i].z)), r.Centre[i].z);
                // a run of points in one line says no more than its two ends; a bridge keeps every point of its deck
                if (r.Level <= 0) centre = Straighten(centre, 0.5f * LiftAt(ctx.Db, centre[0].x, centre[0].z));
                Vector2 uv = IsWalk(r.Class) ? walk : r.Class == "pedestrian" ? paved : road;
                if (r.Level > 0)
                {
                    Ribbon(b, centre, r.Width, 0f, uv);
                    Deck(b, centre, r.Width + 0.6f, concrete);
                }
                else
                {
                    Ribbon(b, centre, r.Width, 0f, uv);
                    Batter(ctx, banks, centre, r.Width);
                }
            }
            // a street lying on the ground throws no shadow; a bridge does
            if (bridges)
            {
                // under "Streets", so that whatever looks the streets up by that name finds the bridges with them
                Transform root = ctx.Root;
                ctx.Root = root.Find("Streets");
                ctx.Flush("Bridges", report, GeoPalette.Material(), ctx.Options.Colliders);
                ctx.Root = root;
            }
            else { ctx.Flush("Streets", report, GeoPalette.Material(), ctx.Options.Colliders, 0f, false); onGround = report.MeshHash; onGround = Banks(ctx, report, banks, onGround); }
            }
            string streets = (Convert.ToUInt64(onGround, 16) ^ (Convert.ToUInt64(report.MeshHash, 16) * 131UL)).ToString("x16");
            Detail(ctx, report);
            ctx.Flush("StreetDetail", report, GeoPalette.Material(), false, DetailSeenTo, false);
            report.MeshHash = (Convert.ToUInt64(streets, 16) ^ (Convert.ToUInt64(report.MeshHash, 16) * 31UL)).ToString("x16");
        }

        public const float DetailSeenTo = 350f;   // kerbs and markings are not drawn from further away
        public const float KerbHeight = 0.15f, SidewalkWidth = 2f, MarkWidth = 0.15f, MarkLift = 0.03f;
        private static readonly HashSet<string> Marked = new() { "trunk", "primary", "secondary", "tertiary" };

        public static bool HasSidewalk(string value, bool left) => value == "look" || value == "both" || value == "yes" || value == (left ? "left" : "right");

        /// <summary>
        /// Over the Core only: raised sidewalks with a kerb beside the streets that have them, and a broken centre-line
        /// on main streets. A sidewalk stops where another street's carriageway begins, so it never lies across a side street.
        /// </summary>
        private static void Detail(BuildContext ctx, LayerReport report)
        {
            var db = ctx.Db;
            Vector2 walk = GeoPalette.Uv("sidewalk"), kerb = GeoPalette.Uv("concrete"), mark = GeoPalette.Uv("marking");
            var roads = db.Roads.Where(r => r.Level == 0 && !r.Tunnel && !IsWalk(r.Class) && r.Class != "pedestrian" && r.Centre.Length >= 2
                                            && r.Centre.Any(c => ctx.InReach(c.x, c.z) && ctx.OverCore(c.x, c.z)))
                          .OrderBy(r => r.Id, StringComparer.Ordinal).ToList();
            var index = new CarriagewayIndex(25f);
            foreach (var r in db.Roads)
                if (r.Level == 0 && !r.Tunnel && !IsWalk(r.Class)) index.Add(r);
            Vector3 up = Vector3.up * KerbHeight, under = Vector3.down * 0.3f;
            foreach (var r in roads)
            {
                var mesh = ctx.Chunk(r.Centre[0].x, r.Centre[0].z);
                var centre = new Vector3[r.Centre.Length];
                for (int i = 0; i < centre.Length; i++)
                    centre[i] = new Vector3(r.Centre[i].x, db.Y(r.Centre[i].y) + LiftAt(db, r.Centre[i].x, r.Centre[i].z), r.Centre[i].z);
                bool Here(int i) => ctx.OverCore(centre[i].x, centre[i].z) && ctx.OverCore(centre[i + 1].x, centre[i + 1].z);

                if (Marked.Contains(r.Class) && r.Width >= 6f)
                {
                    Edges(centre, MarkWidth, out var ml, out var mr);
                    Vector3 lift = Vector3.up * MarkLift;
                    for (int i = 0; i < centre.Length - 1; i += 3)                       // one stretch in three: a broken line
                        if (Here(i) && !index.Covered((centre[i] + centre[i + 1]) * 0.5f, r, 0.5f))
                            mesh.Quad(ml[i] + lift, ml[i + 1] + lift, mr[i + 1] + lift, mr[i] + lift, mark);
                }

                bool leftWalk = HasSidewalk(r.Sidewalk, true), rightWalk = HasSidewalk(r.Sidewalk, false);
                if (!leftWalk && !rightWalk) continue;
                Edges(centre, r.Width, out var inL, out var inR);
                Edges(centre, r.Width + 2f * SidewalkWidth, out var outL, out var outR);
                for (int i = 0; i < centre.Length - 1; i++)
                {
                    if (!Here(i)) continue;
                    if (leftWalk && Free(index, r, inL[i], inL[i + 1], outL[i], outL[i + 1]))
                    {
                        mesh.Quad(outL[i] + up, outL[i + 1] + up, inL[i + 1] + up, inL[i] + up, walk);                      // the top
                        mesh.Quad(inL[i] + up, inL[i + 1] + up, inL[i + 1] + under, inL[i] + under, kerb);                  // the kerb, facing the street
                        mesh.Quad(outL[i] + under, outL[i + 1] + under, outL[i + 1] + up, outL[i] + up, kerb);              // the back
                    }
                    if (rightWalk && Free(index, r, inR[i], inR[i + 1], outR[i], outR[i + 1]))
                    {
                        mesh.Quad(inR[i] + up, inR[i + 1] + up, outR[i + 1] + up, outR[i] + up, walk);
                        mesh.Quad(inR[i] + under, inR[i + 1] + under, inR[i + 1] + up, inR[i] + up, kerb);
                        mesh.Quad(outR[i] + up, outR[i + 1] + up, outR[i + 1] + under, outR[i] + under, kerb);
                    }
                }
            }
        }

        /// <summary>Whether a stretch of sidewalk is clear of every other street's carriageway: nine places across it are looked at.</summary>
        private static bool Free(CarriagewayIndex index, Geodatabase.Road self, Vector3 in0, Vector3 in1, Vector3 out0, Vector3 out1)
        {
            foreach (float along in new[] { 0.1f, 0.5f, 0.9f })
                foreach (float across in new[] { 0f, 0.5f, 1f })
                    if (index.Covered(Vector3.Lerp(Vector3.Lerp(in0, in1, along), Vector3.Lerp(out0, out1, along), across), self, 0.3f)) return false;
            return true;
        }

        /// <summary>The carriageways of ground-level streets in a grid, for "does another street's carriageway cover this place".</summary>
        public sealed class CarriagewayIndex
        {
            private readonly Dictionary<(int, int), List<(Vector2 a, Vector2 b, float half, Geodatabase.Road road)>> cells = new();
            private readonly float size;

            public CarriagewayIndex(float cell) { size = cell; }

            public void Add(Geodatabase.Road r)
            {
                float half = r.Width * 0.5f;
                for (int i = 0; i < r.Centre.Length - 1; i++)
                {
                    Vector2 a = new(r.Centre[i].x, r.Centre[i].z), b = new(r.Centre[i + 1].x, r.Centre[i + 1].z);
                    int x0 = Mathf.FloorToInt((Mathf.Min(a.x, b.x) - half - 1f) / size), x1 = Mathf.FloorToInt((Mathf.Max(a.x, b.x) + half + 1f) / size);
                    int z0 = Mathf.FloorToInt((Mathf.Min(a.y, b.y) - half - 1f) / size), z1 = Mathf.FloorToInt((Mathf.Max(a.y, b.y) + half + 1f) / size);
                    for (int x = x0; x <= x1; x++)
                        for (int z = z0; z <= z1; z++)
                        {
                            if (!cells.TryGetValue((x, z), out var list)) cells[(x, z)] = list = new();
                            list.Add((a, b, half, r));
                        }
                }
            }

            /// <summary>Whether a place lies on the carriageway of a street other than <paramref name="self"/>, or within <paramref name="margin"/> of it.</summary>
            public bool Covered(Vector3 p, Geodatabase.Road self, float margin)
            {
                if (!cells.TryGetValue((Mathf.FloorToInt(p.x / size), Mathf.FloorToInt(p.z / size)), out var list)) return false;
                var q = new Vector2(p.x, p.z);
                foreach (var (a, b, half, road) in list)
                    if (road != self && GeoPolygon.DistanceToSegment(q, a, b) < half + margin) return true;
                return false;
            }
        }

        /// <summary>The two edges of a ribbon around a centre-line; corners are mitred, never more than twice the half-width out.</summary>
        public static void Edges(Vector3[] centre, float width, out Vector3[] left, out Vector3[] right)
        {
            int n = centre.Length;
            left = new Vector3[n];
            right = new Vector3[n];
            float half = width * 0.5f;
            for (int i = 0; i < n; i++)
            {
                Vector2 before = i > 0 ? Dir(centre[i - 1], centre[i]) : Vector2.zero, after = i < n - 1 ? Dir(centre[i], centre[i + 1]) : Vector2.zero;
                if (before == Vector2.zero) before = after;
                if (after == Vector2.zero) after = before;
                Vector2 tangent = (before + after).normalized;
                if (tangent == Vector2.zero) tangent = after;
                var normal = new Vector2(-tangent.y, tangent.x);          // to the left of the direction of travel
                float cos = Mathf.Max(0.5f, Vector2.Dot(normal, new Vector2(-after.y, after.x)));
                Vector2 off = normal * (half / cos);
                left[i] = new Vector3(centre[i].x + off.x, centre[i].y, centre[i].z + off.y);
                right[i] = new Vector3(centre[i].x - off.x, centre[i].y, centre[i].z - off.y);
            }
        }

        private static Vector2 Dir(Vector3 a, Vector3 b)
        {
            var d = new Vector2(b.x - a.x, b.z - a.z);
            return d.sqrMagnitude < 1e-8f ? Vector2.zero : d.normalized;
        }

        /// <summary>
        /// The line without the points that lie within <paramref name="tolerance"/> metres of the straight between
        /// their kept neighbours (in all three directions). The ends stay, and no stretch grows longer than 24 m, so that the side slopes still find the dips beside it.
        /// </summary>
        public static Vector3[] Straighten(Vector3[] line, float tolerance)
        {
            if (line.Length < 3) return line;
            var keep = new bool[line.Length];
            keep[0] = keep[line.Length - 1] = true;
            var todo = new Stack<(int, int)>();
            todo.Push((0, line.Length - 1));
            while (todo.Count > 0)
            {
                var (a, c) = todo.Pop();
                if (c - a < 2) continue;
                Vector3 along = line[c] - line[a];
                float length = along.magnitude, worst = -1f;
                int at = -1;
                for (int i = a + 1; i < c; i++)
                {
                    float off = length < 1e-4f ? Vector3.Distance(line[i], line[a]) : Vector3.Cross(along, line[i] - line[a]).magnitude / length;
                    if (off > worst) { worst = off; at = i; }
                }
                if (worst <= tolerance && length <= 24f) continue;
                if (worst <= tolerance) at = (a + c) / 2;
                keep[at] = true;
                todo.Push((a, at));
                todo.Push((at, c));
            }
            return line.Where((_, i) => keep[i]).ToArray();
        }

        public static void Ribbon(GeoMeshBuilder b, Vector3[] centre, float width, float lift, Vector2 uv)
        {
            Edges(centre, width, out var left, out var right);
            Vector3 up = Vector3.up * lift;
            for (int i = 0; i < centre.Length - 1; i++)
                b.Quad(left[i] + up, left[i + 1] + up, right[i + 1] + up, right[i] + up, uv);
        }

        /// <summary>
        /// Side slopes where a street stands over the ground beside it (an embankment): the ground mesh is coarser than
        /// a street is wide, so without them the street's edge would hang in the air.
        /// </summary>
        private static void Batter(BuildContext ctx, List<(Vector3, Vector3, Vector3, Vector3)> banks, Vector3[] centre, float width)
        {
            Edges(centre, width, out var left, out var right);
            int n = centre.Length;
            var outL = new Vector3[n];
            var outR = new Vector3[n];
            var need = new bool[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 side = left[i] - centre[i];
                side.y = 0;
                side = side.normalized * BatterReach;
                outL[i] = Foot(ctx, left[i] + side, centre[i].y, ref need[i]);
                outR[i] = Foot(ctx, right[i] - side, centre[i].y, ref need[i]);
            }
            for (int i = 0; i < n - 1; i++)
            {
                if (!need[i] && !need[i + 1]) continue;
                banks.Add((outL[i], outL[i + 1], left[i + 1], left[i]));
                banks.Add((right[i], right[i + 1], outR[i + 1], outR[i]));
            }
        }

        /// <summary>
        /// The side slopes as meshes. They are drawn with the ground's own material, from the same maps: where a slope
        /// runs into the ground mesh the two look alike, so the jagged line in which their triangles cross is not seen.
        /// </summary>
        private static string Banks(BuildContext ctx, LayerReport report, List<(Vector3 a, Vector3 b, Vector3 c, Vector3 d)> banks, string hash)
        {
            Transform root = ctx.Root;
            ctx.Root = root.Find("Streets");
            if (ctx.GroundLooks.Count == 0)                      // the streets are being built without the terrain
                foreach (var (s, zone) in new[] { (ctx.Db.SurfaceCore, "Core"), (ctx.Db.SurfaceRing, "Ring") })
                    if (s != null) ctx.GroundLooks.Add((s, GeoCityLook.Terrain(GeoGround.From(ctx.Db, s, TerrainLayer.ClassColour), zone)));
            int zones = Mathf.Max(1, ctx.GroundLooks.Count);
            float piece = ctx.Options.ChunkSize * 10f;           // thin strips, few triangles: large pieces, so that they cost few objects
            bool Covers(int zone, Vector3 p)
            {
                if (ctx.GroundLooks.Count == 0) return true;
                var s = ctx.GroundLooks[zone].surface;
                return p.x >= s.West && p.z >= s.South && p.x <= s.West + s.Width * s.Step && p.z <= s.South + s.Height * s.Step;
            }
            for (int zone = 0; zone < zones; zone++)
            {
                bool any = false;
                foreach (var (a, b, c, d) in banks)
                {
                    Vector3 middle = (a + b + c + d) / 4f;
                    int mine = 0;
                    while (mine < zones - 1 && !Covers(mine, middle)) mine++;       // beyond every map: the widest one, at its edge
                    if (mine != zone) continue;
                    any = true;
                    var mesh = ctx.Chunk((Mathf.Floor(middle.x / piece) + 0.05f) * piece, (Mathf.Floor(middle.z / piece) + 0.05f) * piece);
                    if (ctx.GroundLooks.Count == 0) { mesh.Quad(a, b, c, d, GeoPalette.Uv("ground")); continue; }
                    var s = ctx.GroundLooks[zone].surface;
                    Vector2 Uv(Vector3 p) => new(Mathf.Clamp01((p.x - s.West) / (s.Width * s.Step)), Mathf.Clamp01((p.z - s.South) / (s.Height * s.Step)));
                    // lit mostly like the level ground it runs into
                    Vector3 face = Vector3.Cross(b - a, c - a).normalized, up = (Vector3.up * 2f + face).normalized;
                    int i = mesh.Vertex(a, Vector3.up, Uv(a));
                    mesh.Vertex(b, Vector3.up, Uv(b)); mesh.Vertex(c, up, Uv(c)); mesh.Vertex(d, up, Uv(d));
                    mesh.Triangles.Add(i); mesh.Triangles.Add(i + 1); mesh.Triangles.Add(i + 2);
                    mesh.Triangles.Add(i); mesh.Triangles.Add(i + 2); mesh.Triangles.Add(i + 3);
                }
                if (!any) continue;
                ctx.Flush(zones == 1 ? "Banks" : "Banks" + zone, report, ctx.GroundLooks.Count == 0 ? GeoPalette.Material() : ctx.GroundLooks[zone].material, ctx.Options.Colliders, 0f, false);
                hash = (Convert.ToUInt64(hash, 16) * 1099511628211UL ^ Convert.ToUInt64(report.MeshHash, 16)).ToString("x16");
            }
            ctx.Root = root;
            return hash;
        }

        private static Vector3 Foot(BuildContext ctx, Vector3 p, float street, ref bool need)
        {
            float ground = ctx.GroundY(p.x, p.z);
            if (street - ground > BatterFrom) need = true;
            return new Vector3(p.x, Mathf.Min(ground, street) - 1.0f, p.z);
        }

        /// <summary>The underside, the two faces and the parapets of a bridge deck.</summary>
        private static void Deck(GeoMeshBuilder b, Vector3[] centre, float width, Vector2 uv)
        {
            Edges(centre, width, out var left, out var right);
            Vector3 down = Vector3.down * Slab, up = Vector3.up * Parapet;
            for (int i = 0; i < centre.Length - 1; i++)
            {
                b.Quad(left[i] + down, right[i] + down, right[i + 1] + down, left[i + 1] + down, uv);        // underside
                b.Quad(left[i] + down, left[i + 1] + down, left[i + 1] + up, left[i] + up, uv);              // left face with its parapet
                b.Quad(left[i] + up, left[i + 1] + up, left[i + 1] + down, left[i] + down, uv);
                b.Quad(right[i + 1] + down, right[i] + down, right[i] + up, right[i + 1] + up, uv);
                b.Quad(right[i + 1] + up, right[i] + up, right[i] + down, right[i + 1] + down, uv);
            }
        }
    }

    /// <summary>
    /// Buildings as masses on the mapped outlines: a plinth from below the lowest ground under the outline up to the
    /// floor (the highest ground), walls to the height the data give, a flat or gabled roof, colours by kit.
    /// </summary>
    public sealed class BuildingLayer : ILayerGenerator
    {
        public const float Sink = 0.5f;           // the plinth goes this far under the lowest ground at the outline
        public const float PlinthTop = 0.6f;
        public LocationLayers Layer => LocationLayers.Buildings;

        private static readonly string[] HouseRoofs = { "roof_red", "roof_green", "roof_grey", "roof_blue", "roof_slate", "roof_slate" };

        public static int Pick(string id, int count)
        {
            uint h = 2166136261;
            foreach (char c in id) { unchecked { h = (h ^ c) * 16777619; } }
            return (int)(h % (uint)count);
        }

        /// <summary>Scene heights of a building: the bottom of its plinth, its floor, and the top of its walls.</summary>
        public static void Levels(BuildContext ctx, Geodatabase.Building b, out float bottom, out float floor, out float top)
        {
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var p in b.Outer)
            {
                float g = ctx.GroundY(p.x, p.y);
                lo = Mathf.Min(lo, g);
                hi = Mathf.Max(hi, g);
            }
            bottom = lo - Sink;
            floor = hi;
            top = hi + Mathf.Max(b.Height, 2.5f);
        }

        /// <summary>The id a building takes its wall colour by: a part takes that of the smallest outline it stands in, so that a tower and its crown match.</summary>
        public static string LookIdOf(Geodatabase.Building b, IReadOnlyList<Geodatabase.Building> wholes)
        {
            if (!b.Part) return b.Id;
            var c = Middle(b.Outer);
            string id = b.Id;
            float least = float.MaxValue;
            foreach (var w in wholes)
            {
                float area = Mathf.Abs(GeoPolygon.SignedArea(w.Outer));
                if (area >= least || !GeoPolygon.Contains(w.Outer, c)) continue;
                least = area;
                id = w.Id;
            }
            return id;
        }

        private static Vector2 Middle(Vector2[] ring)
        {
            var c = Vector2.zero;
            foreach (var p in ring) c += p / ring.Length;
            return c;
        }

        /// <summary>
        /// Buildings in parts that were built as a pair, by id: the same kind, the same part heights, ground areas within 3% and less than 250 m
        /// apart (the two towers of a square). Each gives the id both take their colour by.
        /// </summary>
        public static Dictionary<string, string> Twins(IReadOnlyList<Geodatabase.Building> wholes, IReadOnlyList<Geodatabase.Building> parts)
        {
            var middles = parts.Select(p => Middle(p.Outer)).ToArray();
            var shapes = wholes.Select(w => (middle: Middle(w.Outer), area: Mathf.Abs(GeoPolygon.SignedArea(w.Outer)),
                kind: w.Kit + " " + string.Join(" ", parts.Where((p, i) => GeoPolygon.Contains(w.Outer, middles[i])).Select(p => Mathf.RoundToInt(p.Height * 10f)).OrderBy(h => h)))).ToArray();
            var twins = new Dictionary<string, string>();
            for (int i = 0; i < wholes.Count; i++)
                for (int j = 0; j < i; j++)
                {
                    if (shapes[i].kind != shapes[j].kind || Mathf.Abs(shapes[i].area - shapes[j].area) > 0.03f * Mathf.Max(shapes[i].area, shapes[j].area)) continue;
                    if ((shapes[i].middle - shapes[j].middle).sqrMagnitude > 250f * 250f) continue;
                    twins[wholes[i].Id] = twins.TryGetValue(wholes[j].Id, out string first) ? first : wholes[j].Id;
                    break;
                }
            return twins;
        }

        public void Generate(BuildContext ctx, LayerReport report)
        {
            var wholes = ctx.Db.Buildings.Where(b => b.HasParts && b.Outer.Length >= 3).OrderBy(b => b.Id, StringComparer.Ordinal).ToList();
            var twins = Twins(wholes, ctx.Db.Buildings.Where(b => b.Part && b.Outer.Length >= 3).ToList());
            foreach (var bd in ctx.Db.Buildings.OrderBy(b => b.Id, StringComparer.Ordinal))
            {
                if (bd.Outer.Length < 3 || !bd.Outer.Any(c => ctx.InReach(c.x, c.y))) continue;
                if (ctx.ReplacedByLandmarks.Contains(bd.Id)) continue;      // the landmark's own model stands here
                ctx.BuildingIds.Add(bd.Id);
                report.Features++;
                if (bd.HasParts) continue;                               // drawn by its parts
                var mesh = ctx.Chunk(bd.Outer[0].x, bd.Outer[0].y);
                Levels(ctx, bd, out float bottom, out float floor, out float top);
                float wallFrom = floor + (bd.MinHeight > 0 ? bd.MinHeight : PlinthTop);
                if (wallFrom > top - 0.5f) wallFrom = Mathf.Max(floor, top - 0.5f);
                string look = LookIdOf(bd, wholes);
                if (twins.TryGetValue(look, out string twin)) look = twin;
                var kit = GeoCityStyle.KitOf(ctx.Db.Id, bd.Kit, bd.Height, look);
                int variant = GeoCityStyle.VariantOf(ctx.Db.Id, kit, look);
                Vector2 wall = GeoPalette.Uv(kit.Wall(variant));
                Vector2 plinth = GeoPalette.Uv("plinth");

                var outer = new List<Vector2>(bd.Outer);
                if (GeoPolygon.SignedArea(outer) < 0) outer.Reverse();
                Walls(ctx, mesh, outer, bottom, floor, wallFrom, top, plinth, kit, variant, bd.MinHeight > 0);
                foreach (var hole in bd.Holes)
                {
                    var h = new List<Vector2>(hole);
                    if (GeoPolygon.SignedArea(h) > 0) h.Reverse();
                    Walls(ctx, mesh, h, bottom, floor, wallFrom, top, plinth, kit, variant, bd.MinHeight > 0);
                }
                bool four = outer.Count == 4 && bd.Holes.Length == 0 && bd.RoofHeight > 0.2f;
                Vector2 sheet = GeoPalette.Uv(HouseRoofs[Pick(bd.Id + "roof", HouseRoofs.Length)]);
                if (four && bd.RoofShape == "gabled") Gable(mesh, outer, top, bd.RoofHeight, wall, sheet);
                else if (four && bd.RoofShape == "hipped") Hip(mesh, outer, top, bd.RoofHeight, sheet);
                else
                {
                    // an outline that is no plain rectangle keeps a flat top; under a pitched roof it is sheet metal, not gravel
                    Vector2 roof = bd.RoofShape == "hipped" ? sheet : GeoPalette.Uv(GeoCityStyle.FlatRoof(kit, bd.Id));
                    var tris = GeoPolygon.Triangulate(bd.Outer, bd.Holes, out var pts);
                    for (int i = 0; i < tris.Count; i += 3)
                        mesh.Triangle(At(pts[tris[i]], top), At(pts[tris[i + 2]], top), At(pts[tris[i + 1]], top), roof);
                    if (bd.RoofShape == "dome" || bd.RoofShape == "dome_tower" || bd.RoofShape == "onion") Crown(mesh, bd, outer, floor, top, wall);
                    else if (bd.RoofShape != "hipped" && top - floor > 4f && ctx.OverCore(bd.Outer[0].x, bd.Outer[0].y))
                    {
                        Parapet(mesh, outer, top, wall);
                        foreach (var hole in bd.Holes)
                        {
                            var h = new List<Vector2>(hole);
                            if (GeoPolygon.SignedArea(h) > 0) h.Reverse();
                            Parapet(mesh, h, top, wall);
                        }
                        if (kit.Name != "religious_generic" && kit.Name != "historic_south") RoofGear(mesh, bd, outer, top, top - floor, kit.Name);
                    }
                }
            }
            ctx.Flush("Buildings", report, GeoPalette.Material(), ctx.Options.Colliders);
        }

        private static Vector3 At(Vector2 p, float y) => new(p.x, y, p.y);

        /// <summary>
        /// Walls around a ring that runs anticlockwise seen from above (clockwise for a courtyard): faces look away from
        /// the solid. The façade runs on around the corners, and every wall starts on a whole bay. Where the ground falls
        /// away along a wall by a floor or more, the façade goes down with it and no blank base is left.
        /// </summary>
        private static void Walls(BuildContext ctx, GeoMeshBuilder mesh, List<Vector2> ring, float bottom, float floor, float foot, float top, Vector2 plinth, GeoPalette.Kit kit, int variant, bool raised)
        {
            for (int i = 0; i < ring.Count; i++)
            {
                Vector2 a = ring[i], b = ring[(i + 1) % ring.Count];
                float length = (a - b).magnitude;
                if (length < 1e-3f) continue;
                float wallFrom = foot;
                if (!raised)
                {
                    Vector2 mid = (a + b) * 0.5f;
                    float ground = Mathf.Max(ctx.GroundY(mid.x, mid.y), Mathf.Max(ctx.GroundY(a.x, a.y), ctx.GroundY(b.x, b.y)));
                    wallFrom -= Mathf.Max(0, Mathf.FloorToInt((floor - ground) / kit.FloorM)) * kit.FloorM;
                }
                float height = top - wallFrom;
                if (!raised) mesh.Quad(At(a, bottom), At(a, wallFrom), At(b, wallFrom), At(b, bottom), plinth);
                // a whole number of bays on every wall, so no window is cut by a corner; a wall too short for a bay shows the pier between windows
                float bays = Mathf.Round(length / kit.BayM), u0 = 0f, u1 = bays * kit.BayM;
                if (bays < 1f) { u0 = -0.08f * kit.BayM; u1 = 0.08f * kit.BayM; }
                // a wall higher than its band has floors repeats the floors over the ground floor, however tall it is
                float band = kit.Floors * kit.FloorM, from = 0f, bandFrom = 0f;
                while (from < height - 1e-3f)
                {
                    float to = Mathf.Min(height, from + band - bandFrom), bandTo = bandFrom + (to - from);
                    mesh.Quad(At(a, wallFrom + from), At(a, wallFrom + to), At(b, wallFrom + to), At(b, wallFrom + from),
                              GeoPalette.WallUv(kit, variant, u0, bandFrom, 0f), GeoPalette.WallUv(kit, variant, u0, bandTo, 0f),
                              GeoPalette.WallUv(kit, variant, u1, bandTo, 0f), GeoPalette.WallUv(kit, variant, u1, bandFrom, 0f));
                    from = to;
                    bandFrom = kit.FloorM;
                }
            }
        }

        private const float ParapetHigh = 0.55f, ParapetThick = 0.35f;

        /// <summary>A low wall round a flat roof, with a pale coping. Left out where the outline is too fine to set it back.</summary>
        private static void Parapet(GeoMeshBuilder mesh, List<Vector2> ring, float top, Vector2 wall)
        {
            int n = ring.Count;
            var inner = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 p = ring[i], d0 = (p - ring[(i + n - 1) % n]).normalized, d1 = (ring[(i + 1) % n] - p).normalized;
                Vector2 n0 = new(-d0.y, d0.x), n1 = new(-d1.y, d1.x), half = n0 + n1;
                float k = Vector2.Dot(half, n0);
                if (k < 0.35f) return;                                  // a corner sharper than about 40 degrees
                inner[i] = p + half * (ParapetThick / k);
            }
            for (int i = 0; i < n; i++)
                if (Vector2.Dot(inner[(i + 1) % n] - inner[i], ring[(i + 1) % n] - ring[i]) <= 0f) return;      // an edge too short
            Vector2 coping = GeoPalette.Uv("coping");
            float high = top + ParapetHigh;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                mesh.Quad(At(ring[i], top), At(ring[i], high), At(ring[j], high), At(ring[j], top), wall);
                mesh.Quad(At(ring[i], high), At(inner[i], high), At(inner[j], high), At(ring[j], high), coping);
                mesh.Quad(At(inner[j], top), At(inner[j], high), At(inner[i], high), At(inner[i], top), wall);
            }
        }

        /// <summary>What stands on a flat roof: stair and lift heads on housing, plant and ducts on the rest, vents on all.</summary>
        private static void RoofGear(GeoMeshBuilder mesh, Geodatabase.Building bd, List<Vector2> outer, float top, float height, string kit)
        {
            float area = Mathf.Abs(GeoPolygon.SignedArea(outer));
            if (area < 120f) return;
            Vector2 along = Vector2.right;
            float longest = 0f;
            for (int i = 0; i < outer.Count; i++)
            {
                Vector2 e = outer[(i + 1) % outer.Count] - outer[i];
                if (e.sqrMagnitude > longest) { longest = e.sqrMagnitude; along = e.normalized; }
            }
            Vector2 across = new(-along.y, along.x);
            float x0 = outer.Min(p => p.x), x1 = outer.Max(p => p.x), y0 = outer.Min(p => p.y), y1 = outer.Max(p => p.y);
            bool housing = kit == "panel5" || kit == "panel9" || kit == "modern_housing" || kit == "band_housing" || kit == "glass_tower" || kit == "generic";
            int heads = Mathf.Clamp(Mathf.RoundToInt(area / (housing ? 260f : 450f)), 1, 5), vents = Mathf.Clamp(Mathf.RoundToInt(area / 160f), 1, 7);
            var placed = new List<(Vector2 at, float r)>();
            Vector2 render = GeoPalette.Uv("wall_generic_a"), metal = GeoPalette.Uv("roof_grey"), coping = GeoPalette.Uv("coping");
            int made = 0;
            for (int t = 0; t < 60 && made < heads + vents; t++)
            {
                bool head = made < heads;
                float a = head ? (housing ? (height > 24f ? 3f : 1.9f) : 1.6f + Pick(bd.Id + "a" + t, 10) * 0.18f) : 0.45f;
                float c = head ? (housing ? (height > 24f ? 2.2f : 1.5f) : 1.2f) : 0.35f, h = head ? (housing ? (height > 24f ? 3f : 2.2f) : 1.4f) : 1.1f;
                float r = Mathf.Sqrt(a * a + c * c);
                var at = new Vector2(Mathf.Lerp(x0, x1, Pick(bd.Id + "x" + t, 997) / 997f), Mathf.Lerp(y0, y1, Pick(bd.Id + "y" + t, 991) / 991f));
                if (!GeoPolygon.Contains(outer, at)) continue;
                bool clear = true;
                for (int i = 0; i < outer.Count && clear; i++) clear = GeoPolygon.DistanceToSegment(at, outer[i], outer[(i + 1) % outer.Count]) > r + 0.8f;
                foreach (var hole in bd.Holes)
                {
                    if (GeoPolygon.Contains(hole, at)) clear = false;
                    for (int i = 0; i < hole.Length && clear; i++) clear = GeoPolygon.DistanceToSegment(at, hole[i], hole[(i + 1) % hole.Length]) > r + 0.8f;
                }
                if (!clear || placed.Any(p => (p.at - at).magnitude < p.r + r + 1f)) { if (t == 30) made = Mathf.Max(made, heads); continue; }
                placed.Add((at, r));
                made++;
                Vector2[] q = { at - along * a - across * c, at + along * a - across * c, at + along * a + across * c, at - along * a + across * c };
                Vector2 side = head && housing ? render : metal;
                for (int i = 0; i < 4; i++) mesh.Quad(At(q[i], top), At(q[i], top + h), At(q[(i + 1) % 4], top + h), At(q[(i + 1) % 4], top), side);
                mesh.Quad(At(q[0], top + h), At(q[3], top + h), At(q[2], top + h), At(q[1], top + h), coping);
            }
        }

        /// <summary>A four-slope roof on a four-cornered outline: the ridge runs along the longer side and stops short of both ends.</summary>
        private static void Hip(GeoMeshBuilder mesh, List<Vector2> o, float eaves, float rise, Vector2 roof)
        {
            int s = (o[1] - o[0]).sqrMagnitude <= (o[2] - o[1]).sqrMagnitude ? 0 : 1;
            Vector2 p0 = o[s], p1 = o[(s + 1) % 4], p2 = o[(s + 2) % 4], p3 = o[(s + 3) % 4];
            Vector2 m01 = (p0 + p1) * 0.5f, m23 = (p2 + p3) * 0.5f;
            float along = (m23 - m01).magnitude, back = Mathf.Min((p1 - p0).magnitude * 0.5f, along * 0.5f);
            Vector2 dir = along > 1e-3f ? (m23 - m01) / along : Vector2.zero;
            Vector3 r0 = At(m01 + dir * back, eaves + rise), r1 = At(m23 - dir * back, eaves + rise);
            mesh.Triangle(At(p0, eaves), r0, At(p1, eaves), roof);                        // the two hipped ends
            mesh.Triangle(At(p2, eaves), r1, At(p3, eaves), roof);
            mesh.Quad(At(p1, eaves), r0, r1, At(p2, eaves), roof);                        // the two long slopes
            mesh.Quad(At(p3, eaves), r1, r0, At(p0, eaves), roof);
        }

        private static readonly string[] DomeRoofs = { "roof_green", "roof_blue", "roof_gold", "roof_grey" };

        /// <summary>
        /// What stands on a place of worship that is no landmark: plain masses only, no symbol. "dome": a drum and a
        /// half ball over the middle; "dome_tower": the same and one slim tower at a corner; "onion": a tall drum with a bulb.
        /// Nothing is added where the middle of the outline lies outside it or the outline is too small.
        /// </summary>
        private static void Crown(GeoMeshBuilder mesh, Geodatabase.Building bd, List<Vector2> outer, float floor, float top, Vector2 wall)
        {
            Vector2 c = LocationFlight.Centroid(outer.ToArray());
            if (!GeoPolygon.Contains(outer, c)) return;
            float reach = float.MaxValue;
            for (int i = 0; i < outer.Count; i++) reach = Mathf.Min(reach, GeoPolygon.DistanceToSegment(c, outer[i], outer[(i + 1) % outer.Count]));
            float r = Mathf.Min(reach * 0.75f, 11f);
            if (bd.RoofShape == "dome" && bd.RoofHeight > 0.2f)
            {
                // a dome the map has as a piece of its own: it fills its outline and is as high as the data say
                var curve = new[] { (1f, 0f), (0.92f, 0.38f), (0.71f, 0.71f), (0.38f, 0.92f), (0f, 1f) };
                float lift = bd.RoofHeight / Mathf.Max(reach, 0.1f);
                Profile(mesh, At(c, top), reach, curve.Select(p => (p.Item1, p.Item2 * lift)).ToArray(), 16, GeoPalette.Uv(DomeRoofs[Pick(bd.Id + "dome", 2)]));
                return;
            }
            if (r < 1.5f) return;
            Vector2 roof = GeoPalette.Uv(DomeRoofs[Pick(bd.Id + "dome", DomeRoofs.Length)]);
            var foot = At(c, top);
            const int sides = 12;
            if (bd.RoofShape != "onion")
            {
                Ring(mesh, foot, r, r, r * 0.45f, sides, wall);
                Profile(mesh, foot + Vector3.up * r * 0.45f, r, new[] { (1f, 0f), (0.92f, 0.38f), (0.71f, 0.71f), (0.38f, 0.92f), (0f, 1f) }, sides, roof);
                if (bd.RoofShape != "dome_tower") return;          // a tomb: the dome alone
                // the tower: at the corner furthest from the middle, a quarter of the way in
                Vector2 far = outer[0];
                foreach (var p in outer) if ((p - c).sqrMagnitude > (far - c).sqrMagnitude) far = p;
                Vector2 at = Vector2.Lerp(far, c, 0.25f);
                float tr = Mathf.Clamp(r * 0.16f, 0.7f, 1.6f), th = Mathf.Max(top - floor, 6f) * 0.9f + r;
                Ring(mesh, At(at, top), tr, tr, th, 8, wall);
                Ring(mesh, At(at, top + th), tr * 1.25f, 0.05f, tr * 3f, 8, roof);
            }
            else
            {
                float dr = r * 0.5f;
                Ring(mesh, foot, dr, dr, r * 1.1f, sides, wall);
                Profile(mesh, foot + Vector3.up * r * 1.1f, dr * 1.35f, new[] { (0.74f, 0f), (1f, 0.3f), (0.9f, 0.62f), (0.5f, 0.95f), (0.16f, 1.3f), (0f, 1.6f) }, sides, roof);
            }
        }

        /// <summary>The side of a round mass between two heights, as flat faces.</summary>
        private static void Ring(GeoMeshBuilder mesh, Vector3 foot, float r0, float r1, float height, int sides, Vector2 uv)
        {
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 d0 = new(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new(Mathf.Cos(a1), 0, Mathf.Sin(a1)), up = Vector3.up * height;
                mesh.Quad(foot + d0 * r0, foot + up + d0 * r1, foot + up + d1 * r1, foot + d1 * r0, uv);
            }
        }

        /// <summary>A round mass turned from a profile of (radius, height) pairs, each a share of <paramref name="r"/>.</summary>
        private static void Profile(GeoMeshBuilder mesh, Vector3 foot, float r, (float radius, float height)[] profile, int sides, Vector2 uv)
        {
            for (int k = 0; k + 1 < profile.Length; k++)
                Ring(mesh, foot + Vector3.up * profile[k].height * r, profile[k].radius * r, Mathf.Max(profile[k + 1].radius * r, 0.02f), (profile[k + 1].height - profile[k].height) * r, sides, uv);
        }

        /// <summary>A two-slope roof on a four-cornered outline: the ridge runs along the longer side.</summary>
        private static void Gable(GeoMeshBuilder mesh, List<Vector2> o, float eaves, float rise, Vector2 wall, Vector2 roof)
        {
            int s = (o[1] - o[0]).sqrMagnitude <= (o[2] - o[1]).sqrMagnitude ? 0 : 1;     // the first of the two shorter sides
            Vector2 p0 = o[s], p1 = o[(s + 1) % 4], p2 = o[(s + 2) % 4], p3 = o[(s + 3) % 4];
            Vector3 m01 = At((p0 + p1) * 0.5f, eaves + rise), m23 = At((p2 + p3) * 0.5f, eaves + rise);
            mesh.Triangle(At(p0, eaves), m01, At(p1, eaves), wall);                       // the two gable ends
            mesh.Triangle(At(p2, eaves), m23, At(p3, eaves), wall);
            mesh.Quad(At(p1, eaves), m01, m23, At(p2, eaves), roof);                      // the two slopes
            mesh.Quad(At(p3, eaves), m23, m01, At(p0, eaves), roof);
        }
    }

    /// <summary>Trees where the data put them, in the height the data give, as simple shapes by species; one mesh per chunk.</summary>
    public sealed class VegetationLayer : ILayerGenerator
    {
        public LocationLayers Layer => LocationLayers.Vegetation;

        public void Generate(BuildContext ctx, LayerReport report)
        {
            Vector2 trunk = GeoPalette.Uv("trunk");
            foreach (var t in ctx.Db.Trees)
            {
                if (!ctx.InReach(t.Position.x, t.Position.y) || t.Species == "bush") continue;
                var b = ctx.Chunk(t.Position.x, t.Position.y);
                var simple = ctx.ChunkFar(t.Position.x, t.Position.y);
                float h = Mathf.Clamp(t.Height, 2f, 45f), crown = Mathf.Clamp(t.Crown, 1.5f, 14f);
                var foot = new Vector3(t.Position.x, ctx.GroundY(t.Position.x, t.Position.y) - 0.1f, t.Position.y);
                float turn = BuildingLayer.Pick(t.Position.x.ToString("F2") + t.Position.y.ToString("F2"), 360) * Mathf.Deg2Rad;
                bool pine = t.Species == "pine" || t.Species == "spruce" || t.Species == "fir";
                // a pine carries its crown high on a bare stem; a spruce is clothed almost to the ground
                float bare = t.Species == "pine" ? (ctx.Db.Kind == "nature" ? 0.45f : 0.25f) * h : pine ? (ctx.Db.Kind == "nature" ? 0.08f : 0.25f) * h : t.Species == "poplar" ? 0.18f * h : 0.35f * h;
                // over the Core a tree is seen from beside and below; outside it only from afar, and gets half the triangles
                bool near = ctx.OverCore(t.Position.x, t.Position.y);
                var cg = ctx.Db.HeightCore;
                bool far = Mathf.Max(Mathf.Max(cg.West - t.Position.x, t.Position.x - (cg.West + cg.Width * cg.Step)), Mathf.Max(cg.South - t.Position.y, t.Position.y - (cg.South + cg.Height * cg.Step))) > ctx.Options.SimpleTreesBeyond;
                int around = near ? 6 : 4;
                int seed = BuildingLayer.Pick(t.Position.y.ToString("F2") + t.Position.x.ToString("F2"), 100000);
                Cone(b, foot, 0.12f + 0.012f * h, 0.08f + 0.008f * h, bare + 0.5f, near ? 5 : 3, turn, trunk, false);
                Cone(simple, foot, 0.12f + 0.012f * h, 0.08f + 0.008f * h, bare + 0.5f, 3, turn, trunk, false);
                Vector2 leaf = GeoPalette.Uv(pine ? "leaf_pine" : "leaf_" + (t.Species == "poplar" || t.Species == "elm" || t.Species == "ash" || t.Species == "birch" ? t.Species : "elm"));
                Vector3 from = foot + Vector3.up * bare;
                if (pine)
                {
                    // tiers of boughs, each a cone over the one below
                    int tiers = near ? (t.Species == "spruce" ? 4 : 3) : 1;
                    float span = h - bare;
                    for (int k = 0; k < tiers; k++)
                    {
                        float y0 = span * k / (tiers + 0.6f), y1 = k == tiers - 1 ? span : span * (k + 1.7f) / (tiers + 0.6f);
                        Cone(b, from + Vector3.up * y0, crown * 0.5f * (1f - 0.66f * k / tiers), 0.05f, y1 - y0, around, turn + k, leaf, true);
                    }
                    Cone(simple, from, crown * 0.5f, 0.05f, span, 4, turn, leaf, true);
                }
                else
                {
                    // a crown is a lump that reaches the tree's height, and near the pilot a few smaller lumps on its sides
                    bool poplar = t.Species == "poplar";
                    float radius = (poplar ? 0.3f : 0.5f) * crown, tall = h - bare;
                    var centre = from + Vector3.up * tall * 0.5f;
                    Lump(b, centre, radius, tall * 0.5f, near ? 7 : far ? 4 : 5, near ? 4 : far ? 2 : 3, turn, seed, leaf);
                    // from afar the side lumps are part of the one crown, which is as wide as all of them
                    Lump(simple, centre, near && !poplar ? radius * 1.25f : radius, tall * 0.5f, 4, 2, turn, seed, leaf);
                    if (near && !poplar)
                        for (int k = 0; k < 3; k++)
                        {
                            float a = turn + k * 2.1f + (seed >> k & 7) * 0.1f, r = radius * (0.5f + ((seed >> (3 + k)) & 3) * 0.06f);
                            var c = centre + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius * 0.55f + Vector3.up * tall * (-0.12f + 0.11f * k);
                            Lump(b, c, r, Mathf.Min(r, tall * 0.3f), 5, 3, a, seed + k * 31, leaf);
                        }
                }
                report.Features++;
            }
            ctx.Flush("Vegetation", report, GeoPalette.Material(), false, ctx.Options.TreesSeenTo, true, ctx.Options.TreesFarBeyond);
            if (!ctx.Db.Trees.Any(t => t.Species == "bush")) return;
            string trees = report.MeshHash;
            foreach (var t in ctx.Db.Trees)
            {
                if (t.Species != "bush" || !ctx.InReach(t.Position.x, t.Position.y)) continue;
                float turn = BuildingLayer.Pick(t.Position.x.ToString("F2") + t.Position.y.ToString("F2"), 360) * Mathf.Deg2Rad;
                int seed = BuildingLayer.Pick(t.Position.y.ToString("F2") + t.Position.x.ToString("F2"), 100000);
                var at = new Vector3(t.Position.x, ctx.GroundY(t.Position.x, t.Position.y) + t.Height * 0.3f, t.Position.y);
                Lump(ctx.Chunk(at.x, at.z), at, t.Crown * 0.5f, t.Height * 0.7f, 6, 3, turn, seed, GeoPalette.Uv("leaf_elm"));
                report.Features++;
            }
            ctx.Flush("Bushes", report, GeoPalette.Material(), false, 350f);
            report.MeshHash = trees + report.MeshHash;
        }

        /// <summary>
        /// A rounded lump of leaves: a ball <paramref name="radius"/> wide and twice <paramref name="half"/> high, its
        /// surface pushed in and out by up to a fifth, shaded as one round thing. Its top and bottom points are exact.
        /// </summary>
        private static void Lump(GeoMeshBuilder b, Vector3 centre, float radius, float half, int sides, int rings, float turn, int seed, Vector2 uv)
        {
            int top = b.Vertex(centre + Vector3.up * half, Vector3.up, uv), bottom = b.Vertex(centre - Vector3.up * half, Vector3.down, uv);
            int first = -1;
            for (int j = 1; j < rings; j++)
            {
                float lat = Mathf.PI * j / rings;                      // from the top down
                for (int i = 0; i < sides; i++)
                {
                    float lon = turn + (i + (j % 2) * 0.5f) * Mathf.PI * 2f / sides;
                    uint n = (uint)(seed * 7919 + j * 104729 + i * 1299721);
                    n ^= n >> 13; n *= 0x5bd1e995; n ^= n >> 15;
                    float push = 0.82f + (n & 0xff) / 255f * 0.36f;
                    var dir = new Vector3(Mathf.Sin(lat) * Mathf.Cos(lon), Mathf.Cos(lat), Mathf.Sin(lat) * Mathf.Sin(lon));
                    var at = centre + new Vector3(dir.x * radius * push, dir.y * half * push, dir.z * radius * push);
                    int v = b.Vertex(at, new Vector3(dir.x / radius, dir.y / half, dir.z / radius).normalized, uv);
                    if (first < 0) first = v;
                }
            }
            int Ring(int j, int i) => first + (j - 1) * sides + (i % sides + sides) % sides;
            void Face(int a, int c, int d)
            {
                // wound so that it faces away from the lump's middle
                Vector3 pa = b.Vertices[a], pc = b.Vertices[c], pd = b.Vertices[d];
                bool outward = Vector3.Dot(Vector3.Cross(pc - pa, pd - pa), (pa + pc + pd) / 3f - centre) > 0f;
                b.Triangles.Add(a); b.Triangles.Add(outward ? c : d); b.Triangles.Add(outward ? d : c);
            }
            for (int i = 0; i < sides; i++)
            {
                Face(top, Ring(1, i), Ring(1, i + 1));
                Face(bottom, Ring(rings - 1, i), Ring(rings - 1, i + 1));
            }
            for (int j = 1; j < rings - 1; j++)
                for (int i = 0; i < sides; i++)
                {
                    int a = Ring(j, i), c = Ring(j, i + 1), d = Ring(j + 1, i), e = Ring(j + 1, i + 1);
                    // an odd ring stands half a step on from the even ring below it, and the other way round
                    if (j % 2 == 1) { Face(a, d, e); Face(a, e, c); }
                    else { Face(a, c, d); Face(c, e, d); }
                }
        }

        /// <summary>A cut cone standing on <paramref name="foot"/>, closed at the top if <paramref name="cap"/> (a top inside another shape is never seen).</summary>
        private static void Cone(GeoMeshBuilder b, Vector3 foot, float r0, float r1, float height, int sides, float turn, Vector2 uv, bool cap)
        {
            Vector3 top = foot + Vector3.up * height;
            for (int i = 0; i < sides; i++)
            {
                float a0 = turn + i * Mathf.PI * 2f / sides, a1 = turn + (i + 1) * Mathf.PI * 2f / sides;
                var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0));
                var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                b.Quad(foot + d0 * r0, top + d0 * r1, top + d1 * r1, foot + d1 * r0, uv);
                if (cap) b.Triangle(top, top + d1 * r1, top + d0 * r1, uv);
            }
        }
    }
}
