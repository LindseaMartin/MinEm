using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;

// Dig wall stone, icons and mine objects, in the same Bold style as the
// treasures. Saved to Art/dig, Art/icons and Art/props by make_art.ps1.
public static partial class PixelArt
{
    // ------------------------------------------------------------ helpers

    // Smooth value noise in 0..1 (cell size `scale` pixels).
    static double Noise(double x, double y, double scale, int seed)
    {
        x /= scale; y /= scale;
        int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
        double fx = x - x0, fy = y - y0;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        double a = Hash(x0, y0, seed), b = Hash(x0 + 1, y0, seed), c = Hash(x0, y0 + 1, seed), d = Hash(x0 + 1, y0 + 1, seed);
        return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy;
    }

    static void Line(Bitmap bmp, int x0, int y0, int x1, int y1, Color c)
    {
        int dx = Math.Abs(x1 - x0), dy = -Math.Abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, err = dx + dy;
        while (true)
        {
            if (x0 >= 0 && y0 >= 0 && x0 < bmp.Width && y0 < bmp.Height) bmp.SetPixel(x0, y0, c);
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x0 += sx; }
            if (e2 <= dx) { err += dx; y0 += sy; }
        }
    }

    static void LineMask(bool[,] m, double x0, double y0, double x1, double y1, double width)
    {
        int w = m.GetLength(0), h = m.GetLength(1);
        double vx = x1 - x0, vy = y1 - y0, len2 = vx * vx + vy * vy;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                double px = x + 0.5 - x0, py = y + 0.5 - y0;
                double t = Math.Max(0, Math.Min(1, (px * vx + py * vy) / len2));
                double dx = px - vx * t, dy = py - vy * t;
                if (dx * dx + dy * dy <= width * width / 4) m[x, y] = true;
            }
    }

    static Bitmap Blank(int w, int h) { return new Bitmap(w, h, PixelFormat.Format32bppArgb); }

    // ------------------------------------------------------- dig wall stone

    static readonly Color[] SOIL_TAN = Vivid(36, 0.5, 0.32, 0.84);
    static readonly Color[] SOIL_DARK = Vivid(16, 0.38, 0.13, 0.5);
    static readonly Color[] ROCK = Vivid(220, 0.12, 0.2, 0.66);
    static readonly Color[] BACKWALL = Vivid(285, 0.18, 0.06, 0.32);

    // One chunky 22x22 block: textured face, lit top-left bevel, shadowed
    // bottom-right edge. layer: "tan", "dark" or "rock".
    public static Bitmap StoneTile(string layer, int variant)
    {
        const int S = 22;
        var ramp = layer == "tan" ? SOIL_TAN : layer == "dark" ? SOIL_DARK : ROCK;
        int seed = (layer == "tan" ? 100 : layer == "dark" ? 200 : 300) + variant * 17;
        var bmp = Blank(S, S);
        var rnd = new Random(seed);
        var lift = new double[S, S];   // extra brightness from pebbles / facets

        if (layer == "rock")
        {
            // Angular facets: split the face along two random lines.
            double a1 = rnd.NextDouble() * Math.PI, a2 = rnd.NextDouble() * Math.PI;
            double o1 = rnd.Next(7, 15), o2 = rnd.Next(7, 15);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    double s1 = (x - 11) * Math.Cos(a1) + (y - 11) * Math.Sin(a1) - (o1 - 11);
                    double s2 = (x - 11) * Math.Cos(a2) + (y - 11) * Math.Sin(a2) - (o2 - 11);
                    lift[x, y] = (s1 > 0 ? 0.08 : -0.06) + (s2 > 0 ? 0.05 : -0.05);
                }
        }
        else
        {
            // Pebbles: small lit lumps.
            int count = layer == "tan" ? 4 : 3;
            for (int i = 0; i < count; i++)
            {
                double px = rnd.Next(4, 18), py = rnd.Next(4, 18), r = 1.2 + rnd.NextDouble() * 1.4;
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        double dx = x + 0.5 - px, dy = y + 0.5 - py;
                        if (dx * dx + dy * dy <= r * r) lift[x, y] = 0.22 - 0.16 * (dx + dy) / r;
                        else if (dx * dx + dy * dy <= (r + 1) * (r + 1) && dx + dy > 0) lift[x, y] = -0.18;   // pebble shadow
                    }
            }
        }

        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                double n = 0.6 * Noise(x, y, 6, seed) + 0.4 * Noise(x, y, 2.5, seed + 1);
                double b = 0.48 + (n - 0.5) * 0.45 + lift[x, y];
                // Bevel: lit top/left, shadowed bottom/right.
                if (x == 0 || y == 0) b += 0.3;
                else if (x == 1 || y == 1) b += 0.12;
                if (x == S - 1 || y == S - 1) b -= 0.38;
                else if (x == S - 2 || y == S - 2) b -= 0.14;
                Dither = true;
                bmp.SetPixel(x, y, Shade(ramp, b, x, y));
            }
        if (layer == "rock")
        {
            // A hairline crack.
            int cx = rnd.Next(5, 16), cy = rnd.Next(4, 9);
            Line(bmp, cx, cy, cx + rnd.Next(-3, 4), cy + rnd.Next(5, 9), ramp[1]);
        }
        return bmp;
    }

    // The bare cave wall behind the stone (shown where a cell is dug out).
    public static Bitmap BackTile(int variant)
    {
        const int S = 22;
        var bmp = Blank(S, S);
        int seed = 900 + variant * 13;
        Dither = true;
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                double b = 0.45 + (Noise(x, y, 5, seed) - 0.5) * 0.6 + (Noise(x, y, 2, seed + 3) - 0.5) * 0.25;
                bmp.SetPixel(x, y, Shade(BACKWALL, b, x, y));
            }
        // Old pick marks.
        var rnd = new Random(seed);
        for (int i = 0; i < 2; i++)
        {
            int x = rnd.Next(3, 17), y = rnd.Next(3, 17);
            Line(bmp, x, y, x + 3, y + 1, BACKWALL[1]);
            Line(bmp, x, y + 1, x + 3, y + 2, BACKWALL[3]);
        }
        return bmp;
    }

    // A fault-line crack drawn over stone (transparent background).
    public static Bitmap FaultOverlay(int variant)
    {
        var bmp = Blank(22, 22);
        var rnd = new Random(500 + variant);
        var pts = new List<Point> { new Point(rnd.Next(2, 6), rnd.Next(2, 6)) };
        for (int i = 0; i < 4; i++)
        {
            var p = pts[pts.Count - 1];
            pts.Add(new Point(Math.Min(19, p.X + rnd.Next(2, 6)), Math.Min(19, p.Y + rnd.Next(3, 6))));
        }
        Color lit = Color.FromArgb(150, 255, 240, 220);
        for (int i = 0; i + 1 < pts.Count; i++)
        {
            Line(bmp, pts[i].X + 1, pts[i].Y + 1, pts[i + 1].X + 1, pts[i + 1].Y + 1, lit);   // lit lower edge
            Line(bmp, pts[i].X, pts[i].Y, pts[i + 1].X, pts[i + 1].Y, INK);
            Line(bmp, pts[i].X + 1, pts[i].Y, pts[i + 1].X + 1, pts[i + 1].Y, INK);   // 2px wide
        }
        // A side branch.
        var mid = pts[2];
        Line(bmp, mid.X, mid.Y, mid.X + 5, mid.Y - 3, INK);
        return bmp;
    }

    // A sickly stain showing gas behind the last layer (transparent background).
    public static Bitmap GasOverlay()
    {
        var bmp = Blank(22, 22);
        var gas = Vivid(70, 0.85, 0.35, 0.8);
        for (int y = 0; y < 22; y++)
            for (int x = 0; x < 22; x++)
            {
                double dx = x + 0.5 - 11, dy = y + 0.5 - 11;
                double d = Math.Sqrt(dx * dx + dy * dy) / 9.0;
                if (d > 1) continue;
                double n = Noise(x, y, 3, 77);
                if (n * (1 - d) > 0.22 && Bayer[y & 1, x & 1] < 3)
                    bmp.SetPixel(x, y, Color.FromArgb((int)(60 + 70 * (1 - d)), gas[n > 0.6 ? 4 : 3]));
            }
        return bmp;
    }

    // --------------------------------------------------------------- icons
    // 16x16, 1px ink outline (thicker would swallow the detail at this size).

    static readonly Color[] WOOD = Vivid(28, 0.55, 0.22, 0.72);
    static readonly Color[] METAL = Vivid(215, 0.12, 0.3, 0.92);
    static readonly Color[] LEATHER = Vivid(24, 0.5, 0.18, 0.62);
    static readonly Color[] RED = Vivid(355, 0.85, 0.25, 0.72);
    static readonly Color[] CANARY = Vivid(50, 1.0, 0.4, 0.88);
    static readonly Color[] ROPE = Vivid(38, 0.45, 0.3, 0.82);
    static readonly Color[] OIL = Vivid(40, 0.95, 0.3, 0.82);
    static readonly Color[] BONE = Vivid(45, 0.3, 0.5, 0.95);

    public static string[] IconIds()
    {
        return new[] { "pick", "hammer", "detector", "prop", "dynamite", "flask", "pack", "brace",
                       "lantern", "rope", "canary", "lift", "pet", "coin", "oil" };
    }

    static Bitmap Part(bool[,] m, Color[] ramp, double bias = 0.52, double strength = 1.1)
    {
        return ShadeMask(m, ramp, 1.6, bias, strength, 3, 0.04);
    }

    public static Bitmap Icon(string id)
    {
        OutlineWidth = 1;
        BigSpec = false;
        Dither = false;
        const int S = 16;
        switch (id)
        {
            case "pick":
            {
                var handle = NewMask(S, S); LineMask(handle, 3, 14, 11, 5, 2.2);
                var head = NewMask(S, S); Poly(head, new[] { P(2, 5), P(7, 2.5), P(12, 3), P(15, 6.5), P(13.5, 7), P(11, 5.2), P(7, 4.8), P(3, 6.8) });
                return Over(Part(handle, WOOD), Part(head, METAL));
            }
            case "hammer":
            {
                var handle = NewMask(S, S); LineMask(handle, 3, 14, 10, 6, 2.2);
                var head = NewMask(S, S); Poly(head, new[] { P(7, 2), P(14, 6.5), P(11.5, 10), P(4.5, 5.5) });
                return Over(Part(handle, WOOD), Part(head, METAL, 0.45));
            }
            case "detector":
            {
                var shaft = NewMask(S, S); LineMask(shaft, 6, 12, 12, 2, 1.6);
                var coil = NewMask(S, S); Ellipse(coil, 5.5, 12.5, 4.5, 2.6); Ellipse(coil, 5.5, 12.5, 2.6, 1.2, false);
                var box = NewMask(S, S); Rect(box, 9, 4, 5, 4);
                var bmp = Over(Over(Part(shaft, METAL), Part(coil, METAL, 0.45)), Part(box, Vivid(220, 0.2, 0.15, 0.5)));
                bmp.SetPixel(11, 5, Color.FromArgb(255, 110, 255, 140)); bmp.SetPixel(12, 5, Color.FromArgb(255, 60, 200, 90));
                return bmp;
            }
            case "prop":
            {
                var post = NewMask(S, S); Rect(post, 6, 4, 4, 11);
                var beam = NewMask(S, S); Rect(beam, 2, 1, 12, 3);
                var bmp = Over(Part(post, WOOD), Part(beam, WOOD, 0.6));
                Line(bmp, 7, 7, 7, 12, WOOD[2]);
                return bmp;
            }
            case "dynamite":
            {
                var sticks = NewMask(S, S); Rect(sticks, 3, 6, 3, 9); Rect(sticks, 6, 5, 4, 10); Rect(sticks, 10, 6, 3, 9);
                var bmp = Part(sticks, RED, 0.5);
                for (int y = 6; y <= 14; y++) { bmp.SetPixel(6, y, RED[1]); bmp.SetPixel(10, y, RED[1]); }   // gaps between sticks
                for (int x = 3; x <= 12; x++) bmp.SetPixel(x, 10, Vivid(40, 0.3, 0.3, 0.8)[3]);   // band
                Line(bmp, 8, 4, 9, 2, INK); Line(bmp, 9, 2, 11, 1, INK);                         // fuse
                bmp.SetPixel(12, 1, Color.FromArgb(255, 255, 230, 90)); bmp.SetPixel(12, 0, Color.FromArgb(255, 255, 150, 40));
                bmp.SetPixel(13, 1, Color.FromArgb(255, 255, 150, 40));
                return bmp;
            }
            case "flask":
            {
                var glass = NewMask(S, S); Ellipse(glass, 8, 10.5, 5.2, 4.8); Rect(glass, 6, 3, 4, 5);
                var bmp = Part(glass, Vivid(200, 0.2, 0.5, 0.95), 0.6, 0.8);
                for (int y = 9; y < 15; y++) for (int x = 3; x < 14; x++)
                        if (glass[x, y] && (x - 8) * (x - 8) + (y - 10.5) * (y - 10.5) < 18) bmp.SetPixel(x, y, Shade(OIL, 0.55 - (x - 8) * 0.04, x, y));
                var cork = NewMask(S, S); Rect(cork, 6, 1, 4, 2);
                Over(bmp, Part(cork, WOOD, 0.6));
                bmp.SetPixel(5, 9, Color.White);
                return bmp;
            }
            case "pack":
            {
                var body = NewMask(S, S); Rect(body, 3, 4, 10, 11); Ellipse(body, 8, 5, 5, 2.5);
                var bmp = Part(body, LEATHER, 0.55);
                var flap = NewMask(S, S); Rect(flap, 3, 4, 10, 4);
                Over(bmp, Part(flap, LEATHER, 0.4));
                bmp.SetPixel(7, 8, Vivid(46, 0.9, 0.4, 0.9)[4]); bmp.SetPixel(8, 8, Vivid(46, 0.9, 0.4, 0.9)[3]);   // buckle
                Line(bmp, 4, 11, 11, 11, LEATHER[1]);
                return bmp;
            }
            case "brace":
            {
                var a = NewMask(S, S); LineMask(a, 3, 3, 13, 13, 3);
                var b = NewMask(S, S); LineMask(b, 13, 3, 3, 13, 3);
                var bmp = Over(Part(a, WOOD, 0.45), Part(b, WOOD, 0.62));
                bmp.SetPixel(8, 8, METAL[4]);
                return bmp;
            }
            case "lantern":
            {
                var glass = NewMask(S, S); Rect(glass, 5, 6, 6, 7);
                var bmp = Part(glass, FLAME, 0.75, 0.5);
                var frame = NewMask(S, S);
                Ellipse(frame, 8, 2.5, 3, 2); Ellipse(frame, 8, 2.5, 1.6, 0.9, false);
                Poly(frame, new[] { P(3, 7), P(5, 4), P(11, 4), P(13, 7) });
                Rect(frame, 4, 6, 1, 8); Rect(frame, 11, 6, 1, 8); Rect(frame, 3, 13, 10, 2);
                Over(bmp, Part(frame, BRONZE, 0.5));
                bmp.SetPixel(8, 9, FLAME[6]); bmp.SetPixel(8, 10, FLAME[5]);
                return bmp;
            }
            case "rope":
            {
                // A coil seen from the side: three stacked loops, a loose end hanging off with a knot.
                Bitmap bmp = null;
                foreach (double cy in new[] { 4.0, 7.5, 11.0 })
                {
                    var loop = NewMask(S, S); Ellipse(loop, 7.5, cy, 6.2, 2.6); Ellipse(loop, 7.5, cy - 0.4, 3.8, 1.0, false);
                    var part = Part(loop, ROPE, 0.6);
                    bmp = bmp == null ? part : Over(bmp, part);
                }
                var tail = NewMask(S, S); LineMask(tail, 13, 11, 14, 15, 1.6);
                Over(bmp, Part(tail, ROPE, 0.5));
                // Twist marks so it reads as rope, not a ring.
                for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
                        if (bmp.GetPixel(x, y).A > 0 && bmp.GetPixel(x, y).ToArgb() != INK.ToArgb() && (x + y * 2) % 4 == 0)
                            bmp.SetPixel(x, y, ROPE[2]);
                return bmp;
            }
            case "canary":
            {
                var bird = NewMask(S, S); Ellipse(bird, 7, 10, 5, 3.8); Ellipse(bird, 11, 5.5, 3, 3); Poly(bird, new[] { P(2, 9), P(0.5, 13), P(4, 11) });
                var bmp = Part(bird, CANARY, 0.6);
                bmp.SetPixel(14, 5, Vivid(25, 1.0, 0.4, 0.8)[3]); bmp.SetPixel(14, 6, Vivid(25, 1.0, 0.4, 0.8)[2]);   // beak
                bmp.SetPixel(11, 4, INK); bmp.SetPixel(11, 3, Color.White);
                Line(bmp, 4, 9, 8, 11, CANARY[2]);   // wing
                return bmp;
            }
            case "lift":
            {
                var frame = NewMask(S, S);
                Rect(frame, 1, 1, 14, 2); Rect(frame, 1, 1, 2, 15); Rect(frame, 13, 1, 2, 15);
                var bmp = Part(frame, WOOD, 0.5);
                var cage = NewMask(S, S); Rect(cage, 4, 7, 8, 7);
                Over(bmp, Part(cage, METAL, 0.45));
                for (int x = 5; x <= 10; x += 2) Line(bmp, x, 8, x, 12, METAL[1]);
                Line(bmp, 8, 3, 8, 6, ROPE[3]);
                return bmp;
            }
            case "pet":
            {
                var bone = NewMask(S, S);
                LineMask(bone, 4, 12, 12, 4, 2.8);
                Ellipse(bone, 3, 11, 2, 2); Ellipse(bone, 5, 13, 2, 2); Ellipse(bone, 11, 3, 2, 2); Ellipse(bone, 13, 5, 2, 2);
                return Part(bone, BONE, 0.6);
            }
            case "coin":
                Dither = true;
                return Coin(16, 6.2, new[] { ".#.", "###", ".#." }, COIN);
            case "oil":
            {
                var drop = NewMask(S, S); Ellipse(drop, 8, 10, 5, 5); Poly(drop, new[] { P(4, 8), P(8, 0.5), P(12, 8) });
                var bmp = Part(drop, OIL, 0.6);
                bmp.SetPixel(6, 8, Color.White); bmp.SetPixel(6, 9, OIL[5]);
                return bmp;
            }
        }
        throw new ArgumentException("No icon " + id);
    }

    // -------------------------------------------------------- mine objects
    // Drawn at the world's 16px-tile pixel size, centred on the object.

    static readonly Color[] CANVAS = Vivid(358, 0.6, 0.25, 0.72);
    static readonly Color[] CREAM = Vivid(40, 0.45, 0.55, 0.95);

    public static string[] PropIds()
    {
        return new[] { "crate", "crate_open", "shaft", "ladder", "lift_broken", "lift", "tent", "timber",
                       "crystal_0", "crystal_1", "magma_0", "magma_1", "pickup_coins", "pickup_oil", "pickup_geode" };
    }

    public static Bitmap Prop(string id)
    {
        OutlineWidth = 1;
        BigSpec = false;
        Dither = false;
        switch (id)
        {
            case "crate":
            case "crate_open":
            {
                bool open = id == "crate_open";
                var box = NewMask(18, 18); Rect(box, 2, 6, 14, 10);
                var bmp = Part(box, WOOD, 0.5);
                foreach (int y in new[] { 9, 12 }) Line(bmp, 3, y, 14, y, WOOD[2]);
                foreach (int x in new[] { 2, 15 }) for (int y = 6; y <= 15; y++) bmp.SetPixel(x, y, METAL[2]);
                if (open)
                {
                    // Lid flung back behind the box, dark empty inside with a few wisps of straw.
                    var lid = NewMask(18, 18); Poly(lid, new[] { P(3, 6), P(15, 6), P(13, 0), P(5, 0) });
                    var back = Part(lid, WOOD, 0.35, 0.8);
                    Over(back, bmp);
                    bmp = back;
                    var hole = NewMask(18, 18); Rect(hole, 4, 5, 10, 3);
                    for (int y = 0; y < 18; y++) for (int x = 0; x < 18; x++)
                            if (hole[x, y]) bmp.SetPixel(x, y, y == 5 ? INK : Vivid(25, 0.35, 0.06, 0.2)[y == 6 ? 1 : 3]);
                    var straw = Vivid(48, 0.8, 0.45, 0.9);
                    foreach (var p in new[] { new[] { 5, 6 }, new[] { 6, 5 }, new[] { 9, 6 }, new[] { 12, 5 }, new[] { 12, 6 } })
                        bmp.SetPixel(p[0], p[1], straw[p[1] == 5 ? 4 : 2]);
                }
                else
                {
                    var lid = NewMask(18, 18); Rect(lid, 1, 3, 16, 4);
                    Over(bmp, Part(lid, WOOD, 0.62));
                    bmp.SetPixel(8, 5, Vivid(46, 0.9, 0.4, 0.9)[4]); bmp.SetPixel(9, 5, Vivid(46, 0.9, 0.4, 0.9)[3]);   // latch
                }
                return bmp;
            }
            case "shaft":
            {
                var rim = NewMask(22, 22); Ellipse(rim, 11, 12, 10, 8);
                var bmp = Part(rim, STONE, 0.5);
                var hole = NewMask(22, 22); Ellipse(hole, 11, 12.5, 7.2, 5.4);
                for (int y = 0; y < 22; y++) for (int x = 0; x < 22; x++)
                        if (hole[x, y]) bmp.SetPixel(x, y, y < 10 ? Vivid(270, 0.3, 0.05, 0.2)[2] : INK);
                // Ladder rails disappearing into the dark.
                foreach (int x in new[] { 8, 13 }) for (int y = 6; y <= 13; y++) bmp.SetPixel(x, y, WOOD[y < 10 ? 4 : 2]);
                foreach (int y in new[] { 7, 10, 13 }) for (int x = 9; x <= 12; x++) bmp.SetPixel(x, y, WOOD[y < 10 ? 3 : 1]);
                return bmp;
            }
            case "ladder":
            {
                var m = NewMask(12, 26); Rect(m, 2, 1, 2, 24); Rect(m, 8, 1, 2, 24);
                for (int y = 4; y < 24; y += 4) Rect(m, 3, y, 6, 1);
                return Part(m, WOOD, 0.55);
            }
            case "lift":
            case "lift_broken":
            {
                bool broken = id == "lift_broken";
                var frame = NewMask(26, 40); Rect(frame, 2, 4, 3, 36); Rect(frame, 21, 4, 3, 36); Rect(frame, 1, 2, 24, 3);
                var bmp = Part(frame, WOOD, 0.5);
                var wheel = NewMask(26, 40); Ellipse(wheel, 13, 3.5, 3, 3);
                Over(bmp, Part(wheel, METAL, 0.5));
                int top = broken ? 22 : 14;
                Line(bmp, 13, 6, 13, top, ROPE[3]);
                var cage = NewMask(26, 40);
                if (broken) Poly(cage, new[] { P(7, 24), P(19, 22), P(20, 36), P(8, 38) });
                else Rect(cage, 7, top, 12, 14);
                var cb = Part(cage, METAL, 0.45);
                Over(bmp, cb);
                for (int x = 9; x <= 17; x += 3) for (int y = 0; y < 40; y++) if (cage[x, y] && y % 2 == 0) bmp.SetPixel(x, y, METAL[1]);
                if (broken) { bmp.SetPixel(14, 22, INK); bmp.SetPixel(15, 23, ROPE[2]); }   // frayed rope
                return bmp;
            }
            case "tent":
            {
                var m = NewMask(30, 26); Poly(m, new[] { P(2, 24), P(15, 4), P(28, 24) });
                var bmp = Part(m, CANVAS, 0.55, 1.2);
                var door = NewMask(30, 26); Poly(door, new[] { P(11, 24), P(15, 12), P(19, 24) });
                for (int y = 0; y < 26; y++) for (int x = 0; x < 30; x++) if (door[x, y]) bmp.SetPixel(x, y, y < 16 ? CREAM[3] : Vivid(20, 0.3, 0.05, 0.25)[2]);
                Line(bmp, 15, 0, 15, 5, WOOD[2]);
                for (int y = 0; y <= 2; y++) for (int x = 16; x <= 19 - y; x++) bmp.SetPixel(x, y, Vivid(48, 1.0, 0.4, 0.85)[4]);   // pennant
                for (int x = 3; x < 28; x += 4) bmp.SetPixel(x, 24, CANVAS[1]);   // pegs
                return bmp;
            }
            case "timber":
            {
                var m = NewMask(18, 26); Rect(m, 2, 4, 3, 22); Rect(m, 13, 4, 3, 22); Rect(m, 1, 1, 16, 4);
                var bmp = Part(m, WOOD, 0.45);
                Line(bmp, 5, 6, 12, 13, WOOD[1]);   // cross brace
                Line(bmp, 5, 7, 12, 14, WOOD[3]);
                return bmp;
            }
            case "crystal_0":
            case "crystal_1":
            {
                OutlineWidth = 1;
                var specs = id == "crystal_0"
                    ? new[] { C(5, 15, 2.2, 8, -2), C(11, 15, 2.2, 9, 2), C(8, 15, 3, 13, 0) }
                    : new[] { C(4, 15, 2, 6, -2), C(9, 15, 3, 12, 1), C(13, 15, 2, 8, 2) };
                return Crystals(16, 16, specs, GLOW, false);
            }
            case "magma_0":
            case "magma_1":
            {
                var bmp = Blank(18, 10);
                var rnd = new Random(id == "magma_0" ? 3 : 8);
                int x = 1, y = rnd.Next(3, 7);
                var hot = Vivid(22, 1.0, 0.35, 0.85);
                while (x < 17)
                {
                    int nx = Math.Min(17, x + rnd.Next(2, 5)), ny = Math.Max(1, Math.Min(8, y + rnd.Next(-2, 3)));
                    Line(bmp, x, y - 1, nx, ny - 1, INK);
                    Line(bmp, x, y + 1, nx, ny + 1, INK);
                    Line(bmp, x, y, nx, ny, hot[2]);
                    bmp.SetPixel(x, y, hot[5]);   // white-hot spots along the crack
                    x = nx; y = ny;
                }
                return bmp;
            }
            case "pickup_coins":
            {
                var bmp = Blank(12, 10);
                var dirt = NewMask(12, 10); Ellipse(dirt, 6, 7, 5.5, 2.5);
                Over(bmp, Part(dirt, SOIL_DARK, 0.45));
                var c1 = Coin(8, 3.2, new[] { "." }, COIN);
                using (var g = Graphics.FromImage(bmp)) { g.DrawImageUnscaled(c1, 0, 1); g.DrawImageUnscaled(c1, 4, 0); }
                return bmp;
            }
            case "pickup_oil":
            {
                var bmp = Blank(12, 12);
                var can = NewMask(12, 12); Rect(can, 3, 3, 6, 8);
                Over(bmp, Part(can, RED, 0.5));
                var spout = NewMask(12, 12); Rect(spout, 7, 1, 2, 3);
                Over(bmp, Part(spout, METAL, 0.5));
                bmp.SetPixel(5, 6, OIL[4]); bmp.SetPixel(6, 6, OIL[4]); bmp.SetPixel(5, 7, OIL[3]);
                return bmp;
            }
            case "pickup_geode":
            {
                var src = Geode();
                var bmp = Blank(12, 12);
                using (var g = Graphics.FromImage(bmp))
                {
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                    g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                    g.DrawImage(src, new Rectangle(0, 0, 12, 12));
                }
                return bmp;
            }
        }
        throw new ArgumentException("No prop " + id);
    }
}
