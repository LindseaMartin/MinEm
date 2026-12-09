using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;

// Tiny procedural pixel-art renderer: lit blobs (nuggets), coins and
// faceted gems, quantised to a colour ramp with a 1px outline.
public static partial class PixelArt
{
    // ramp[0] = outline, ramp[1..n-2] = shades dark->light, ramp[n-1] = specular
    public static Color[] Ramp(params string[] hex)
    {
        var r = new Color[hex.Length];
        for (int i = 0; i < hex.Length; i++) r[i] = ColorTranslator.FromHtml("#" + hex[i]);
        return r;
    }

    static readonly int[,] Bayer = { { 0, 2 }, { 3, 1 } };

    // Pick a shade from a 0..1 brightness, with 2x2 ordered dithering between steps.
    public static bool Dither = true;

    public static Color Shade(Color[] ramp, double b, int x, int y)
    {
        int shades = ramp.Length - 2;              // usable shade slots 1..n-2
        double v = Math.Max(0, Math.Min(0.999, b)) * shades;
        int lo = (int)Math.Floor(v);
        double frac = v - lo;
        double threshold = (Bayer[y & 1, x & 1] + 0.5) / 4.0;
        // Only dither in the middle of a step, keep bands mostly clean.
        if (Dither && frac > 0.42 && frac < 0.58 && frac > threshold) lo = Math.Min(lo + 1, shades - 1);
        else if (frac >= 0.58) lo = Math.Min(lo + 1, shades - 1);
        return ramp[1 + lo];
    }

    public static int OutlineWidth = 1;   // 2 = chunky outline
    public static bool BigSpec = false;    // larger shine highlights

    public static void Outline(Bitmap bmp, bool[,] mask, Color outline)
    {
        OutlinePass(bmp, mask, outline);
        if (OutlineWidth < 2) return;
        int ow = bmp.Width, oh = bmp.Height;
        var grown = new bool[ow, oh];
        for (int y = 0; y < oh; y++) for (int x = 0; x < ow; x++) grown[x, y] = mask[x, y] || bmp.GetPixel(x, y).ToArgb() == outline.ToArgb();
        OutlinePass(bmp, grown, outline);
    }

    static void OutlinePass(Bitmap bmp, bool[,] mask, Color outline)
    {
        int w = bmp.Width, h = bmp.Height;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (mask[x, y]) continue;
                bool edge = false;
                for (int d = 0; d < 4; d++)
                {
                    int nx = x + (d == 0 ? 1 : d == 1 ? -1 : 0), ny = y + (d == 2 ? 1 : d == 3 ? -1 : 0);
                    if (nx >= 0 && ny >= 0 && nx < w && ny < h && mask[nx, ny]) edge = true;
                }
                if (edge) bmp.SetPixel(x, y, outline);
            }
    }

    public static double Hash(int x, int y, int seed)
    {
        uint n = (uint)(x * 374761393 + y * 668265263 + seed * 982451653);
        n = (n ^ (n >> 13)) * 1274126177;
        return ((n ^ (n >> 16)) & 0xffff) / 65535.0;
    }

    // A lumpy, lit nugget.
    public static Bitmap Blob(int w, int h, double cx, double cy, double rx, double ry, double bump, int seed, Color[] ramp)
    {
        var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        var mask = new bool[w, h];
        var rnd = new Random(seed);
        double p1 = rnd.NextDouble() * 6.28, p2 = rnd.NextDouble() * 6.28, p3 = rnd.NextDouble() * 6.28;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                double dx = (x + 0.5 - cx) / rx, dy = (y + 0.5 - cy) / ry;
                double a = Math.Atan2(dy, dx);
                double r = 1.0 + bump * (0.5 * Math.Sin(2 * a + p1) + 0.3 * Math.Sin(3 * a + p2) + 0.2 * Math.Sin(5 * a + p3));
                if (dx * dx + dy * dy <= r * r) mask[x, y] = true;
            }
        // Light from the upper left, a little towards the viewer.
        double lx = -0.55, ly = -0.65, lz = 0.52;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (!mask[x, y]) continue;
                double nx = (x + 0.5 - cx) / rx, ny = (y + 0.5 - cy) / ry;
                double nn = nx * nx + ny * ny;
                double nz = Math.Sqrt(Math.Max(0.05, 1.2 - nn));
                double len = Math.Sqrt(nx * nx + ny * ny + nz * nz);
                double b = (nx * lx + ny * ly + nz * lz) / len;
                b = 0.4 + 0.62 * b;
                // Lumpy surface: small dents and bumps.
                b += (Hash(x / 2, y / 2, seed) - 0.5) * 0.28;
                bmp.SetPixel(x, y, Shade(ramp, b, x, y));
            }
        Outline(bmp, mask, ramp[0]);
        Spec(bmp, mask, cx - rx * 0.35, cy - ry * 0.4, ramp[ramp.Length - 1]);
        return bmp;
    }

    static void Spec(Bitmap bmp, bool[,] mask, double sx, double sy, Color spec)
    {
        int x = (int)Math.Round(sx), y = (int)Math.Round(sy);
        Put(bmp, mask, x, y, spec);
        Put(bmp, mask, x + 1, y, spec);
        Put(bmp, mask, x, y + 1, Color.FromArgb(200, spec));
        if (BigSpec)
        {
            Put(bmp, mask, x + 1, y + 1, spec);
            Put(bmp, mask, x + 2, y, Color.FromArgb(200, spec));
            Put(bmp, mask, x - 1, y + 2, Color.FromArgb(160, spec));
        }
    }

    public static void Put(Bitmap bmp, bool[,] mask, int x, int y, Color c)
    {
        if (x >= 0 && y >= 0 && x < bmp.Width && y < bmp.Height && mask[x, y]) bmp.SetPixel(x, y, c);
    }

    // A coin: lit rim and face, with a raised emblem.
    public static Bitmap Coin(int size, double radius, string[] emblem, Color[] ramp)
    {
        var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        var mask = new bool[size, size];
        double c = size / 2.0;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                double dx = x + 0.5 - c, dy = y + 0.5 - c;
                double d = Math.Sqrt(dx * dx + dy * dy);
                if (d > radius) continue;
                mask[x, y] = true;
                double ang = Math.Atan2(dy, dx);
                double toward = Math.Cos(ang - Math.Atan2(-1, -1));   // 1 = upper left
                double b;
                if (d > radius - 2.0) b = 0.5 + 0.42 * toward;            // rim: bevel catches light
                else if (d > radius - 3.0) b = 0.42 - 0.3 * toward;        // inner lip: shadowed opposite
                else b = 0.58 - 0.12 * (dx + dy) / radius;                 // face: gentle gradient
                bmp.SetPixel(x, y, Shade(ramp, b, x, y));
            }
        // Raised emblem: light top-left edges, dark bottom-right edges.
        int eh = emblem.Length, ew = emblem[0].Length;
        int ox = (int)Math.Round(c - ew / 2.0), oy = (int)Math.Round(c - eh / 2.0);
        for (int ey = 0; ey < eh; ey++)
            for (int ex = 0; ex < ew; ex++)
            {
                if (emblem[ey][ex] != '#') continue;
                // Engraved: a dark groove with a lit lower edge.
                bmp.SetPixel(ox + ex, oy + ey, ramp[2]);
                bool below = ey + 1 >= eh || emblem[ey + 1][ex] != '#';
                if (below) bmp.SetPixel(ox + ex, oy + ey + 1, ramp[ramp.Length - 2]);
            }
        Outline(bmp, mask, ramp[0]);
        Spec(bmp, mask, c - radius * 0.55, c - radius * 0.55, ramp[ramp.Length - 1]);
        return bmp;
    }

    // --- Gems ---------------------------------------------------------------

    public struct Facet { public PointF[] Pts; public double B; }

    public static bool Inside(PointF[] poly, double x, double y)
    {
        bool c = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            if (((poly[i].Y > y) != (poly[j].Y > y)) &&
                (x < (poly[j].X - poly[i].X) * (y - poly[i].Y) / (poly[j].Y - poly[i].Y) + poly[i].X))
                c = !c;
        }
        return c;
    }

    public static double Light(double cx, double cy, PointF[] pts)
    {
        double mx = 0, my = 0;
        foreach (var p in pts) { mx += p.X; my += p.Y; }
        mx = mx / pts.Length - cx; my = my / pts.Length - cy;
        double len = Math.Sqrt(mx * mx + my * my);
        if (len < 0.001) return 0.75;
        return 0.5 + 0.5 * ((-mx - my) / (len * Math.Sqrt(2)));
    }

    public static Bitmap RenderFacets(int w, int h, List<Facet> facets, PointF[] outer, Color[] ramp, double sparkleX, double sparkleY)
    {
        var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        var mask = new bool[w, h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                double px = x + 0.5, py = y + 0.5;
                double b = -1;
                foreach (var f in facets) if (Inside(f.Pts, px, py)) b = f.B;
                if (outer != null ? !Inside(outer, px, py) : b < 0) continue;
                if (b < 0) b = 0.5;
                mask[x, y] = true;
                bmp.SetPixel(x, y, Shade(ramp, b, x, y));
            }
        Outline(bmp, mask, ramp[0]);
        // A four-point twinkle.
        int sx = (int)sparkleX, sy = (int)sparkleY;
        Color spec = ramp[ramp.Length - 1];
        Put(bmp, mask, sx, sy, spec);
        Put(bmp, mask, sx - 1, sy, spec); Put(bmp, mask, sx + 1, sy, spec);
        Put(bmp, mask, sx, sy - 1, spec); Put(bmp, mask, sx, sy + 1, spec);
        Put(bmp, mask, sx - 2, sy, Color.FromArgb(150, spec)); Put(bmp, mask, sx + 2, sy, Color.FromArgb(150, spec));
        Put(bmp, mask, sx, sy - 2, Color.FromArgb(150, spec)); Put(bmp, mask, sx, sy + 2, Color.FromArgb(150, spec));
        return bmp;
    }

    public static PointF P(double x, double y) { return new PointF((float)x, (float)y); }

    // Round/oval brilliant seen from above: table, star and girdle facets.
    public static Bitmap Brilliant(int w, int h, int sides, double rx, double ry, double table, Color[] ramp)
    {
        double cx = w / 2.0, cy = h / 2.0;
        var outer = new PointF[sides];
        var tab = new PointF[sides];
        for (int i = 0; i < sides; i++)
        {
            double a1 = (i + 0.5) * 2 * Math.PI / sides - Math.PI / 2;
            double a2 = i * 2 * Math.PI / sides - Math.PI / 2;
            outer[i] = P(cx + Math.Cos(a1) * rx, cy + Math.Sin(a1) * ry);
            tab[i] = P(cx + Math.Cos(a2) * rx * table, cy + Math.Sin(a2) * ry * table);
        }
        var facets = new List<Facet>();
        for (int i = 0; i < sides; i++)
        {
            var o0 = outer[(i - 1 + sides) % sides]; var o1 = outer[i];
            var t0 = tab[i]; var t1 = tab[(i + 1) % sides];
            var star = new[] { t0, o1, t1 };
            var girdle = new[] { t0, o0, o1 };
            double alt = (i % 2 == 0) ? 1.0 : 0.8;   // alternating facets catch light differently
            facets.Add(new Facet { Pts = girdle, B = 0.08 + 0.72 * Light(cx, cy, girdle) * alt });
            facets.Add(new Facet { Pts = star, B = 0.2 + 0.78 * Light(cx, cy, star) * (1.8 - alt) * 0.9 });
        }
        facets.Add(new Facet { Pts = tab, B = 0.58 });
        // A diagonal glint across the table.
        facets.Add(new Facet { Pts = new[] { P(cx - rx * table * 0.7, cy - ry * table * 0.1), P(cx - rx * table * 0.1, cy - ry * table * 0.7),
                                             P(cx + rx * table * 0.05, cy - ry * table * 0.5), P(cx - rx * table * 0.5, cy + ry * table * 0.05) }, B = 0.92 });
        return RenderFacets(w, h, facets, outer, ramp, cx - rx * 0.45, cy - ry * 0.5);
    }

    // Emerald (step) cut: a rectangle with clipped corners and stepped rings.
    public static Bitmap StepCut(int w, int h, double hw, double hh, double clip, int rings, Color[] ramp)
    {
        double cx = w / 2.0, cy = h / 2.0;
        Func<double, PointF[]> oct = (s) => new[] {
            P(cx - hw * s + clip * s, cy - hh * s), P(cx + hw * s - clip * s, cy - hh * s),
            P(cx + hw * s, cy - hh * s + clip * s), P(cx + hw * s, cy + hh * s - clip * s),
            P(cx + hw * s - clip * s, cy + hh * s), P(cx - hw * s + clip * s, cy + hh * s),
            P(cx - hw * s, cy + hh * s - clip * s), P(cx - hw * s, cy - hh * s + clip * s) };
        var outer = oct(1.0);
        var facets = new List<Facet>();
        for (int r = 0; r < rings; r++)
        {
            double s0 = 1.0 - r * (0.55 / rings), s1 = 1.0 - (r + 1) * (0.55 / rings);
            var a = oct(s0); var b = oct(s1);
            for (int i = 0; i < 8; i++)
            {
                int j = (i + 1) % 8;
                var quad = new[] { a[i], a[j], b[j], b[i] };
                // Alternate rings a touch lighter/darker for the "steps".
                double light = Math.Max(0.24, 0.1 + 0.85 * Light(cx, cy, quad) + (r % 2 == 0 ? 0.03 : -0.03));
                facets.Add(new Facet { Pts = quad, B = light });
            }
        }
        var table = oct(1.0 - 0.55);
        facets.Add(new Facet { Pts = table, B = 0.55 });
        facets.Add(new Facet { Pts = new[] { P(cx - hw * 0.4, cy - hh * 0.05), P(cx - hw * 0.05, cy - hh * 0.4),
                                             P(cx + hw * 0.08, cy - hh * 0.32), P(cx - hw * 0.32, cy + hh * 0.08) }, B = 0.85 });
        return RenderFacets(w, h, facets, outer, ramp, cx - hw * 0.6, cy - hh * 0.62);
    }

    // Lays sprites out on a dark sheet, scaled up, with labels.
    public static void Sheet(string path, Bitmap[] sprites, string[] labels, int scale)
    {
        int pad = 24, cellW = 0, cellH = 0;
        foreach (var s in sprites) { cellW = Math.Max(cellW, s.Width * scale); cellH = Math.Max(cellH, s.Height * scale); }
        int W = pad + sprites.Length * (cellW + pad), H = cellH + pad * 3;
        using (var sheet = new Bitmap(W, H))
        using (var g = Graphics.FromImage(sheet))
        {
            g.Clear(ColorTranslator.FromHtml("#2a211c"));
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
            using (var font = new Font("Segoe UI", 11))
                for (int i = 0; i < sprites.Length; i++)
                {
                    int x = pad + i * (cellW + pad);
                    int sw = sprites[i].Width * scale, sh = sprites[i].Height * scale;
                    g.DrawImage(sprites[i], new Rectangle(x + (cellW - sw) / 2, pad + (cellH - sh) / 2, sw, sh));
                    g.DrawString(labels[i], font, Brushes.Wheat, x, pad + cellH + 6);
                }
            sheet.Save(path, ImageFormat.Png);
        }
    }
}
