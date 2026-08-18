using System;
using System.Drawing;
using System.Globalization;

namespace PixelPicker
{
    internal static class ColorMath
    {
        public static void HsvToRgb(double h, double s, double v, out int r, out int g, out int b)
        {
            h = ((h % 360.0) + 360.0) % 360.0;
            s = Clamp01(s);
            v = Clamp01(v);

            double c = v * s;
            double hp = h / 60.0;
            double x = c * (1.0 - Math.Abs(hp % 2.0 - 1.0));

            double r1, g1, b1;
            if (hp < 1.0)      { r1 = c; g1 = x; b1 = 0.0; }
            else if (hp < 2.0) { r1 = x; g1 = c; b1 = 0.0; }
            else if (hp < 3.0) { r1 = 0.0; g1 = c; b1 = x; }
            else if (hp < 4.0) { r1 = 0.0; g1 = x; b1 = c; }
            else if (hp < 5.0) { r1 = x; g1 = 0.0; b1 = c; }
            else               { r1 = c; g1 = 0.0; b1 = x; }

            double m = v - c;
            r = (int)Math.Round((r1 + m) * 255.0);
            g = (int)Math.Round((g1 + m) * 255.0);
            b = (int)Math.Round((b1 + m) * 255.0);
        }

        public static void RgbToHsv(int r, int g, int b, out double h, out double s, out double v)
        {
            double rd = r / 255.0;
            double gd = g / 255.0;
            double bd = b / 255.0;

            double max = Math.Max(rd, Math.Max(gd, bd));
            double min = Math.Min(rd, Math.Min(gd, bd));
            double d = max - min;

            v = max;
            s = (max == 0.0) ? 0.0 : d / max;

            if (d == 0.0)
            {
                h = 0.0;
            }
            else if (max == rd)
            {
                h = 60.0 * (((gd - bd) / d) % 6.0);
            }
            else if (max == gd)
            {
                h = 60.0 * (((bd - rd) / d) + 2.0);
            }
            else
            {
                h = 60.0 * (((rd - gd) / d) + 4.0);
            }

            if (h < 0.0)
                h += 360.0;
        }

        public static string ToHex(Color c)
        {
            return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2");
        }

        public static Color FromHex(string text)
        {
            string t = text == null ? "" : text.Trim();
            if (t.StartsWith("#"))
                t = t.Substring(1);
            if (t.Length != 6)
                return Color.Empty;

            int value;
            if (!int.TryParse(t, NumberStyles.HexNumber, null, out value))
                return Color.Empty;

            return Color.FromArgb((value >> 16) & 0xFF, (value >> 8) & 0xFF, value & 0xFF);
        }

        private static double Clamp01(double x)
        {
            if (x < 0.0) return 0.0;
            if (x > 1.0) return 1.0;
            return x;
        }
    }
}
