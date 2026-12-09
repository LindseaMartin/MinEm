using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;

// Style experiments: vivid hue-shifted palettes, chunky outlines, faces and
// story-driven shapes. Used to compare directions before redoing the set.
public static partial class PixelArt
{
    // One shared outline colour ties every sprite together.
    public static Color INK { get { return ColorTranslator.FromHtml("#1b0f24"); } }

    static Color Hsl(double h, double s, double l)
    {
        h = ((h % 360) + 360) % 360 / 360.0;
        Func<double, double, double, double> hue = (p, q, t) =>
        {
            if (t < 0) t += 1; if (t > 1) t -= 1;
            if (t < 1.0 / 6) return p + (q - p) * 6 * t;
            if (t < 0.5) return q;
            if (t < 2.0 / 3) return p + (q - p) * (2.0 / 3 - t) * 6;
            return p;
        };
        double qq = l < 0.5 ? l * (1 + s) : l + s - l * s, pp = 2 * l - qq;
        return Color.FromArgb(255, (int)(255 * hue(pp, qq, h + 1.0 / 3)), (int)(255 * hue(pp, qq, h)), (int)(255 * hue(pp, qq, h - 1.0 / 3)));
    }

    static double LerpHue(double a, double b, double t)
    {
        double d = ((b - a + 540) % 360) - 180;
        return a + d * t;
    }

    // A punchy ramp: shadows drift towards purple, highlights towards warm
    // yellow, saturation peaks in the mid-tones. Lightness range is tunable.
    public static Color[] Vivid(double hue, double sat, double lo = 0.2, double hi = 0.8)
    {
        var r = new Color[7];
        r[0] = INK;
        for (int i = 0; i < 5; i++)
        {
            double t = i / 4.0;
            double h = t < 0.5 ? LerpHue(hue, 275, (0.5 - t) * 0.7) : LerpHue(hue, 52, (t - 0.5) * 0.6);
            double s = Math.Min(1, sat * (1.15 - Math.Abs(t - 0.5) * 0.5));
            r[1 + i] = Hsl(h, s, lo + (hi - lo) * t);
        }
        r[6] = Hsl(LerpHue(hue, 52, 0.5), 0.6, 0.96);
        return r;
    }

    // Little face: eyes with a shine, a smile and rosy cheeks.
    public static void Face(Bitmap bmp, int cx, int cy, int size)
    {
        Color dark = INK, white = Color.White, blush = Color.FromArgb(150, 255, 110, 150);
        int gap = size == 1 ? 2 : 4;
        int eh = size == 1 ? 2 : 3, ew = size == 1 ? 1 : 2;
        foreach (int side in new[] { -1, 1 })
        {
            int ex = cx + side * gap - (side < 0 ? ew - 1 : 0);
            for (int y = 0; y < eh; y++) for (int x = 0; x < ew; x++) bmp.SetPixel(ex + x, cy + y, dark);
            bmp.SetPixel(ex, cy, white);
            int bx = cx + side * (gap + ew + (size == 1 ? 0 : 1));
            bmp.SetPixel(bx, cy + eh, blush);
            if (size > 1) bmp.SetPixel(bx + side, cy + eh, blush);
        }
        int my = cy + eh + 1;
        if (size == 1)
        {
            bmp.SetPixel(cx - 1, my, dark); bmp.SetPixel(cx + 1, my, dark); bmp.SetPixel(cx, my + 1, dark);
        }
        else
        {
            bmp.SetPixel(cx - 2, my, dark); bmp.SetPixel(cx + 2, my, dark);
            for (int x = -1; x <= 1; x++) bmp.SetPixel(cx + x, my + 1, dark);
        }
    }

    // Radial facets on any outline (used for the heart-cut ruby).
    public static Bitmap FacetedOutline(int w, int h, PointF[] outer, double cx, double cy, double tableScale, Color[] ramp)
    {
        var facets = new List<Facet>();
        int n = outer.Length;
        var table = new PointF[n];
        for (int i = 0; i < n; i++) table[i] = P(cx + (outer[i].X - cx) * tableScale, cy + (outer[i].Y - cy) * tableScale);
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            var quad = new[] { table[i], outer[i], outer[j], table[j] };
            double alt = i % 2 == 0 ? 1.0 : 0.82;
            facets.Add(new Facet { Pts = quad, B = 0.1 + 0.85 * Light(cx, cy, quad) * alt });
        }
        facets.Add(new Facet { Pts = table, B = 0.62 });
        return RenderFacets(w, h, facets, outer, ramp, cx - (cx - outer[0].X) * 0.2 - 6, cy - 6);
    }

    static Bitmap Shift(Bitmap src, int w, int h, int ox, int oy)
    {
        var b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(b)) g.DrawImageUnscaled(src, ox, oy);
        return b;
    }

    static readonly string[] SKULL = { ".###.", "#####", "#.#.#", "#####", ".#.#." };

    public static string[] StyleNames() { return new[] { "Bold", "Cute", "Quirky" }; }

    public static Bitmap[] StyleRow(string style)
    {
        OutlineWidth = 2;
        BigSpec = true;
        var gold = Vivid(46, 0.95, 0.22, 0.84); gold[0] = INK;
        var coin = Vivid(42, 0.85, 0.24, 0.82);
        var ruby = Vivid(350, 0.9, 0.18, 0.78);
        var diamond = Vivid(190, 0.75, 0.3, 0.9);
        var result = new List<Bitmap>();
        if (style == "Quirky")
        {
            // Gold tooth
            var tooth = NewMask(22, 22);
            Ellipse(tooth, 11, 8, 6.5, 5.5);
            Rect(tooth, 5, 8, 12, 4);
            Poly(tooth, new[] { P(5, 11), P(10.5, 11), P(9.5, 18), P(7, 19) });
            Poly(tooth, new[] { P(11.5, 11), P(17, 11), P(15, 19), P(12.5, 18) });
            Dither = false;
            var t = ShadeMask(tooth, gold, 2.5, 0.55, 1.1, 1, 0.05);
            Spec(t, tooth, 7, 5, gold[6]);
            result.Add(t);
            // Pirate coin
            Dither = true;
            result.Add(Coin(22, 8.4, SKULL, coin));
            // Heart-cut ruby
            Dither = false;
            var pts = new List<PointF>();
            for (int i = 0; i < 20; i++)
            {
                double a = i * 2 * Math.PI / 20;
                double x = 16 * Math.Pow(Math.Sin(a), 3);
                double y = -(13 * Math.Cos(a) - 5 * Math.Cos(2 * a) - 2 * Math.Cos(3 * a) - Math.Cos(4 * a));
                pts.Add(P(22 + x * 1.08, 21 + y * 1.08));
            }
            result.Add(FacetedOutline(44, 44, pts.ToArray(), 22, 21, 0.45, ruby));
            // Diamond ring
            var band = NewMask(44, 44);
            Ellipse(band, 22, 30, 13.5, 10);
            Ellipse(band, 22, 30, 9.5, 6.5, false);
            var ring = ShadeMask(band, gold, 2.0, 0.5, 1.2, 2, 0.04);
            var stone = Shift(Brilliant(26, 26, 10, 9.5, 8.5, 0.5, diamond), 44, 44, 9, 5);
            // Little claws holding the stone.
            foreach (var px in new[] { 14, 29 }) { ring.SetPixel(px, 20, gold[4]); ring.SetPixel(px, 21, gold[3]); }
            result.Add(Over(ring, stone));
        }
        else
        {
            Dither = true;
            var nug = Blob(22, 22, 11.0, 11.5, 7.6, 7.0, 0.18, 21, gold);
            Dither = true;
            var c = Coin(22, 8.4, STAR, coin);
            Dither = false;
            var r = Brilliant(44, 44, 10, 17.5, 15.5, 0.5, ruby);
            var d = Brilliant(44, 44, 12, 17, 17, 0.5, diamond);
            if (style == "Cute")
            {
                Face(nug, 11, 11, 1);
                c = Coin(22, 8.4, new[] { "....." }, coin);
                Face(c, 11, 10, 1);
                Face(r, 22, 21, 2);
                Face(d, 22, 21, 2);
            }
            result.AddRange(new[] { nug, c, r, d });
        }
        OutlineWidth = 1;
        BigSpec = false;
        return result.ToArray();
    }

    // Rows of styles on one sheet: one row per style.
    public static void StyleSheet(string path, int scale)
    {
        var names = StyleNames();
        var rows = new List<Bitmap[]>();
        foreach (var n in names) rows.Add(StyleRow(n));
        int pad = 22, cell = 44 * scale, labelW = 150;
        int W = labelW + pad + rows[0].Length * (cell + pad), H = pad + rows.Count * (cell + pad);
        using (var sheet = new Bitmap(W, H))
        using (var g = Graphics.FromImage(sheet))
        {
            g.Clear(ColorTranslator.FromHtml("#2a211c"));
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
            using (var font = new Font("Segoe UI", 20, FontStyle.Bold))
                for (int r = 0; r < rows.Count; r++)
                {
                    int y = pad + r * (cell + pad);
                    g.DrawString(names[r], font, Brushes.Wheat, 18, y + cell / 2 - 16);
                    for (int i = 0; i < rows[r].Length; i++)
                    {
                        var s = rows[r][i];
                        int sw = s.Width * scale, sh = s.Height * scale;
                        int x = labelW + pad + i * (cell + pad);
                        g.DrawImage(s, new Rectangle(x + (cell - sw) / 2, y + (cell - sh) / 2, sw, sh));
                    }
                }
            sheet.Save(path, ImageFormat.Png);
        }
    }
}
