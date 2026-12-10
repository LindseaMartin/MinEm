using System;
using System.Drawing;

// Hats worn by the player, in the same Bold style as the icons. Saved to
// Art/hats/<id>.png by make_art.ps1 and drawn by Characters/hat.gd.
//
// Recipes use "hat space": x = 0 is the middle of the head, facing right, and
// the hat's rim rests around y = -8. Each sprite is HAT_W x HAT_H with its
// top-left corner at (-HAT_OX, -HAT_OY) in hat space. hat.gd shifts hat space
// down onto the real hair (see SIT and _bob there), so the sprite itself never
// needs to know the exact head position.
// Glowing lamps, gems and the beanie's propeller are animated in hat.gd on
// top of these sprites, so keep those spots in sync with it.
public static partial class PixelArt
{
    public const int HAT_W = 22, HAT_H = 18, HAT_OX = 11, HAT_OY = 20;

    // Player-space point -> sprite pixel.
    static PointF G(double x, double y) { return P(x + HAT_OX, y + HAT_OY); }
    static void GRect(bool[,] m, int x, int y, int w, int h) { Rect(m, x + HAT_OX, y + HAT_OY, w, h); }
    static void GPut(Bitmap b, int x, int y, Color c) { b.SetPixel(x + HAT_OX, y + HAT_OY, c); }

    static readonly Color[] HAT_HARDHAT = Vivid(46, 0.95, 0.32, 0.88);
    static readonly Color[] HAT_GOLD = Vivid(44, 1.0, 0.3, 0.92);
    static readonly Color[] HAT_TWEED = Vivid(32, 0.22, 0.2, 0.6);
    static readonly Color[] HAT_BANDANA_RED = Vivid(355, 0.8, 0.26, 0.7);
    static readonly Color[] HAT_PETAL = Vivid(335, 0.85, 0.5, 0.9);
    static readonly Color[] HAT_LEAF = Vivid(120, 0.55, 0.22, 0.6);
    static readonly Color[] HAT_SILK = Vivid(265, 0.22, 0.07, 0.36);
    static readonly Color[] HAT_RIBBON = Vivid(350, 0.75, 0.22, 0.6);
    static readonly Color[] HAT_SKULL = Vivid(44, 0.32, 0.5, 0.95);
    static readonly Color[] HAT_CROWN_GOLD = Vivid(45, 0.95, 0.3, 0.9);
    static readonly Color[] HAT_KNIT_RED = Vivid(358, 0.8, 0.3, 0.72);
    static readonly Color[] HAT_KNIT_BLUE = Vivid(220, 0.75, 0.3, 0.75);
    static readonly Color[] HAT_KNIT_YELLOW = Vivid(48, 1.0, 0.42, 0.88);

    public static string[] HatIds()
    {
        return new[] { "helmet", "cap", "bandana", "flower", "tophat", "skull", "crown", "goldhelm", "beanie" };
    }

    static bool[,] HatMask() { return NewMask(HAT_W, HAT_H); }

    // A rounded dome sitting on the hair, used by helmets, the bandana and the beanie.
    static bool[,] Dome(double top = -14)
    {
        var m = HatMask();
        Poly(m, new[] { G(-6.5, -8), G(-6.5, -11), G(-4.5, top + 1), G(-2, top), G(2, top), G(4.5, top + 1), G(6.5, -11), G(6.5, -8) });
        return m;
    }

    static Bitmap HatPart(bool[,] m, Color[] ramp, double bias = 0.55) { return ShadeMask(m, ramp, 1.8, bias, 1.15, 5, 0.03); }

    public static Bitmap Hat(string id)
    {
        OutlineWidth = 1;
        BigSpec = false;
        Dither = false;
        switch (id)
        {
            case "helmet":
            case "goldhelm":
            {
                var ramp = id == "helmet" ? HAT_HARDHAT : HAT_GOLD;
                var dome = Dome();
                var brim = HatMask(); GRect(brim, -8, -9, 17, 2);
                var lamp = HatMask(); GRect(lamp, -2, -13, 4, 3);
                var bmp = Over(Over(HatPart(dome, ramp), HatPart(brim, ramp, 0.42)), HatPart(lamp, id == "helmet" ? METAL : BRONZE, 0.4));
                // Ridge along the top and a shine on the dome.
                for (int x = -3; x <= 3; x++) GPut(bmp, x, -14, ramp[4]);
                GPut(bmp, -4, -12, ramp[6]); GPut(bmp, -5, -11, ramp[5]);
                // The lens itself; hat.gd pulses a glow over (-1, -12.5, 2, 2).
                GPut(bmp, -1, -12, Color.FromArgb(255, 255, 245, 170)); GPut(bmp, 0, -12, Color.FromArgb(255, 255, 230, 120));
                GPut(bmp, -1, -11, Color.FromArgb(255, 240, 200, 90)); GPut(bmp, 0, -11, Color.FromArgb(255, 220, 170, 70));
                if (id == "goldhelm")
                {
                    // A little gem set in the brim.
                    GPut(bmp, -5, -8, Color.FromArgb(255, 90, 200, 255)); GPut(bmp, 5, -8, Color.FromArgb(255, 90, 200, 255));
                }
                return bmp;
            }
            case "cap":
            {
                var body = HatMask();
                Poly(body, new[] { G(-6.5, -8), G(-6.5, -11), G(-4, -13.5), G(1, -14), G(5, -13), G(7, -10.5), G(7, -8) });
                var peak = HatMask();
                Poly(peak, new[] { G(3, -10), G(8, -10), G(10, -8.5), G(9.5, -7.5), G(3, -7.5) });
                var bmp = Over(HatPart(body, HAT_TWEED), HatPart(peak, HAT_TWEED, 0.38));
                // Stitched panel seams and a button on top.
                GPut(bmp, -2, -12, HAT_TWEED[2]); GPut(bmp, -1, -11, HAT_TWEED[2]); GPut(bmp, 0, -10, HAT_TWEED[2]);
                GPut(bmp, 3, -12, HAT_TWEED[2]); GPut(bmp, 4, -11, HAT_TWEED[2]);
                GPut(bmp, 0, -14, HAT_TWEED[5]); GPut(bmp, 1, -14, HAT_TWEED[4]);
                return bmp;
            }
            case "bandana":
            {
                var wrap = Dome(-13.5);
                var knot = HatMask(); Ellipse(knot, HAT_OX - 7, HAT_OY - 10, 1.8, 1.6);
                var tails = HatMask();
                Poly(tails, new[] { G(-7, -10.5), G(-10, -8.5), G(-10.5, -6), G(-8.5, -7.5), G(-7, -9) });
                Poly(tails, new[] { G(-7, -10), G(-9.5, -11.5), G(-10.5, -10.5), G(-7.5, -9) });
                var bmp = Over(Over(HatPart(tails, HAT_BANDANA_RED, 0.4), HatPart(wrap, HAT_BANDANA_RED)), HatPart(knot, HAT_BANDANA_RED, 0.5));
                // White polka dots.
                var dot = Color.FromArgb(255, 255, 240, 230);
                GPut(bmp, -3, -12, dot); GPut(bmp, 2, -13, dot); GPut(bmp, 4, -10, dot); GPut(bmp, -1, -10, dot); GPut(bmp, -5, -9, dot);
                return bmp;
            }
            case "flower":
            {
                double cx = HAT_OX + 4.5, cy = HAT_OY - 12.5;
                var leaf = HatMask(); Ellipse(leaf, cx - 2.5, cy + 2.5, 2.2, 1.1);
                var petals = HatMask();
                for (int i = 0; i < 5; i++)
                {
                    double a = -Math.PI / 2 + i * Math.PI * 2 / 5;
                    Ellipse(petals, cx + Math.Cos(a) * 2.1, cy + Math.Sin(a) * 2.1, 1.5, 1.5);
                }
                var middle = HatMask(); Ellipse(middle, cx, cy, 1.2, 1.2);
                var bmp = Over(Over(HatPart(leaf, HAT_LEAF, 0.5), HatPart(petals, HAT_PETAL, 0.6)), HatPart(middle, HAT_KNIT_YELLOW, 0.65));
                return bmp;
            }
            case "tophat":
            {
                var crown = HatMask(); Poly(crown, new[] { G(-4.5, -10), G(-5, -19), G(5, -19), G(4.5, -10) });
                var brim = HatMask(); Poly(brim, new[] { G(-8, -9.5), G(-7, -11), G(7, -11), G(8, -9.5), G(7, -8), G(-7, -8) });
                var band = HatMask(); GRect(band, -5, -13, 10, 2);
                var bmp = Over(Over(HatPart(crown, HAT_SILK, 0.5), HatPart(band, HAT_RIBBON, 0.5)), HatPart(brim, HAT_SILK, 0.45));
                // Silk sheen down the left side.
                for (int y = -18; y <= -14; y++) GPut(bmp, -3, y, HAT_SILK[4]);
                GPut(bmp, -3, -17, HAT_SILK[5]);
                return bmp;
            }
            case "skull":
            {
                var dome = Dome(-15);
                var jaws = HatMask();
                Poly(jaws, new[] { G(-7, -9), G(-5, -9), G(-6.5, -5.5), G(-8, -6) });
                Poly(jaws, new[] { G(5, -9), G(7, -9), G(8, -6), G(6.5, -5.5) });
                var bmp = Over(HatPart(jaws, HAT_SKULL, 0.42), HatPart(dome, HAT_SKULL));
                // Eye sockets, nose and a crack.
                foreach (int ex in new[] { -4, 2 })
                {
                    GPut(bmp, ex, -12, INK); GPut(bmp, ex + 1, -12, INK); GPut(bmp, ex, -11, INK); GPut(bmp, ex + 1, -11, INK);
                }
                GPut(bmp, 0, -10, INK);
                GPut(bmp, -2, -14, HAT_SKULL[2]); GPut(bmp, -1, -13, HAT_SKULL[2]); GPut(bmp, -1, -14, HAT_SKULL[3]);
                // Teeth along the rim.
                for (int x = -5; x <= 5; x += 2) GPut(bmp, x, -8, HAT_SKULL[5]);
                return bmp;
            }
            case "crown":
            {
                var m = HatMask();
                Poly(m, new[] { G(-6, -8), G(-6, -15), G(-3.5, -11.5), G(0, -16), G(3.5, -11.5), G(6, -15), G(6, -8) });
                var bmp = HatPart(m, HAT_CROWN_GOLD, 0.6);
                // Band and the gem settings; hat.gd makes the gems glow.
                for (int x = -5; x <= 5; x++) GPut(bmp, x, -9, HAT_CROWN_GOLD[2]);
                GPut(bmp, 0, -12, Color.FromArgb(255, 60, 170, 230)); GPut(bmp, 0, -11, Color.FromArgb(255, 40, 120, 200));
                GPut(bmp, -4, -11, Color.FromArgb(255, 220, 50, 80));
                GPut(bmp, 4, -11, Color.FromArgb(255, 70, 200, 110));
                GPut(bmp, -6, -15, HAT_CROWN_GOLD[6]); GPut(bmp, 0, -16, HAT_CROWN_GOLD[6]); GPut(bmp, 6, -15, HAT_CROWN_GOLD[6]);
                return bmp;
            }
            case "beanie":
            {
                var cap = Dome(-14);
                var panel = HatMask(); Poly(panel, new[] { G(-1.5, -14), G(1.5, -14), G(1, -9), G(-1, -9) });
                var band = HatMask(); GRect(band, -7, -10, 14, 2);
                var stem = HatMask(); GRect(stem, 0, -16, 1, 2);
                var bmp = Over(Over(Over(HatPart(cap, HAT_KNIT_RED), HatPart(panel, HAT_KNIT_BLUE, 0.5)), HatPart(band, HAT_KNIT_YELLOW, 0.5)), HatPart(stem, METAL, 0.5));
                // Knit ribbing on the band. hat.gd spins the propeller above the stem.
                for (int x = -6; x <= 6; x += 2) GPut(bmp, x, -9, HAT_KNIT_YELLOW[2]);
                return bmp;
            }
        }
        throw new ArgumentException("Unknown hat: " + id);
    }
}
