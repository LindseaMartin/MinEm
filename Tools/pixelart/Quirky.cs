using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;

// Rare "oddity" twins of the treasures: same size as the normal one, but
// with a story twist. Saved as Art/treasures/<id>_quirky.png.
public static partial class PixelArt
{
    public static string[] QuirkyIds()
    {
        return new[] { "copper", "gold", "coin", "silver", "quartz", "lantern", "amethyst", "emerald",
                       "ruby", "diamond", "sapphire", "geode", "trilobite", "idol", "cluster", "meteorite" };
    }

    public static Bitmap Quirky(string id)
    {
        OutlineWidth = 2;
        BigSpec = true;
        switch (id)
        {
            case "copper": return CopperDuck();
            case "gold": return GoldTooth();
            case "coin": Dither = true; return Coin(22, 8.4, SKULL, COIN);
            case "silver": return SilverSpoon();
            case "quartz": return CrystalWand();
            case "lantern": return HauntedLantern();
            case "amethyst": return CrystalMushrooms();
            case "emerald": return EmeraldFrog();
            case "ruby": return RubyHeart();
            case "diamond": return DiamondRing();
            case "sapphire": return SeeingSapphire();
            case "geode": return GeodeCritter();
            case "trilobite": return DapperTrilobite();
            case "idol": return GrinningIdol();
            case "cluster": return CrystalSnail();
            case "meteorite": return FallenStar();
        }
        throw new ArgumentException("No oddity for " + id);
    }

    static void Eye(Bitmap bmp, int x, int y, int size)
    {
        for (int dy = 0; dy < size + 1; dy++) for (int dx = 0; dx < size; dx++) bmp.SetPixel(x + dx, y + dy, INK);
        bmp.SetPixel(x, y, Color.White);
    }

    static Bitmap CopperDuck()
    {
        Dither = false;
        var m = NewMask(22, 22);
        Ellipse(m, 12, 14, 7, 4.8);                                  // body
        Ellipse(m, 7, 8, 3.6, 3.6);                                  // head
        Poly(m, new[] { P(16, 12), P(20, 8), P(19.5, 14) });         // tail
        var bmp = ShadeMask(m, COPPER, 2.5, 0.55, 1.1, 4, 0.04);
        // Beak and wing.
        var beak = Vivid(35, 1.0, 0.35, 0.8);
        bmp.SetPixel(2, 8, INK); bmp.SetPixel(3, 8, beak[4]); bmp.SetPixel(3, 9, beak[3]); bmp.SetPixel(2, 9, beak[2]);
        for (int x = 10; x <= 14; x++) bmp.SetPixel(x, 13 + (x == 10 || x == 14 ? 0 : 1), COPPER[2]);
        Eye(bmp, 6, 7, 1);
        Spec(bmp, m, 6, 6, COPPER[6]);
        return bmp;
    }

    static Bitmap GoldTooth()
    {
        Dither = false;
        var tooth = NewMask(22, 22);
        Ellipse(tooth, 11, 8, 6.5, 5.5);
        Rect(tooth, 5, 8, 12, 4);
        Poly(tooth, new[] { P(5, 11), P(10.5, 11), P(9.5, 18), P(7, 19) });
        Poly(tooth, new[] { P(11.5, 11), P(17, 11), P(15, 19), P(12.5, 18) });
        var t = ShadeMask(tooth, GOLD, 2.5, 0.55, 1.1, 1, 0.05);
        Spec(t, tooth, 7, 5, GOLD[6]);
        return t;
    }

    static Bitmap SilverSpoon()
    {
        Dither = false;
        var m = NewMask(44, 22);
        Poly(m, new[] { P(4, 9), P(26, 9.5), P(26, 12.5), P(4, 13.5) });   // handle
        Ellipse(m, 5, 11.5, 2.5, 3);                                         // handle end
        Ellipse(m, 33, 11, 8.5, 6.5);                                        // bowl
        var bmp = ShadeMask(m, SILVER, 2.2, 0.55, 1.2, 6, 0.02);
        // The bowl dips inward: shade its middle, light its far edge.
        for (int y = 0; y < 22; y++)
            for (int x = 0; x < 44; x++)
            {
                double dx = (x + 0.5 - 33) / 6.5, dy = (y + 0.5 - 11) / 4.6;
                double r = dx * dx + dy * dy;
                if (r < 1.0) bmp.SetPixel(x, y, Shade(SILVER, 0.35 + 0.3 * (dx + dy) * 0.5 + 0.15, x, y));
            }
        Spec(bmp, m, 29, 7, SILVER[6]);
        Spec(bmp, m, 9, 10, SILVER[6]);
        return bmp;
    }

    static Bitmap CrystalWand()
    {
        Dither = false;
        var stick = NewMask(22, 44);
        Rect(stick, 10, 19, 3, 22);
        var wood = Vivid(28, 0.55, 0.2, 0.7);
        var bmp = ShadeMask(stick, wood, 1.2, 0.5, 1.0, 3, 0.1);
        bmp.SetPixel(10, 30, wood[1]); bmp.SetPixel(11, 31, wood[1]); bmp.SetPixel(12, 32, wood[1]);   // grip wrap
        bmp.SetPixel(10, 33, wood[1]); bmp.SetPixel(11, 34, wood[1]); bmp.SetPixel(12, 35, wood[1]);
        var crystal = Crystals(22, 44, new[] { C(11, 21, 4.5, 18, 0) }, QUARTZ, true);
        Over(bmp, crystal);
        // Magic sparkles around the tip.
        var sparkle = Vivid(55, 0.9, 0.5, 0.95);
        foreach (var p in new[] { new[] { 3, 6 }, new[] { 18, 3 }, new[] { 19, 13 }, new[] { 3, 16 } })
        {
            bmp.SetPixel(p[0], p[1], sparkle[5]);
            bmp.SetPixel(p[0] - 1, p[1], sparkle[3]); bmp.SetPixel(p[0] + 1, p[1], sparkle[3]);
            bmp.SetPixel(p[0], p[1] - 1, sparkle[3]); bmp.SetPixel(p[0], p[1] + 1, sparkle[3]);
        }
        return bmp;
    }

    static Bitmap HauntedLantern()
    {
        var ghost = Vivid(150, 0.85, 0.35, 0.92);
        var bmp = Lantern(ghost, true);
        // A little ghost floating inside the glass, with a wavy hem.
        var body = Vivid(150, 0.5, 0.72, 1.0);
        var m = NewMask(22, 44);
        Ellipse(m, 11, 21.5, 3.4, 3.8);
        Rect(m, 8, 21, 6, 9);
        for (int x = 8; x <= 13; x++) if (x % 2 == 1) m[x, 29] = false;
        for (int y = 0; y < 44; y++) for (int x = 0; x < 22; x++)
                if (m[x, y]) bmp.SetPixel(x, y, Shade(body, 0.75 - (x - 8) * 0.06 - (y - 18) * 0.015, x, y));
        // Eyes and a surprised "o" mouth.
        bmp.SetPixel(9, 21, INK); bmp.SetPixel(9, 22, INK);
        bmp.SetPixel(12, 21, INK); bmp.SetPixel(12, 22, INK);
        bmp.SetPixel(10, 25, INK); bmp.SetPixel(11, 25, INK); bmp.SetPixel(10, 26, INK); bmp.SetPixel(11, 26, INK);
        bmp.SetPixel(9, 19, Color.White);
        return Halo(bmp, Color.FromArgb(255, 120, 255, 170), 2);
    }

    static Bitmap CrystalMushrooms()
    {
        Dither = false;
        var stems = NewMask(44, 44);
        Rect(stems, 19, 18, 7, 20);
        Rect(stems, 8, 28, 4, 11);
        Rect(stems, 32, 25, 4, 14);
        var stemRamp = Vivid(40, 0.25, 0.4, 0.92);
        var bmp = ShadeMask(stems, stemRamp, 2.0, 0.6, 0.9, 2, 0.05);
        var caps = NewMask(44, 44);
        Ellipse(caps, 22.5, 18, 13, 9); Rect(caps, 0, 19, 44, 25, false);
        Ellipse(caps, 10, 28, 7, 5.5); Ellipse(caps, 34, 25, 7, 5.5);
        // Keep only the domes (top halves) of the small caps too.
        for (int y = 0; y < 44; y++) for (int x = 0; x < 44; x++)
                if (caps[x, y] && ((x < 18 && y > 28) || (x > 27 && y > 25))) caps[x, y] = false;
        var capBmp = ShadeMask(caps, AMETHYST, 3.0, 0.55, 1.2, 7, 0.03);
        Over(bmp, capBmp);
        // Spots on the caps.
        foreach (var p in new[] { new[] { 17, 13 }, new[] { 25, 11 }, new[] { 29, 16 }, new[] { 20, 17 }, new[] { 8, 26 }, new[] { 35, 22 } })
        {
            bmp.SetPixel(p[0], p[1], AMETHYST[5]); bmp.SetPixel(p[0] + 1, p[1], AMETHYST[5]);
            bmp.SetPixel(p[0], p[1] + 1, AMETHYST[5]); bmp.SetPixel(p[0] + 1, p[1] + 1, AMETHYST[4]);
        }
        Spec(bmp, caps, 15, 11, AMETHYST[6]);
        return bmp;
    }

    static Bitmap EmeraldFrog()
    {
        Dither = false;
        var m = NewMask(44, 44);
        Ellipse(m, 22, 28, 14, 10.5);                          // body
        Ellipse(m, 22, 19, 11.5, 8);                           // head
        Ellipse(m, 15, 12, 4.2, 4.2); Ellipse(m, 29, 12, 4.2, 4.2);   // eye bumps
        Ellipse(m, 10, 37, 5, 2.8); Ellipse(m, 34, 37, 5, 2.8);       // feet
        var bmp = ShadeMask(m, EMERALD, 3.5, 0.5, 1.35, 4, 0.0);
        // Faceted gem glints on the back.
        foreach (var p in new[] { new[] { 18, 27 }, new[] { 25, 30 }, new[] { 21, 33 } })
            Fleck(bmp, p[0], p[1], 2, EMERALD);
        Eye(bmp, 14, 11, 2);
        Eye(bmp, 28, 11, 2);
        for (int x = 17; x <= 27; x++) bmp.SetPixel(x, (x == 17 || x == 27) ? 20 : 21, INK);   // big smile
        Spec(bmp, m, 12, 9, EMERALD[6]);
        return bmp;
    }

    static Bitmap RubyHeart()
    {
        Dither = false;
        var pts = new List<PointF>();
        for (int i = 0; i < 20; i++)
        {
            double a = i * 2 * Math.PI / 20;
            double x = 16 * Math.Pow(Math.Sin(a), 3);
            double y = -(13 * Math.Cos(a) - 5 * Math.Cos(2 * a) - 2 * Math.Cos(3 * a) - Math.Cos(4 * a));
            pts.Add(P(22 + x * 1.05, 21 + y * 1.05));
        }
        return FacetedOutline(44, 44, pts.ToArray(), 22, 21, 0.45, RUBY);
    }

    static Bitmap DiamondRing()
    {
        Dither = false;
        var band = NewMask(44, 44);
        Ellipse(band, 22, 30, 13.5, 10);
        Ellipse(band, 22, 30, 9.5, 6.5, false);
        var ring = ShadeMask(band, GOLD, 2.0, 0.5, 1.2, 2, 0.04);
        var stone = Shift(Brilliant(26, 26, 10, 9.5, 8.5, 0.5, DIAMOND), 44, 44, 9, 5);
        foreach (var px in new[] { 14, 29 }) { ring.SetPixel(px, 20, GOLD[4]); ring.SetPixel(px, 21, GOLD[3]); }
        return Over(ring, stone);
    }

    static Bitmap SeeingSapphire()
    {
        Dither = false;
        var bmp = Brilliant(44, 44, 14, 15.0, 18.0, 0.52, SAPPHIRE);
        // An eye looking out of the stone.
        for (int y = 0; y < 44; y++)
            for (int x = 0; x < 44; x++)
            {
                double dx = (x + 0.5 - 22) / 9.5, dy = (y + 0.5 - 22) / 6.0;
                if (dx * dx + dy * dy > 1.0) continue;
                double d = Math.Sqrt((x + 0.5 - 23) * (x + 0.5 - 23) + (y + 0.5 - 22) * (y + 0.5 - 22));
                Color c = Color.FromArgb(255, 245, 242, 235);
                if (dx * dx + dy * dy > 0.8) c = INK;                        // eyelid line
                else if (d < 2.2) c = INK;                                   // pupil
                else if (d < 4.6) c = Vivid(200, 0.9, 0.3, 0.8)[d < 3.4 ? 3 : 4];   // iris
                bmp.SetPixel(x, y, c);
            }
        bmp.SetPixel(21, 20, Color.White); bmp.SetPixel(22, 20, Color.White);
        return bmp;
    }

    static Bitmap GeodeCritter()
    {
        var bmp = Geode();
        // Two eyes peeking out of the hollow.
        foreach (int ex in new[] { 9, 13 })
        {
            bmp.SetPixel(ex, 10, Color.White); bmp.SetPixel(ex + 1, 10, Color.White);
            bmp.SetPixel(ex, 11, Color.White); bmp.SetPixel(ex + 1, 11, INK);
        }
        return bmp;
    }

    static Bitmap DapperTrilobite()
    {
        var bmp = Trilobite(7, 0.84);
        // A tiny top hat at a jaunty angle.
        var hat = Vivid(270, 0.2, 0.1, 0.45);
        for (int y = 1; y <= 8; y++)
            for (int x = 17; x <= 26; x++)
            {
                int lean = (8 - y) / 4;
                bmp.SetPixel(x + lean, y, hat[x + lean < 21 ? 3 : 2]);
            }
        for (int x = 14; x <= 29; x++) { bmp.SetPixel(x, 9, hat[2]); bmp.SetPixel(x, 10, INK); }
        for (int x = 17; x <= 26; x++) bmp.SetPixel(x, 7, Vivid(355, 0.9, 0.3, 0.7)[3]);   // hat band
        for (int x = 16; x <= 28; x++) bmp.SetPixel(x + (x < 22 ? 0 : 1), 0, INK);
        return bmp;
    }

    static Bitmap GrinningIdol()
    {
        var bmp = Idol();
        // Big toothy grin and raised brows.
        for (int x = 9; x <= 13; x++) { bmp.SetPixel(x, 11, Color.White); bmp.SetPixel(x, 12, x % 2 == 1 ? Color.White : INK); }
        bmp.SetPixel(8, 11, INK); bmp.SetPixel(14, 11, INK);
        bmp.SetPixel(7, 7, OBSIDIAN[5]); bmp.SetPixel(8, 6, OBSIDIAN[5]);
        bmp.SetPixel(14, 7, OBSIDIAN[5]); bmp.SetPixel(13, 6, OBSIDIAN[5]);
        // Thumbs up on the right hand.
        bmp.SetPixel(19, 18, INK); bmp.SetPixel(19, 19, OBSIDIAN[4]); bmp.SetPixel(20, 19, INK);
        bmp.SetPixel(19, 20, OBSIDIAN[4]);
        return bmp;
    }

    static Bitmap CrystalSnail()
    {
        Dither = false;
        var body = NewMask(44, 44);
        Ellipse(body, 22, 37, 18, 4);
        Ellipse(body, 37, 31, 4.5, 6.5);
        var slime = Vivid(95, 0.45, 0.3, 0.85);
        var bmp = ShadeMask(body, slime, 2.5, 0.55, 1.0, 5, 0.04);
        // Eye stalks.
        for (int i = 0; i < 6; i++) { bmp.SetPixel(36 - i / 3, 25 - i, slime[3]); bmp.SetPixel(40 + i / 3, 25 - i, slime[3]); }
        Eye(bmp, 33, 18, 2); Eye(bmp, 41, 18, 2);
        bmp.SetPixel(36, 33, INK); bmp.SetPixel(37, 34, INK); bmp.SetPixel(38, 34, INK); bmp.SetPixel(39, 33, INK);
        // A glowing crystal shell.
        var shell = Crystals(44, 44, new[] { C(12, 34, 4, 13, -4), C(26, 34, 4, 14, 4), C(19, 34, 5.5, 22, 0) }, GLOW, true);
        Halo(shell, Color.FromArgb(255, 102, 224, 244), 2);
        return Over(bmp, shell);
    }

    static Bitmap FallenStar()
    {
        Dither = false;
        var pts = new List<PointF>();
        for (int i = 0; i < 10; i++)
        {
            double a = -Math.PI / 2 + i * Math.PI / 5;
            double r = i % 2 == 0 ? 19.5 : 8.5;
            pts.Add(P(22 + Math.Cos(a) * r, 23 + Math.Sin(a) * r));
        }
        var m = NewMask(44, 44);
        Poly(m, pts.ToArray());
        var star = Vivid(48, 0.95, 0.3, 0.9);
        var bmp = ShadeMask(m, star, 4.0, 0.55, 1.2, 3, 0.04);
        // Sleepy face: closed eyes and a little smile.
        foreach (int ex in new[] { 17, 25 }) { bmp.SetPixel(ex, 22, INK); bmp.SetPixel(ex + 1, 23, INK); bmp.SetPixel(ex + 2, 22, INK); }
        bmp.SetPixel(20, 27, INK); bmp.SetPixel(21, 28, INK); bmp.SetPixel(22, 28, INK); bmp.SetPixel(23, 27, INK);
        bmp.SetPixel(15, 25, Color.FromArgb(150, 255, 110, 150)); bmp.SetPixel(28, 25, Color.FromArgb(150, 255, 110, 150));
        // A few iron flecks, it is Star Iron after all.
        Fleck(bmp, 22, 14, 1, IRON);
        Fleck(bmp, 30, 31, 1, IRON);
        Spec(bmp, m, 18, 15, star[6]);
        return Halo(bmp, Color.FromArgb(255, 255, 220, 120), 2);
    }
}
