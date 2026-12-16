using UnityEngine;

namespace Ushqyr.EditorTools.Geo
{
    /// <summary>
    /// The façades of ordinary buildings, drawn by code after photographs of the cities (Docs/locations/&lt;id&gt;/photos.md;
    /// LOCATIONS_PLAN.md D-L72): no picture is in them. One band a kit and colour, about 2.5 cm a pixel along the wall.
    /// Beside the colour the painter keeps how far each pixel stands out of the wall and whether it is glass.
    /// </summary>
    public static partial class GeoPalette
    {
        /// <summary>A building kit's façade: which swatch family colours its walls, how many floors and colours its band holds, and its measures.</summary>
        public sealed class Kit
        {
            public string Name, Family;
            public int Floors, Variants = 3;
            public float FloorM, BayM;
            public int Row0;                 // the first pixel row of variant a; the others follow

            public string Wall(int variant) => Family + "_" + (char)('a' + variant);
            public int Rows => Variants * Floors * FloorPx;
        }

        public static readonly Kit[] Kits =
        {
            // a tall wall repeats the floors over its ground floor (GeoLayers.Walls), so a band need not be as high as its buildings
            new Kit { Name = "panel5", Family = "wall_brick", Floors = 5, Variants = 5, FloorM = 2.8f, BayM = 3.2f },
            new Kit { Name = "panel9", Family = "wall_panel", Floors = 5, Variants = 5, FloorM = 2.8f, BayM = 3.2f },
            new Kit { Name = "private_house", Family = "wall_house", Floors = 2, Variants = 4, FloorM = 2.9f, BayM = 3.4f },
            new Kit { Name = "public_soviet", Family = "wall_public", Floors = 4, Variants = 5, FloorM = 3.6f, BayM = 3.6f },
            new Kit { Name = "generic", Family = "wall_generic", Floors = 5, Variants = 4, FloorM = 3.0f, BayM = 3.2f },
            new Kit { Name = "office", Family = "wall_office", Floors = 4, Variants = 4, FloorM = 3.4f, BayM = 3.0f },
            new Kit { Name = "modern_housing", Family = "wall_modern", Floors = 6, Variants = 5, FloorM = 3.0f, BayM = 3.3f },
            new Kit { Name = "shop", Family = "wall_shop", Floors = 2, Variants = 4, FloorM = 4.0f, BayM = 4.0f },
            new Kit { Name = "stalin", Family = "wall_stalin", Floors = 4, Variants = 5, FloorM = 3.3f, BayM = 3.4f },
            new Kit { Name = "industrial", Family = "wall_industrial", Floors = 2, FloorM = 4.5f, BayM = 5.0f },
            new Kit { Name = "historic_south", Family = "wall_historic", Floors = 2, FloorM = 3.2f, BayM = 3.6f },
            new Kit { Name = "religious_generic", Family = "wall_religious", Floors = 3, FloorM = 4.0f, BayM = 4.0f },
            // the left bank of Astana: curtain walls, and housing in white bands with continuous glazing
            new Kit { Name = "glass_tower", Family = "wall_curtain", Floors = 4, Variants = 4, FloorM = 3.6f, BayM = 3.0f },
            new Kit { Name = "band_housing", Family = "wall_band", Floors = 4, Variants = 2, FloorM = 3.1f, BayM = 3.3f },
        };

        /// <summary>The palette as painted: colour, how far each pixel stands out of the wall (below 0: set back), and what is glass.</summary>
        public sealed class Painting
        {
            public readonly Color32[] Colour = new Color32[Width * Height];
            public readonly float[] Relief = new float[Width * Height];
            public readonly bool[] Glass = new bool[Width * Height];
        }

        public static Painting Paint()
        {
            var p = new Painting();
            var none = new Color32(255, 0, 255, 255);
            for (int i = 0; i < p.Colour.Length; i++) p.Colour[i] = none;
            for (int i = 0; i < Entries.Length; i++)
                for (int y = i * SwatchPx; y < (i + 1) * SwatchPx; y++)
                    for (int x = 0; x < Width; x++)
                    {
                        p.Colour[y * Width + x] = Entries[i].colour;
                        p.Glass[y * Width + x] = Entries[i].name.StartsWith("glass_");
                    }
            foreach (var k in Kits)
                for (int v = 0; v < k.Variants; v++)
                    for (int f = 0; f < k.Floors; f++)
                        for (int b = 0; b < Bays; b++)
                            new Cell(p, k, v, f, b).Paint();
            return p;
        }

        private static Color32 Shade(Color32 c, float f) =>
            new((byte)Mathf.Clamp(c.r * f, 0, 255), (byte)Mathf.Clamp(c.g * f, 0, 255), (byte)Mathf.Clamp(c.b * f, 0, 255), 255);

        private static int Noise(int a, int b, int c)
        {
            uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663) ^ (uint)(c * 83492791);
            h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
            return (int)(h & 0xff);
        }

        /// <summary>One bay of one floor. Places are shares of the bay (0..1 along) and of the floor (0..1 up).</summary>
        private readonly struct Cell
        {
            private const int BayPx = Width / Bays;
            private static readonly Color32 White = new(238, 238, 232, 255), Door = new(74, 62, 56, 255), Steel = new(150, 154, 158, 255), Brown = new(96, 70, 52, 255);
            private static readonly Color32[] OfficeGlass = { new(78, 116, 144, 255), new(56, 68, 82, 255), new(150, 126, 78, 255), new(70, 118, 122, 255) };
            private static readonly Color32[] SignBand = { new(140, 60, 54, 255), new(62, 92, 120, 255), new(92, 96, 100, 255), new(72, 104, 84, 255) };
            private static readonly Color32[] ModernSecond = { new(150, 108, 82, 255), new(214, 198, 168, 255), new(120, 126, 132, 255), new(176, 92, 66, 255), new(138, 136, 132, 255) };

            private readonly Painting to;
            private readonly Kit kit;
            private readonly int v, f, b, n, x0, y0;
            private readonly Color32 wall;

            public Cell(Painting to, Kit kit, int v, int f, int b)
            {
                this.to = to; this.kit = kit; this.v = v; this.f = f; this.b = b;
                n = Noise(b + 11 * v, f + 5, v * 7 + kit.Floors);
                x0 = b * BayPx;
                y0 = kit.Row0 + (v * kit.Floors + f) * FloorPx;
                wall = GeoPalette.Colour(kit.Wall(v));
            }

            private int Dice(int salt) => Noise(n + salt * 17, b * 3 + f, salt);

            private void Box(float ax, float ay, float bx, float by, Color32 c, float relief = 0f, bool glass = false)
            {
                int xa = Mathf.Clamp(Mathf.RoundToInt(ax * BayPx), 0, BayPx), xb = Mathf.Clamp(Mathf.RoundToInt(bx * BayPx), 0, BayPx);
                int ya = Mathf.Clamp(Mathf.RoundToInt(ay * FloorPx), 0, FloorPx), yb = Mathf.Clamp(Mathf.RoundToInt(by * FloorPx), 0, FloorPx);
                for (int y = ya; y < yb; y++)
                    for (int x = xa; x < xb; x++)
                    {
                        int i = (y0 + y) * Width + x0 + x;
                        to.Colour[i] = c; to.Relief[i] = relief; to.Glass[i] = glass;
                    }
            }

            /// <summary>Glass with the sky in its upper part and the room's dark below, some of it behind a curtain.</summary>
            private void Pane(float ax, float ay, float bx, float by, Color32 c, bool curtain)
            {
                const int steps = 6;
                for (int s = 0; s < steps; s++)
                    Box(ax, Mathf.Lerp(ay, by, s / (float)steps), bx, Mathf.Lerp(ay, by, (s + 1f) / steps), Shade(c, 0.86f + 0.07f * s), -1f, true);
                if (curtain)
                {
                    float w = bx - ax;
                    Color32 cloth = Color32.Lerp(c, new Color32(168, 162, 148, 255), 0.6f);
                    Box(ax, ay, ax + w * 0.22f, by, cloth, -1f, true);
                    Box(bx - w * 0.22f, ay, bx, by, cloth, -1f, true);
                }
                Box(ax, by - 0.05f, bx, by, Shade(c, 0.5f), -1f, true);           // the lintel's shadow
            }

            /// <summary>A window in its reveal: shadow, frame, sashes, sill.</summary>
            private void Window(float ax, float ay, float bx, float by, int sashes, Color32 frame, Color32? tint = null, bool sill = true)
            {
                Color32 c = tint ?? (Dice(1) < 150 ? new Color32(58, 70, 84, 255) : Dice(1) < 220 ? new Color32(84, 98, 110, 255) : new Color32(116, 112, 98, 255));
                Box(ax - 0.014f, ay - 0.01f, bx + 0.014f, by + 0.03f, Shade(wall, 0.62f), -0.6f);
                Box(ax, ay, bx, by, frame, -0.45f);
                float fw = 0.018f, fh = 0.035f, w = (bx - ax - fw) / sashes;
                for (int s = 0; s < sashes; s++) Pane(ax + fw + s * w, ay + fh, ax + (s + 1) * w, by - fh, c, tint == null && Dice(2 + s) < 110);
                if (sill) Box(ax - 0.025f, ay - 0.045f, bx + 0.025f, ay - 0.005f, Shade(wall, 1.12f), 0.4f);
            }

            private void Conditioner(float ax, float ay)
            {
                Box(ax - 0.006f, ay - 0.03f, ax + 0.246f, ay, Shade(wall, 0.7f), -0.1f);          // its shadow
                Box(ax, ay, ax + 0.24f, ay + 0.2f, new Color32(214, 214, 208, 255), 0.8f);
                Box(ax + 0.03f, ay + 0.03f, ax + 0.15f, ay + 0.17f, new Color32(120, 122, 124, 255), 0.6f);
                Box(ax + 0.06f, ay + 0.065f, ax + 0.12f, ay + 0.135f, new Color32(168, 168, 166, 255), 0.6f);
            }

            private void Entrance(Color32 canopy)
            {
                Box(0.2f, 0f, 0.8f, 0.86f, Shade(wall, 0.84f), -0.15f);
                Box(0.3f, 0f, 0.7f, 0.74f, Door, -0.6f);
                Box(0.495f, 0f, 0.505f, 0.74f, Shade(Door, 0.6f), -0.8f);
                Box(0.34f, 0.46f, 0.47f, 0.68f, new Color32(70, 82, 92, 255), -0.8f, true);
                Box(0.53f, 0.46f, 0.66f, 0.68f, new Color32(70, 82, 92, 255), -0.8f, true);
                Box(0.12f, 0.8f, 0.88f, 0.9f, canopy, 1f);
                Box(0.12f, 0.76f, 0.88f, 0.8f, Shade(wall, 0.5f), -0.3f);
            }

            /// <summary>A balcony as its owner left it: open with rails, glazed in white or brown, or boarded.</summary>
            private void Balcony()
            {
                int kind = Dice(5);
                Color32 front = kind % 5 == 0 ? new Color32(96, 132, 150, 255) : kind % 5 == 1 ? new Color32(150, 116, 88, 255) : kind % 5 == 2 ? new Color32(206, 204, 196, 255) : Shade(wall, kind % 2 == 0 ? 0.86f : 1.06f);
                const float l = 0.07f, r = 0.93f;
                Box(l - 0.02f, 0f, r + 0.02f, 0.98f, Shade(wall, 0.72f), -0.2f);
                if (kind < 165) Window(l, 0.36f, r, 0.94f, 4, kind < 45 ? Brown : White, new Color32(76, 92, 106, 255), false);
                else
                {
                    // open: the room's window and door in the shade behind the rails
                    Box(l, 0.04f, r, 0.94f, Shade(wall, 0.58f), -0.7f);
                    Window(0.16f, 0.34f, 0.56f, 0.84f, 2, White, null, false);
                    Window(0.6f, 0.06f, 0.78f, 0.84f, 1, White, null, false);
                }
                Box(l, 0.04f, r, 0.36f, front, 0.8f);
                for (int s = 1; s < 8; s++) Box(l + s * (r - l) / 8f, 0.06f, l + s * (r - l) / 8f + 0.01f, 0.34f, Shade(front, 0.8f), 0.6f);
                Box(l - 0.01f, 0.35f, r + 0.01f, 0.385f, Shade(front, 0.7f), 1f);
                Box(l - 0.02f, 0f, r + 0.02f, 0.05f, Shade(wall, 0.9f), 1f);                  // the slab
            }

            public void Paint()
            {
                Box(0f, 0f, 1f, 1f, wall);
                switch (kit.Name)
                {
                    case "panel5": Panel5(); break;
                    case "panel9": Panel9(); break;
                    case "private_house": House(); break;
                    case "public_soviet": Public(); break;
                    case "office": Curtain(0.16f); break;
                    case "glass_tower": Curtain(0.07f); break;
                    case "band_housing": Band(); break;
                    case "modern_housing": Modern(); break;
                    case "shop": Shop(); break;
                    case "stalin": Stalin(); break;
                    case "industrial": Industrial(); break;
                    case "historic_south": Historic(); break;
                    case "religious_generic": Religious(); break;
                    default: Generic(); break;
                }
            }

            private void Panel5()
            {
                // five-storey blocks of brick or rendered panel; the base often painted in a darker band
                if (f == 0)
                {
                    Box(0f, 0f, 1f, 0.2f, v == 3 ? new Color32(134, 76, 66, 255) : Shade(wall, 0.8f), 0.15f);
                    if (b == 0) { Entrance(Shade(wall, 0.74f)); return; }
                }
                else Box(0f, 0f, 1f, 0.022f, Shade(wall, 0.84f), -0.3f);
                if (f > 0 && b % 2 == 1) { Balcony(); return; }
                Window(0.25f, 0.32f, 0.75f, 0.83f, b == 0 ? 2 : 3, Dice(7) < 60 ? Brown : White);
                if (f > 0 && Dice(8) < 70) Conditioner(0.74f, 0.05f);
            }

            private void Panel9()
            {
                Color32 seam = Shade(wall, 0.76f);
                Box(0f, 0f, 1f, 0.026f, seam, -0.5f);
                Box(0f, 0f, 0.012f, 1f, seam, -0.5f);
                if (f == 0)
                {
                    Box(0.012f, 0.026f, 1f, 0.16f, Shade(wall, 0.78f), 0.1f);
                    if (b == 0) { Entrance(Shade(wall, 0.72f)); return; }
                }
                else if (b % 2 == 1) { Balcony(); return; }
                if (v == 4) Box(0.14f, 0.12f, 0.86f, 0.26f, new Color32(108, 138, 160, 255), 0.1f);     // the coloured inset under the window
                Window(0.24f, 0.31f, 0.76f, 0.82f, 3, Dice(7) < 50 ? Brown : White);
                if (f > 0 && Dice(8) < 80) Conditioner(0.74f, 0.05f);
            }

            private void House()
            {
                if (f == 0) Box(0f, 0f, 1f, 0.14f, Shade(wall, 0.66f), 0.2f);
                if (f == 0 && b == 0) { Box(0.34f, 0f, 0.66f, 0.76f, White, 0.2f); Box(0.365f, 0f, 0.635f, 0.73f, Brown, -0.5f); return; }
                Box(0.26f, 0.28f, 0.74f, 0.82f, v == 2 ? new Color32(72, 112, 148, 255) : White, 0.3f);      // a painted surround
                Window(0.3f, 0.33f, 0.7f, 0.78f, 2, White);
            }

            private void Public()
            {
                // schools, theatres and offices of the 1950s-80s: piers the whole height, tall glazing between, spandrels
                Color32 pier = Shade(wall, 1.07f), spandrel = v == 1 ? new Color32(160, 150, 132, 255) : Shade(wall, 0.8f);
                Box(0.14f, 0f, 0.86f, 1f, spandrel, -0.3f);
                Box(0f, 0f, 0.14f, 1f, pier, 0.6f);
                Box(0.86f, 0f, 1f, 1f, pier, 0.6f);
                if (f == 0)
                {
                    Box(0f, 0f, 1f, 0.1f, Shade(wall, 0.62f), 0.3f);
                    if (b == 0) { Entrance(Shade(wall, 0.9f)); return; }
                }
                Window(0.18f, 0.22f, 0.82f, 0.94f, 3, White, null, false);
                Box(0.18f, 0.7f, 0.82f, 0.72f, White, -0.4f);
                if (f > 0 && Dice(8) < 40) Conditioner(0.3f, 0.02f);
            }

            private void Generic()
            {
                if (f == 0) Box(0f, 0f, 1f, 0.14f, Shade(wall, 0.7f), 0.2f);
                else Box(0f, 0f, 1f, 0.02f, Shade(wall, 0.88f), -0.2f);
                if (f == 0 && b == 0) { Entrance(Shade(wall, 0.8f)); return; }
                if (f == 0 && v % 2 == 1) { Window(0.08f, 0.16f, 0.92f, 0.82f, 3, Steel, new Color32(70, 86, 98, 255), false); return; }
                Window(0.22f, 0.3f, 0.78f, 0.82f, 2, White);
                if (f > 0 && Dice(8) < 60) Conditioner(0.74f, 0.04f);
            }

            /// <summary>A curtain wall: sheets of glass, thin mullions, a darker spandrel at every slab.</summary>
            private void Curtain(float slab)
            {
                bool office = kit.Name == "office";
                Color32 glass = office ? OfficeGlass[v] : wall, mullion = office ? Shade(wall, 1.05f) : Shade(Color32.Lerp(wall, Steel, 0.6f), 1.1f);
                if (f == 0 && office && b == 0) { Entrance(Shade(wall, 0.8f)); return; }
                for (int s = 0; s < 2; s++)
                {
                    float k = 0.9f + (Dice(20 + s) % 9) * 0.025f;                            // no two sheets hang quite the same
                    Pane(s * 0.5f, slab, (s + 1) * 0.5f, 1f, Shade(glass, k), office && Dice(30 + s) < 50);
                    Box(s * 0.5f, slab, (s + 1) * 0.5f, slab + 0.16f, Shade(glass, 0.72f * k), -1f, true);
                    Box(s * 0.5f, 0f, s * 0.5f + 0.014f, 1f, mullion, 0.5f);
                }
                Box(0f, 0f, 1f, slab, office ? wall : mullion, 0.4f);
            }

            private void Band()
            {
                // white parapets round every floor, glass all the way between them
                Color32 blue = new(64, 104, 142, 255);
                Pane(0f, 0.42f, 1f, 1f, Shade(blue, 0.9f + (Dice(3) % 7) * 0.03f), Dice(4) < 70);
                Box(0f, 0.42f, 0.02f, 1f, White, -0.4f);
                Box(0.5f, 0.42f, 0.515f, 1f, White, -0.4f);
                Box(0f, 0f, 1f, 0.42f, wall, 0.9f);
                Box(0f, 0.38f, 1f, 0.42f, Shade(wall, 1.06f), 1f);
                Box(0f, 0f, 1f, 0.03f, Shade(wall, 0.7f), 0.2f);
                if (f == 0) Box(0f, 0f, 1f, 0.24f, Shade(wall, 0.6f), 0.4f);
            }

            private void Modern()
            {
                Color32 seam = Shade(wall, 0.84f), tinted = new(72, 92, 108, 255), other = ModernSecond[v];
                if (f == 0)
                {
                    // shops in the podium: a glazed front under a blank dark band
                    Box(0f, 0f, 1f, 1f, Shade(other, 0.72f));
                    if (b == 0) { Entrance(Steel); return; }
                    Window(0.05f, 0.04f, 0.95f, 0.74f, 3, new Color32(60, 62, 66, 255), tinted, false);
                    Box(0f, 0.8f, 1f, 0.97f, Shade(other, 0.5f), 0.5f);
                    return;
                }
                if (b == 1) Box(0f, 0f, 1f, 1f, other);                                                  // one bay in the second colour, the whole height
                Box(0f, 0f, 1f, 0.02f, seam, -0.4f);
                Box(0f, 0.5f, 1f, 0.512f, seam, -0.3f);
                Box(0f, 0f, 0.01f, 1f, seam, -0.4f);
                if (b % 2 == 1)
                {
                    Box(0.06f, 0.02f, 0.94f, 0.96f, Shade(wall, 0.7f), -0.2f);
                    Window(0.08f, 0.07f, 0.92f, 0.94f, 4, new Color32(84, 86, 90, 255), Shade(tinted, 0.92f + (n % 4) * 0.05f), false);
                    Box(0.08f, 0.06f, 0.92f, 0.34f, b == 1 ? Shade(other, 0.86f) : Shade(wall, 0.8f), 0.7f);
                    Box(0.06f, 0f, 0.94f, 0.06f, Shade(wall, 0.95f), 1f);
                }
                else
                {
                    Window(0.24f, 0.2f, 0.76f, 0.86f, 2, White);
                    if (Dice(8) < 90) Conditioner(0.74f, 0.04f);
                }
            }

            private void Shop()
            {
                if (f == 0)
                {
                    Box(0f, 0f, 1f, 0.06f, Shade(wall, 0.6f), 0.2f);
                    Window(0.05f, 0.06f, 0.95f, 0.72f, 4, new Color32(70, 72, 76, 255), new Color32(66, 82, 94, 255), false);
                    Box(0.02f, 0.76f, 0.98f, 0.95f, SignBand[v], 0.8f);                                  // a blank sign band
                }
                else
                {
                    for (int s = 1; s < 4; s++) Box(0f, s / 4f, 1f, s / 4f + 0.012f, Shade(wall, 0.86f), -0.3f);
                    Window(0.16f, 0.28f, 0.84f, 0.74f, 3, Steel);
                }
            }

            private void Stalin()
            {
                Color32 trim = Color32.Lerp(wall, White, 0.75f), groove = Shade(wall, 0.78f);
                if (f == 0)
                {
                    Box(0f, 0f, 1f, 1f, Shade(wall, 0.9f));
                    for (int g = 1; g < 7; g++) Box(0f, g / 7f, 1f, g / 7f + 0.018f, groove, -0.7f);
                    if (b == 0) { Entrance(trim); return; }
                    if (b == 2)
                    {
                        // an arch into the yard
                        Color32 dark = Shade(wall, 0.3f);
                        Box(0.16f, 0f, 0.84f, 0.66f, dark, -1f);
                        for (int s = 0; s < 6; s++)
                        {
                            float d = 0.34f * (1f - Mathf.Cos(Mathf.Asin((s + 0.5f) / 6f)));
                            Box(0.16f + d, 0.66f + s * 0.035f, 0.84f - d, 0.66f + (s + 1) * 0.035f, dark, -1f);
                        }
                        Box(0.46f, 0.86f, 0.54f, 0.97f, trim, 0.6f);
                        return;
                    }
                    Window(0.26f, 0.22f, 0.74f, 0.84f, 2, White);
                    return;
                }
                if (b % 2 == 0) { Box(0f, 0f, 0.07f, 1f, trim, 0.5f); Box(0.93f, 0f, 1f, 1f, trim, 0.5f); }          // pilasters
                Box(0.25f, 0.12f, 0.75f, 0.9f, trim, 0.4f);
                Window(0.3f, 0.2f, 0.7f, 0.82f, 2, White);
                Box(0.22f, 0.88f, 0.78f, 0.94f, trim, 1f);
                Box(0.22f, 0.85f, 0.78f, 0.88f, Shade(wall, 0.7f));
                if (b == 3 && f == 2)
                {
                    // a small balcony on a slab with balusters
                    Box(0.16f, 0.05f, 0.84f, 0.1f, trim, 1f);
                    for (int s = 0; s < 9; s++) Box(0.18f + s * 0.075f, 0.1f, 0.21f + s * 0.075f, 0.32f, trim, 0.8f);
                    Box(0.16f, 0.32f, 0.84f, 0.36f, trim, 1f);
                }
                if (f == 1) Box(0f, 0f, 1f, 0.06f, trim, 0.8f);
            }

            private void Industrial()
            {
                for (int s = 0; s < 16; s += 2) Box(s / 16f, 0f, (s + 1) / 16f, 1f, Shade(wall, 0.92f), -0.3f);
                if (f == 0)
                {
                    Box(0f, 0f, 1f, 0.1f, new Color32(140, 138, 132, 255), 0.4f);
                    if (b % 2 == 0)
                    {
                        Box(0.12f, 0f, 0.88f, 0.84f, Shade(wall, 0.6f), 0.3f);
                        Box(0.15f, 0f, 0.85f, 0.8f, Shade(wall, 0.5f), -0.5f);
                        for (int s = 1; s < 7; s++) Box(0.15f, s * 0.115f, 0.85f, s * 0.115f + 0.014f, Shade(wall, 0.38f), -0.7f);
                    }
                }
                else if (b % 2 == 1) Window(0.05f, 0.4f, 0.95f, 0.78f, 6, Steel, null, false);
                if (f == kit.Floors - 1) Box(0f, 0.94f, 1f, 1f, Shade(wall, 0.66f), 0.7f);
            }

            private void Historic()
            {
                // fired brick: corbelled courses, few small openings set deep
                if (f == 0) Box(0f, 0f, 1f, 0.1f, Shade(wall, 0.76f), 0.3f);
                Box(0f, 0.9f, 1f, 0.93f, Shade(wall, 1.08f), 0.6f);
                Box(0f, 0.94f, 1f, 0.955f, Shade(wall, 0.72f), -0.4f);
                for (int s = 0; s < 12; s += 2) Box(s / 12f, 0.955f, (s + 1) / 12f, 1f, Shade(wall, 1.06f), 0.6f);       // a dogtooth course
                if (f == 0 && b == 0)
                {
                    Box(0.26f, 0f, 0.74f, 0.86f, Shade(wall, 0.84f), -0.3f);
                    Box(0.36f, 0f, 0.64f, 0.7f, Brown, -0.8f);
                }
                else if (b % 2 == 1)
                {
                    Box(0.31f, 0.28f, 0.69f, 0.84f, Shade(wall, 0.9f), -0.2f);
                    Window(0.37f, 0.34f, 0.63f, 0.76f, 2, Brown, new Color32(50, 54, 60, 255));
                }
            }

            private void Religious()
            {
                Color32 trim = Shade(wall, 0.88f);
                if (f == 0) Box(0f, 0f, 1f, 0.1f, trim, 0.4f);
                if (f == 0 && b == 0)
                {
                    Box(0.2f, 0f, 0.8f, 0.92f, trim, 0.5f);
                    Box(0.3f, 0f, 0.7f, 0.76f, Brown, -0.8f);
                    Box(0.495f, 0f, 0.505f, 0.76f, Shade(Brown, 0.6f), -0.9f);
                }
                else
                {
                    Box(0.3f, 0.08f, 0.7f, 0.94f, trim, 0.3f);
                    Window(0.37f, 0.14f, 0.63f, 0.74f, 1, White);
                    Window(0.41f, 0.74f, 0.59f, 0.86f, 1, White, null, false);
                }
                if (f == kit.Floors - 1) Box(0f, 0.95f, 1f, 1f, trim, 0.8f);
            }
        }
    }
}
