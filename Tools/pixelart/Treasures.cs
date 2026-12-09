using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;

// Recipes for every treasure sprite, plus the extra shape helpers they need.
// Sizes follow the dig wall: 22 px per wall cell (a 2x2 treasure is 44x44).
public static partial class PixelArt
{
    // ------------------------------------------------------------ palettes
    // outline, five shades dark->light, specular
    static readonly Color[] COPPER = Vivid(22, 0.8, 0.2, 0.8);
    static readonly Color[] GOLD = Vivid(46, 0.95, 0.22, 0.84);
    static readonly Color[] COIN = Vivid(42, 0.85, 0.24, 0.82);
    static readonly Color[] RUBY = Vivid(350, 0.9, 0.18, 0.78);
    static readonly Color[] EMERALD = Vivid(145, 0.75, 0.18, 0.78);
    static readonly Color[] DIAMOND = Vivid(190, 0.75, 0.3, 0.9);
    static readonly Color[] SAPPHIRE = Vivid(225, 0.85, 0.2, 0.78);
    static readonly Color[] AMETHYST = Vivid(275, 0.65, 0.2, 0.82);
    static readonly Color[] QUARTZ = Vivid(250, 0.3, 0.38, 0.95);
    static readonly Color[] GLOW = Vivid(188, 0.85, 0.22, 0.86);
    static readonly Color[] STONE = Vivid(25, 0.2, 0.18, 0.72);
    static readonly Color[] SILVER = Vivid(215, 0.18, 0.25, 0.93);
    static readonly Color[] BRONZE = Vivid(32, 0.55, 0.18, 0.78);
    static readonly Color[] FLAME = Vivid(40, 1.0, 0.38, 0.9);
    static readonly Color[] FOSSIL = Vivid(35, 0.42, 0.2, 0.84);
    static readonly Color[] OBSIDIAN = Vivid(270, 0.35, 0.08, 0.62);
    static readonly Color[] IRON = Vivid(230, 0.14, 0.13, 0.72);
    static readonly Color[] HEART = Vivid(15, 0.95, 0.2, 0.82);
    static readonly Color[] PARCHMENT = Vivid(40, 0.55, 0.36, 0.93);

    static readonly string[] STAR = { "..#..", ".###.", "#####", ".###.", ".#.#." };

    // ------------------------------------------------------------- masks

    public static bool[,] NewMask(int w, int h) { return new bool[w, h]; }

    public static void Ellipse(bool[,] m, double cx, double cy, double rx, double ry, bool value = true)
    {
        for (int y = 0; y < m.GetLength(1); y++)
            for (int x = 0; x < m.GetLength(0); x++)
            {
                double dx = (x + 0.5 - cx) / rx, dy = (y + 0.5 - cy) / ry;
                if (dx * dx + dy * dy <= 1.0) m[x, y] = value;
            }
    }

    public static void Poly(bool[,] m, PointF[] pts, bool value = true)
    {
        for (int y = 0; y < m.GetLength(1); y++)
            for (int x = 0; x < m.GetLength(0); x++)
                if (Inside(pts, x + 0.5, y + 0.5)) m[x, y] = value;
    }

    public static void Rect(bool[,] m, int x0, int y0, int w, int h, bool value = true)
    {
        for (int y = Math.Max(0, y0); y < Math.Min(m.GetLength(1), y0 + h); y++)
            for (int x = Math.Max(0, x0); x < Math.Min(m.GetLength(0), x0 + w); x++)
                m[x, y] = value;
    }

    // Distance (in pixels) from each inside pixel to the nearest outside one.
    static double[,] Distance(bool[,] m)
    {
        int w = m.GetLength(0), h = m.GetLength(1);
        var d = new double[w, h];
        const double INF = 1e9;
        Func<int, int, double> get = (x, y) => (x < 0 || y < 0 || x >= w || y >= h) ? 0 : d[x, y];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) d[x, y] = m[x, y] ? INF : 0;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (d[x, y] > 0)
                    d[x, y] = Math.Min(d[x, y], Math.Min(Math.Min(get(x - 1, y) + 1, get(x, y - 1) + 1), Math.Min(get(x - 1, y - 1) + 1.41, get(x + 1, y - 1) + 1.41)));
        for (int y = h - 1; y >= 0; y--)
            for (int x = w - 1; x >= 0; x--)
                if (d[x, y] > 0)
                    d[x, y] = Math.Min(d[x, y], Math.Min(Math.Min(get(x + 1, y) + 1, get(x, y + 1) + 1), Math.Min(get(x + 1, y + 1) + 1.41, get(x - 1, y + 1) + 1.41)));
        return d;
    }

    // Shades any silhouette as a rounded, lit lump: the edges curve away and
    // the upper-left faces catch the light. `cap` is how wide the rounded rim is.
    public static Bitmap ShadeMask(bool[,] m, Color[] ramp, double cap, double bias, double strength, int seed, double noise)
    {
        int w = m.GetLength(0), h = m.GetLength(1);
        var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        var d = Distance(m);
        var hgt = new double[w, h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                double t = Math.Min(d[x, y], cap) / cap;
                hgt[x, y] = Math.Sqrt(Math.Max(0, 1 - (1 - t) * (1 - t)));
            }
        Func<int, int, double> H = (x, y) => (x < 0 || y < 0 || x >= w || y >= h) ? 0 : hgt[x, y];
        double lx = -0.55, ly = -0.65, lz = 0.52;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (!m[x, y]) continue;
                double gx = (H(x + 1, y) - H(x - 1, y)) * 1.6, gy = (H(x, y + 1) - H(x, y - 1)) * 1.6;
                double nx = -gx, ny = -gy, nz = 1.0;
                double len = Math.Sqrt(nx * nx + ny * ny + nz * nz);
                double dot = (nx * lx + ny * ly + nz * lz) / len;
                double b = bias + strength * (dot - 0.52);
                b += (Hash(x / 2, y / 2, seed) - 0.5) * noise;
                bmp.SetPixel(x, y, Shade(ramp, b, x, y));
            }
        Outline(bmp, m, ramp[0]);
        return bmp;
    }

    // Draws `top` over `bottom` (both the same size).
    public static Bitmap Over(Bitmap bottom, Bitmap top)
    {
        using (var g = Graphics.FromImage(bottom))
        {
            g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceOver;
            g.DrawImageUnscaled(top, 0, 0);
        }
        return bottom;
    }

    // Soft glow around a sprite's silhouette.
    public static Bitmap Halo(Bitmap bmp, Color col, int radius)
    {
        int w = bmp.Width, h = bmp.Height;
        var solid = new bool[w, h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) solid[x, y] = bmp.GetPixel(x, y).A > 0;
        // Distance from each empty pixel to the nearest solid one (small radius,
        // so a direct search is fine; the image edge must not count as solid).
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (solid[x, y]) continue;
                double best = 1e9;
                for (int dy = -radius; dy <= radius; dy++)
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h || !solid[nx, ny]) continue;
                        best = Math.Min(best, Math.Sqrt(dx * dx + dy * dy));
                    }
                if (best <= radius)
                    bmp.SetPixel(x, y, Color.FromArgb((int)(110 * (1.0 - (best - 1) / radius)), col));
            }
        return bmp;
    }

    // A small metallic diamond-shaped glint/fleck, lit from the upper left.
    public static void Fleck(Bitmap bmp, int cx, int cy, int s, Color[] ramp)
    {
        for (int dy = -s; dy <= s; dy++)
            for (int dx = -s; dx <= s; dx++)
            {
                if (Math.Abs(dx) + Math.Abs(dy) > s) continue;
                int x = cx + dx, y = cy + dy;
                if (x < 0 || y < 0 || x >= bmp.Width || y >= bmp.Height || bmp.GetPixel(x, y).A == 0) continue;
                int tone = (dx + dy < 0) ? 5 : (dx + dy == 0 ? 4 : 2);
                if (Math.Abs(dx) + Math.Abs(dy) == s) tone = Math.Max(1, tone - 2);
                bmp.SetPixel(x, y, ramp[tone]);
            }
        if (s >= 1) bmp.SetPixel(cx - 1 + (s > 1 ? 0 : 1), cy - 1 + (s > 1 ? 0 : 1), ramp[ramp.Length - 1]);
    }

    // Hexagonal crystal prisms seen from the front. Each spec is
    // {x, baseY, halfWidth, height, lean}; later ones are drawn in front.
    public static Bitmap Crystals(int w, int h, double[][] specs, Color[] ramp, bool sparkle)
    {
        var facets = new List<Facet>();
        double sx = -1, sy = -1;
        foreach (var c in specs)
        {
            double x = c[0], by = c[1], hw = c[2], ht = c[3], lean = c[4];
            double tipH = hw * 1.3;
            double shoulderY = by - ht + tipH, tipY = by - ht;
            double f = (ht - tipH) / ht;   // how far up the shoulder is
            Func<double, double, PointF> at = (dx, yy) => P(x + dx + lean * (by - yy) / ht, yy);
            var bl = at(-hw, by); var bm1 = at(-hw / 3, by); var bm2 = at(hw / 3, by); var br = at(hw, by);
            var sl = at(-hw, shoulderY); var sm1 = at(-hw / 3, shoulderY); var sm2 = at(hw / 3, shoulderY); var sr = at(hw, shoulderY);
            var tip = at(0, tipY);
            facets.Add(new Facet { Pts = new[] { bl, bm1, sm1, sl }, B = 0.78 });
            facets.Add(new Facet { Pts = new[] { bm1, bm2, sm2, sm1 }, B = 0.55 });
            facets.Add(new Facet { Pts = new[] { bm2, br, sr, sm2 }, B = 0.26 });
            facets.Add(new Facet { Pts = new[] { sl, sm1, tip }, B = 0.95 });
            facets.Add(new Facet { Pts = new[] { sm1, sm2, tip }, B = 0.7 });
            facets.Add(new Facet { Pts = new[] { sm2, sr, tip }, B = 0.4 });
            // A thin edge highlight down the left face.
            var e0 = at(-hw / 3 - 0.4, by - 1); var e1 = at(-hw / 3 + 0.6, by - 1); var e2 = at(-hw / 3 + 0.6, shoulderY); var e3 = at(-hw / 3 - 0.4, shoulderY);
            facets.Add(new Facet { Pts = new[] { e0, e1, e2, e3 }, B = 0.9 });
            if (sx < 0 || hw * ht > 0) { var s = at(-hw * 0.55, shoulderY + 2); sx = s.X; sy = s.Y; }
        }
        Dither = false;
        var bmp = RenderFacets(w, h, facets, null, ramp, sparkle ? sx : -10, sparkle ? sy : -10);
        return bmp;
    }

    static double[] C(double x, double by, double hw, double ht, double lean) { return new[] { x, by, hw, ht, lean }; }

    // ------------------------------------------------------------ recipes

    public static string[] TreasureIds()
    {
        return new[] { "copper", "quartz", "coin", "silver", "lantern", "amethyst", "gold", "emerald", "ruby", "diamond",
                       "geode", "trilobite", "idol", "cluster", "sapphire", "meteorite", "heart", "page" };
    }

    public static Bitmap Treasure(string id)
    {
        OutlineWidth = 2;
        BigSpec = true;
        switch (id)
        {
            case "copper": Dither = true; return Blob(22, 22, 11.0, 11.5, 7.6, 6.2, 0.16, 7, COPPER);
            case "gold": Dither = true; return Blob(22, 22, 11.0, 11.0, 6.8, 6.6, 0.2, 21, GOLD);
            case "coin": Dither = true; return Coin(22, 8.4, STAR, COIN);
            case "ruby": Dither = false; return Brilliant(44, 44, 10, 17.5, 15.0, 0.5, RUBY);
            case "diamond": Dither = false; return Brilliant(44, 44, 12, 17.5, 17.5, 0.5, DIAMOND);
            case "sapphire": Dither = false; return Brilliant(44, 44, 14, 15.0, 18.0, 0.52, SAPPHIRE);
            case "emerald": Dither = false; return StepCut(44, 44, 13.0, 17.0, 5.0, 2, EMERALD);
            case "quartz": return Quartz();
            case "silver": return Silver();
            case "lantern": return Lantern();
            case "amethyst": return Amethyst();
            case "geode": return Geode();
            case "trilobite": return Trilobite();
            case "idol": return Idol();
            case "cluster": return GlowCrystal();
            case "meteorite": return StarIron();
            case "heart": return HeartStone();
            case "page": return Page();
        }
        throw new ArgumentException("No recipe for " + id);
    }

    static Bitmap Quartz()
    {
        var specs = new[] {
            C(5.5, 40, 3.0, 14, -2.5),
            C(16.5, 40, 2.6, 12, 2.0),
            C(11, 40, 5.0, 32, 0.6),
        };
        return Crystals(22, 44, specs, QUARTZ, true);
    }

    static Bitmap Silver()
    {
        Dither = true;
        var rock = Blob(44, 22, 22, 11.5, 18.5, 8.0, 0.14, 3, STONE);
        Fleck(rock, 13, 9, 2, SILVER);
        Fleck(rock, 22, 13, 3, SILVER);
        Fleck(rock, 31, 8, 2, SILVER);
        Fleck(rock, 35, 14, 1, SILVER);
        Fleck(rock, 9, 14, 1, SILVER);
        Fleck(rock, 27, 16, 1, SILVER);
        return rock;
    }

    static Bitmap Amethyst()
    {
        Dither = true;
        var baseRock = NewMask(44, 44);
        Ellipse(baseRock, 22, 36, 18, 5.5);
        var rock = ShadeMask(baseRock, STONE, 3.0, 0.42, 0.9, 5, 0.25);
        var specs = new[] {
            C(8, 38, 3.2, 12, -5),
            C(36, 38, 3.6, 14, 5),
            C(14, 37, 5.0, 22, -6),
            C(31, 37, 5.0, 24, 6),
            C(22, 36, 6.0, 31, 0),
        };
        return Over(rock, Crystals(44, 44, specs, AMETHYST, true));
    }

    static Bitmap GlowCrystal()
    {
        var specs = new[] {
            C(11, 38, 4.0, 16, -6),
            C(33, 38, 4.0, 18, 6),
            C(16, 39, 5.0, 26, -3),
            C(28, 39, 5.5, 28, 3.5),
            C(22, 39, 6.0, 34, 0),
        };
        var bmp = Crystals(44, 44, specs, GLOW, true);
        return Halo(bmp, Color.FromArgb(255, 102, 224, 244), 3);
    }

    static Bitmap Lantern(Color[] flameRamp = null, bool hollow = false)
    {
        var fl = flameRamp ?? FLAME;
        int keepWidth = OutlineWidth;
        OutlineWidth = 1;   // thin inner lines so the glass stays visible
        Dither = false;
        var glass = NewMask(22, 44);
        Rect(glass, 6, 15, 10, 19);
        var glow = ShadeMask(glass, fl, 3.0, 0.7, 0.6, 2, 0.05);
        // Flame in the middle.
        var flame = NewMask(22, 44);
        Ellipse(flame, 11, 26, 2.2, 4.5);
        if (!hollow)
            for (int y = 0; y < 44; y++) for (int x = 0; x < 22; x++) if (flame[x, y]) glow.SetPixel(x, y, fl[y < 25 ? 6 : 5]);

        var metal = NewMask(22, 44);
        Ellipse(metal, 11, 5.5, 5.5, 4.5);
        Ellipse(metal, 11, 5.5, 3.6, 2.7, false);        // handle ring
        Rect(metal, 9, 8, 4, 3);                          // knob
        Poly(metal, new[] { P(4, 16), P(7, 11), P(15, 11), P(18, 16) });   // cap
        Rect(metal, 5, 15, 2, 19);                        // side bars
        Rect(metal, 15, 15, 2, 19);
        if (!hollow) Rect(metal, 10, 15, 2, 19);          // middle bar (left out when something lives inside)
        Rect(metal, 4, 33, 14, 5);                        // base
        Rect(metal, 5, 38, 3, 2); Rect(metal, 14, 38, 3, 2);   // feet
        var frame = ShadeMask(metal, BRONZE, 1.6, 0.5, 1.0, 9, 0.12);
        OutlineWidth = keepWidth;
        return OuterOutline(Over(glow, frame));
    }

    static Bitmap Geode()
    {
        Dither = true;
        var bmp = Blob(22, 22, 11, 11.5, 8.2, 7.4, 0.14, 13, STONE);
        double cx = 11.5, cy = 11.5, rx = 4.6, ry = 3.9;
        for (int y = 0; y < 22; y++)
            for (int x = 0; x < 22; x++)
            {
                double dx = (x + 0.5 - cx) / rx, dy = (y + 0.5 - cy) / ry;
                double r = dx * dx + dy * dy;
                if (r > 1.35) continue;
                if (r > 1.0) { bmp.SetPixel(x, y, ColorTranslator.FromHtml("#e8e2d8")); continue; }   // agate rim
                // Inside the hollow the light falls on the far (lower-right) wall.
                double b = 0.3 + 0.35 * (dx + dy) + (Hash(x, y, 4) - 0.5) * 0.5;
                bmp.SetPixel(x, y, Shade(AMETHYST, b, x, y));
            }
        bmp.SetPixel(13, 13, AMETHYST[6]);
        bmp.SetPixel(10, 12, AMETHYST[5]);
        return bmp;
    }

    // oy/s shift and shrink it (the dapper one needs headroom for a hat).
    static Bitmap Trilobite(double oy = 0, double s = 1)
    {
        Dither = true;
        Func<double, double> Y = (y) => oy + y * s;
        var m = NewMask(44, 44);
        Ellipse(m, 22, Y(12), 16 * s, 7.5 * s);                               // head shield
        Poly(m, new[] { P(22 - 16 * s, Y(12)), P(22 - 18 * s, Y(22)), P(22 - 12 * s, Y(15)) });   // cheek spines
        Poly(m, new[] { P(22 + 16 * s, Y(12)), P(22 + 18 * s, Y(22)), P(22 + 12 * s, Y(15)) });
        Ellipse(m, 22, Y(24), 12 * s, 13 * s);                                // body
        Poly(m, new[] { P(22 - 10 * s, Y(31)), P(22 + 10 * s, Y(31)), P(22, Y(41)) });   // tail
        var bmp = ShadeMask(m, FOSSIL, 4.0, 0.5, 1.0, 17, 0.14);
        Color groove = FOSSIL[2], lit = FOSSIL[5];
        // Body segments, each with a lit lower edge.
        for (double yy = 17; yy <= 36; yy += 3)
        {
            int y = (int)Y(yy);
            for (int x = 0; x < 44; x++)
            {
                if (y < 0 || y >= 44 || !m[x, y] || !m[Math.Max(0, x - 1), y] || !m[Math.Min(43, x + 1), y]) continue;
                bmp.SetPixel(x, y, groove);
                if (y + 1 < 44 && m[x, y + 1]) bmp.SetPixel(x, y + 1, lit);
            }
        }
        // Two grooves either side of the raised middle lobe.
        foreach (int gx in new[] { (int)(22 - 5 * s), (int)(22 + 5 * s) })
            for (int y = (int)Y(7); y <= (int)Y(37) && y < 44; y++)
                if (m[gx, y]) { bmp.SetPixel(gx, y, groove); if (m[gx + 1, y]) bmp.SetPixel(gx + 1, y, lit); }
        // Eyes.
        int ey = (int)Y(10);
        foreach (int ex in new[] { (int)(22 - 9 * s), (int)(22 + 8 * s) }) { bmp.SetPixel(ex, ey, INK); bmp.SetPixel(ex + 1, ey, INK); bmp.SetPixel(ex, ey - 1, lit); }
        return bmp;
    }

    static Bitmap Idol()
    {
        Dither = false;
        var m = NewMask(22, 44);
        Ellipse(m, 11, 9, 5.5, 6.2);                       // head
        Rect(m, 9, 14, 4, 4);                              // neck
        Poly(m, new[] { P(5, 18), P(17, 18), P(18.5, 37), P(3.5, 37) });   // robe
        Ellipse(m, 4.5, 24, 2.4, 5);                       // arms
        Ellipse(m, 17.5, 24, 2.4, 5);
        Rect(m, 2, 37, 18, 5);                             // plinth
        var bmp = ShadeMask(m, OBSIDIAN, 2.5, 0.45, 1.3, 3, 0.06);
        Color eye = ColorTranslator.FromHtml("#ff5ad8"), eyeGlow = Color.FromArgb(255, 160, 60, 150);
        bmp.SetPixel(8, 9, eye); bmp.SetPixel(9, 9, eyeGlow);
        bmp.SetPixel(13, 9, eye); bmp.SetPixel(12, 9, eyeGlow);
        // A glowing rune on the chest.
        foreach (var p in new[] { new[] { 11, 23 }, new[] { 10, 24 }, new[] { 12, 24 }, new[] { 11, 25 }, new[] { 11, 26 } })
            bmp.SetPixel(p[0], p[1], eye);
        // Glossy streak.
        for (int y = 20; y < 33; y++) bmp.SetPixel(7, y, OBSIDIAN[5]);
        return bmp;
    }

    static Bitmap StarIron()
    {
        Dither = true;
        var bmp = Blob(44, 44, 22, 23, 17.5, 15.5, 0.24, 31, IRON);
        // Pits: a dark hollow with a lit far rim.
        foreach (var pit in new[] { new[] { 16.0, 18, 3.2 }, new[] { 28.0, 27, 2.6 }, new[] { 20.0, 31, 2.0 }, new[] { 31.0, 15, 1.8 } })
            for (int y = 0; y < 44; y++)
                for (int x = 0; x < 44; x++)
                {
                    if (bmp.GetPixel(x, y).A == 0 || bmp.GetPixel(x, y) == IRON[0]) continue;
                    double dx = x + 0.5 - pit[0], dy = y + 0.5 - pit[1];
                    double d = Math.Sqrt(dx * dx + dy * dy);
                    if (d > pit[2]) continue;
                    bool farRim = d > pit[2] - 1.0 && dx + dy > 0;
                    bmp.SetPixel(x, y, farRim ? IRON[4] : IRON[1]);
                }
        var ice = Ramp("0b1a33", "1c3666", "3a64a8", "6f9fe0", "a9cfff", "dff0ff", "ffffff");
        Fleck(bmp, 25, 20, 2, ice);
        Fleck(bmp, 13, 27, 1, ice);
        Fleck(bmp, 33, 31, 1, ice);
        Fleck(bmp, 22, 11, 1, ice);
        return bmp;
    }

    static Bitmap HeartStone()
    {
        Dither = false;
        var bmp = Brilliant(66, 66, 16, 27.0, 26.0, 0.5, HEART);
        // A molten core shining through the table.
        for (int y = 0; y < 66; y++)
            for (int x = 0; x < 66; x++)
            {
                double dx = x + 0.5 - 33, dy = y + 0.5 - 33;
                double d = Math.Sqrt(dx * dx + dy * dy);
                if (d > 8.5) continue;
                var baseC = bmp.GetPixel(x, y);
                double t = 1.0 - d / 8.5;
                var core = HEART[d < 3.5 ? 6 : d < 6 ? 5 : 4];
                bmp.SetPixel(x, y, Color.FromArgb(255,
                    (int)(baseC.R + (core.R - baseC.R) * Math.Min(1, t * 1.6)),
                    (int)(baseC.G + (core.G - baseC.G) * Math.Min(1, t * 1.6)),
                    (int)(baseC.B + (core.B - baseC.B) * Math.Min(1, t * 1.6))));
            }
        return Halo(bmp, Color.FromArgb(255, 255, 120, 50), 3);
    }

    static Bitmap Page()
    {
        Dither = false;
        var m = NewMask(22, 22);
        Poly(m, new[] { P(4, 3), P(15, 2), P(18, 5), P(18.5, 19), P(5, 20) });
        var bmp = ShadeMask(m, PARCHMENT, 2.0, 0.62, 0.5, 8, 0.12);
        // Folded corner.
        bmp.SetPixel(15, 3, PARCHMENT[2]); bmp.SetPixel(16, 4, PARCHMENT[2]); bmp.SetPixel(15, 4, PARCHMENT[5]);
        // Lines of handwriting with gaps between words.
        Color ink = ColorTranslator.FromHtml("#4a3828");
        for (int row = 0; row < 4; row++)
        {
            int y = 7 + row * 3;
            for (int x = 7; x <= 15; x++)
                if (m[x, y] && Hash(x, row, 9) > 0.22 && !(row == 3 && x > 12)) bmp.SetPixel(x, y, ink);
        }
        return bmp;
    }
}

public static partial class PixelArt
{
    // Adds the extra outer ring of a chunky outline around a finished sprite
    // (for sprites built from parts with thin inner lines).
    public static Bitmap OuterOutline(Bitmap bmp)
    {
        if (OutlineWidth < 2) return bmp;
        int w = bmp.Width, h = bmp.Height;
        var m = new bool[w, h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) m[x, y] = bmp.GetPixel(x, y).A > 0;
        int keep = OutlineWidth;
        OutlineWidth = 1;
        Outline(bmp, m, INK);
        OutlineWidth = keep;
        return bmp;
    }
}
