using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;

namespace Naladchik
{
    public static class Theme
    {
        // Строгая тёмная палитра: графит, тёплый светлый текст, приглушённое золото
        public static readonly Color Bg = Color.FromArgb(17, 17, 17);
        public static readonly Color Sidebar = Color.FromArgb(17, 17, 17);
        public static readonly Color Card = Color.FromArgb(24, 24, 24);
        public static readonly Color CardAlt = Color.FromArgb(33, 33, 33);
        public static readonly Color Border = Color.FromArgb(46, 46, 46);
        public static readonly Color Text = Color.FromArgb(232, 228, 220);
        public static readonly Color Muted = Color.FromArgb(140, 136, 128);
        public static readonly Color Accent = Color.FromArgb(201, 169, 106);
        public static readonly Color AccentDark = Color.FromArgb(168, 138, 82);
        public static readonly Color Green = Color.FromArgb(163, 173, 139);
        public static readonly Color GreenDark = Color.FromArgb(138, 148, 115);
        public static readonly Color Orange = Color.FromArgb(194, 146, 110);
        public static readonly Color OrangeDark = Color.FromArgb(166, 123, 88);
        public static readonly Color Red = Color.FromArgb(184, 92, 92);
        public static readonly Color RedDark = Color.FromArgb(150, 72, 72);
        public static readonly Color Purple = Color.FromArgb(154, 163, 181);
        public static readonly Color Blue = Color.FromArgb(143, 163, 181);
        public static readonly Color Pink = Color.FromArgb(181, 154, 154);

        // Единый шрифт с засечками — Cambria
        private const string Family = "Cambria";
        public static readonly Font F8 = new Font(Family, 8.5f, FontStyle.Regular);
        public static readonly Font F8B = new Font(Family, 8.5f, FontStyle.Bold);
        public static readonly Font F85 = new Font(Family, 9f, FontStyle.Regular);
        public static readonly Font F9 = new Font(Family, 9.5f, FontStyle.Regular);
        public static readonly Font F9B = new Font(Family, 9.5f, FontStyle.Bold);
        public static readonly Font F95 = new Font(Family, 10f, FontStyle.Regular);
        public static readonly Font F95B = new Font(Family, 10f, FontStyle.Bold);
        public static readonly Font F10 = new Font(Family, 10.5f, FontStyle.Regular);
        public static readonly Font F10B = new Font(Family, 10.5f, FontStyle.Bold);
        public static readonly Font F11B = new Font(Family, 12f, FontStyle.Bold);
        public static readonly Font F13B = new Font(Family, 14f, FontStyle.Bold);
        public static readonly Font F16B = new Font(Family, 17f, FontStyle.Bold);
        public static readonly Font F20B = new Font(Family, 22f, FontStyle.Bold);
        public static readonly Font F24B = new Font(Family, 25f, FontStyle.Bold);
        public static readonly Font F27B = new Font(Family, 28f, FontStyle.Bold);
        public static readonly Font FLogo = new Font(Family, 17f, FontStyle.Bold);
        public static readonly Font FTag = new Font(Family, 7.5f, FontStyle.Bold);

        public static GraphicsPath RoundRect(Rectangle r, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = radius * 2;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            if (d <= 0) { path.AddRectangle(r); return path; }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillRoundRect(Graphics g, Rectangle r, int radius, Color color)
        {
            using (GraphicsPath p = RoundRect(r, radius))
            using (SolidBrush b = new SolidBrush(color))
            {
                g.FillPath(b, p);
            }
        }

        public static void DrawRoundRect(Graphics g, Rectangle r, int radius, Color color, float width)
        {
            using (GraphicsPath p = RoundRect(r, radius))
            using (Pen pen = new Pen(color, width))
            {
                g.DrawPath(pen, p);
            }
        }

        public static string FormatGb(ulong bytes)
        {
            double gb = bytes / 1073741824.0;
            return string.Format(CultureInfo.InvariantCulture, "{0:0.#} ГБ", gb);
        }

        public static string FormatSize(ulong bytes)
        {
            if (bytes >= 1099511627776UL)
                return string.Format(CultureInfo.InvariantCulture, "{0:0.##} ТБ", bytes / 1099511627776.0);
            return string.Format(CultureInfo.InvariantCulture, "{0:0.#} ГБ", bytes / 1073741824.0);
        }

        public static Color Blend(Color a, Color b, double t)
        {
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }
    }
}
