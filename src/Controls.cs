using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Reflection;
using System.Windows.Forms;

namespace Naladchik
{
    public static class Ui
    {
        public static void EnableDoubleBuffer(Control c)
        {
            try
            {
                PropertyInfo pi = typeof(Control).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic);
                if (pi != null) pi.SetValue(c, true, null);
            }
            catch { }
        }

        public static DataGridView MakeGrid()
        {
            DataGridView g = new DataGridView();
            g.BackgroundColor = Theme.Bg;
            g.BorderStyle = BorderStyle.None;
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            g.ColumnHeadersDefaultCellStyle.BackColor = Theme.Bg;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Theme.Muted;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.Bg;
            g.ColumnHeadersDefaultCellStyle.SelectionForeColor = Theme.Muted;
            g.ColumnHeadersDefaultCellStyle.Font = Theme.F9B;
            g.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 4, 0);
            g.ColumnHeadersHeight = 40;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.DefaultCellStyle.BackColor = Theme.Bg;
            g.DefaultCellStyle.ForeColor = Theme.Text;
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(36, 36, 36);
            g.DefaultCellStyle.SelectionForeColor = Theme.Text;
            g.DefaultCellStyle.Font = Theme.F9;
            g.DefaultCellStyle.Padding = new Padding(8, 0, 4, 0);
            g.RowTemplate.Height = 34;
            g.RowHeadersVisible = false;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            g.AllowUserToResizeColumns = false;
            g.AllowUserToOrderColumns = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.MultiSelect = false;
            g.ReadOnly = true;
            g.GridColor = Color.FromArgb(34, 34, 34);
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            EnableDoubleBuffer(g);
            return g;
        }

        public static bool IsAdmin()
        {
            try
            {
                System.Security.Principal.WindowsIdentity id = System.Security.Principal.WindowsIdentity.GetCurrent();
                System.Security.Principal.WindowsPrincipal p = new System.Security.Principal.WindowsPrincipal(id);
                return p.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }

        // Тёмная тема для системных полос прокрутки (Windows 10/11)
        public static void ApplyDarkTheme(IntPtr hwnd)
        {
            try
            {
                if (hwnd == IntPtr.Zero) return;
                Native.SetWindowTheme(hwnd, "DarkMode_Explorer", null);
                Native.EnumChildWindows(hwnd, delegate(IntPtr h, IntPtr l)
                {
                    Native.SetWindowTheme(h, "DarkMode_Explorer", null);
                    return true;
                }, IntPtr.Zero);
            }
            catch { }
        }
    }

    public class Card : Panel
    {
        public int Radius = 2;
        public Color FillColor = Theme.Card;
        public Color BorderColor = Theme.Border;
        public bool DrawBorder = true;

        public Card()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Theme.Bg;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.FillRoundRect(g, r, Radius, FillColor);
            if (DrawBorder) Theme.DrawRoundRect(g, r, Radius, BorderColor, 1f);
        }
    }

    public class MetricCard : Control
    {
        public string TitleText = "";
        public Color AccentColor = Theme.Accent;
        public float MaxScale = 100f;
        private string valueText = "—";
        private string subText = "";
        private readonly List<float> history = new List<float>();

        public MetricCard()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
        }

        public void SetText(string value, string sub)
        {
            valueText = value;
            subText = sub;
            Invalidate();
        }

        public void SetTitle(string title)
        {
            TitleText = title;
            Invalidate();
        }

        public void Push(float value)
        {
            history.Add(value);
            if (history.Count > 72) history.RemoveAt(0);
            Invalidate();
        }

        public void ClearHistory()
        {
            history.Clear();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(BackColor);

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.FillRoundRect(g, r, 2, Theme.Card);
            Theme.DrawRoundRect(g, r, 2, Theme.Border, 1f);

            TextRenderer.DrawText(g, TitleText, Theme.F9, new Rectangle(18, 11, Width - 36, 20), Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(g, valueText, Theme.F27B, new Rectangle(16, 30, Width - 30, 46), Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(g, subText, Theme.F85, new Rectangle(18, 79, Width - 34, 20), Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            int chartLeft = 18;
            int chartTop = Height - 44;
            int chartW = Width - 36;
            int chartH = 26;
            if (chartW > 20 && chartH > 10)
            {
                using (Pen basePen = new Pen(Theme.Border, 1f))
                    g.DrawLine(basePen, chartLeft, chartTop + chartH, chartLeft + chartW, chartTop + chartH);

                if (history.Count >= 2)
                {
                    float max = MaxScale <= 0 ? 100f : MaxScale;
                    PointF[] pts = new PointF[history.Count];
                    for (int i = 0; i < history.Count; i++)
                    {
                        float v = history[i] / max;
                        if (v < 0) v = 0;
                        if (v > 1) v = 1;
                        float x = chartLeft + (float)i * chartW / (history.Count - 1);
                        float y = chartTop + chartH - v * chartH;
                        pts[i] = new PointF(x, y);
                    }
                    using (Pen pen = new Pen(AccentColor, 1.6f))
                    {
                        pen.LineJoin = LineJoin.Round;
                        pen.StartCap = LineCap.Round;
                        pen.EndCap = LineCap.Round;
                        g.DrawLines(pen, pts);
                    }
                    PointF last = pts[pts.Length - 1];
                    using (SolidBrush b = new SolidBrush(AccentColor))
                        g.FillEllipse(b, last.X - 2.5f, last.Y - 2.5f, 5f, 5f);
                }
            }
        }
    }

    public class InfoRow
    {
        public string Key = "";
        public string Value = "";
        public InfoRow(string key, string value) { Key = key; Value = value; }
    }

    public class InfoCard : Control
    {
        public string TitleText = "";
        public Color AccentColor = Theme.Accent;
        public List<InfoRow> Rows = new List<InfoRow>();

        public InfoCard()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            Height = 70;
        }

        public void SetData(string title, Color accent, List<InfoRow> rows)
        {
            TitleText = title;
            AccentColor = accent;
            Rows = rows;
            Height = 64 + Rows.Count * 24;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(BackColor);

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.FillRoundRect(g, r, 2, Theme.Card);
            Theme.DrawRoundRect(g, r, 2, Theme.Border, 1f);

            TextRenderer.DrawText(g, TitleText, Theme.F11B, new Rectangle(18, 11, Width - 36, 26), Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            using (Pen sep = new Pen(Theme.Border, 1f))
                g.DrawLine(sep, 18, 46, Width - 18, 46);

            int y = 55;
            int keyW = 140;
            foreach (InfoRow row in Rows)
            {
                TextRenderer.DrawText(g, row.Key, Theme.F9, new Rectangle(18, y, keyW, 20), Theme.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, row.Value, Theme.F9, new Rectangle(18 + keyW, y, Width - 18 - keyW - 14, 20), Theme.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                y += 24;
            }
        }
    }

    public enum NavIcon
    {
        System,
        Processes,
        Boost,
        Tweaks,
        Startup,
        Tools,
        Settings
    }

    public static class IconPainter
    {
        public static void DrawBolt(Graphics g, RectangleF rect, Color color)
        {
            float sx = rect.Width / 18f;
            float sy = rect.Height / 18f;
            PointF[] basePts = new PointF[]
            {
                new PointF(10.6f, 0.4f), new PointF(3.4f, 10.4f), new PointF(7.8f, 10.4f),
                new PointF(6.6f, 17.6f), new PointF(14.7f, 7.6f), new PointF(10.1f, 7.6f), new PointF(12.4f, 0.4f)
            };
            PointF[] pts = new PointF[basePts.Length];
            for (int i = 0; i < basePts.Length; i++)
                pts[i] = new PointF(rect.X + basePts[i].X * sx, rect.Y + basePts[i].Y * sy);
            using (SolidBrush b = new SolidBrush(color))
                g.FillPolygon(b, pts);
        }

        public static void DrawIcon(Graphics g, int x, int y, int size, Color c, NavIcon icon)
        {
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float scale = size / 18f;
            using (Pen pen = new Pen(c, 1.5f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                if (icon == NavIcon.System)
                {
                    RectangleF outer = new RectangleF(x + 3.5f * scale, y + 3.5f * scale, 11f * scale, 11f * scale);
                    g.DrawRectangle(pen, outer.X, outer.Y, outer.Width, outer.Height);
                    RectangleF inner = new RectangleF(x + 7f * scale, y + 7f * scale, 4f * scale, 4f * scale);
                    g.DrawRectangle(pen, inner.X, inner.Y, inner.Width, inner.Height);
                    for (int i = 0; i < 3; i++)
                    {
                        float p = (x + (5.5f + i * 3.2f) * scale);
                        g.DrawLine(pen, p, y + 0.8f * scale, p, y + 3.5f * scale);
                        g.DrawLine(pen, p, y + 14.5f * scale, p, y + 17.2f * scale);
                        float q = (y + (5.5f + i * 3.2f) * scale);
                        g.DrawLine(pen, x + 0.8f * scale, q, x + 3.5f * scale, q);
                        g.DrawLine(pen, x + 14.5f * scale, q, x + 17.2f * scale, q);
                    }
                }
                else if (icon == NavIcon.Processes)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        float yy = y + (4f + i * 5f) * scale;
                        using (SolidBrush b = new SolidBrush(c))
                            g.FillEllipse(b, x + 2.5f * scale, yy - 1.6f * scale, 3.2f * scale, 3.2f * scale);
                        g.DrawLine(pen, x + 8f * scale, yy, x + 16f * scale, yy);
                    }
                }
                else if (icon == NavIcon.Boost)
                {
                    DrawBolt(g, new RectangleF(x, y, size, size), c);
                }
                else if (icon == NavIcon.Tweaks)
                {
                    float[] ys = new float[] { 5f, 9f, 13f };
                    float[] kx = new float[] { 6.5f, 11.5f, 8f };
                    for (int i = 0; i < 3; i++)
                    {
                        float yy = y + ys[i] * scale;
                        g.DrawLine(pen, x + 2f * scale, yy, x + 16f * scale, yy);
                        using (SolidBrush b = new SolidBrush(c))
                            g.FillEllipse(b, x + (kx[i] - 2.2f) * scale, yy - 2.2f * scale, 4.4f * scale, 4.4f * scale);
                    }
                }
                else if (icon == NavIcon.Startup)
                {
                    g.DrawLine(pen, x + 9f * scale, y + 15.5f * scale, x + 9f * scale, y + 3.5f * scale);
                    g.DrawLine(pen, x + 5.3f * scale, y + 7.2f * scale, x + 9f * scale, y + 3.5f * scale);
                    g.DrawLine(pen, x + 12.7f * scale, y + 7.2f * scale, x + 9f * scale, y + 3.5f * scale);
                    g.DrawLine(pen, x + 4f * scale, y + 16.5f * scale, x + 14f * scale, y + 16.5f * scale);
                }
                else if (icon == NavIcon.Tools)
                {
                    RectangleF box = new RectangleF(x + 3f * scale, y + 6.8f * scale, 12f * scale, 9.2f * scale);
                    g.DrawRectangle(pen, box.X, box.Y, box.Width, box.Height);
                    g.DrawArc(pen, x + 6f * scale, y + 2.6f * scale, 6f * scale, 7f * scale, 180f, 180f);
                    g.DrawLine(pen, x + 3f * scale, y + 10.8f * scale, x + 15f * scale, y + 10.8f * scale);
                }
                else if (icon == NavIcon.Settings)
                {
                    float cx = x + size / 2f;
                    float cy = y + size / 2f;
                    float rIn = 4.2f * scale;
                    float r1 = 5.6f * scale;
                    float r2 = 8.4f * scale;
                    g.DrawEllipse(pen, cx - rIn, cy - rIn, rIn * 2, rIn * 2);
                    for (int i = 0; i < 8; i++)
                    {
                        double a = i * Math.PI / 4.0;
                        float x1 = cx + (float)Math.Cos(a) * r1;
                        float y1 = cy + (float)Math.Sin(a) * r1;
                        float x2 = cx + (float)Math.Cos(a) * r2;
                        float y2 = cy + (float)Math.Sin(a) * r2;
                        g.DrawLine(pen, x1, y1, x2, y2);
                    }
                }
            }
            g.SmoothingMode = old;
        }
    }

    public class NavButton : Control
    {
        private bool active;
        private bool hover;
        private NavIcon icon;

        public NavButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Sidebar;
            Cursor = Cursors.Hand;
            Height = 44;
            Font = Theme.F10;
        }

        public NavIcon Icon
        {
            get { return icon; }
            set { icon = value; Invalidate(); }
        }

        public bool Active
        {
            get { return active; }
            set { active = value; Invalidate(); }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.Default;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(BackColor);

            if (active)
            {
                using (SolidBrush b = new SolidBrush(Theme.Card))
                    g.FillRectangle(b, 8, 3, Width - 16, Height - 6);
                using (SolidBrush ab = new SolidBrush(Theme.Accent))
                    g.FillRectangle(ab, 8, 11, 2, Height - 22);
            }
            else if (hover)
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(21, 21, 21)))
                    g.FillRectangle(b, 8, 3, Width - 16, Height - 6);
            }

            Color iconColor = active ? Theme.Accent : (hover ? Theme.Text : Theme.Muted);
            Color textColor = active ? Theme.Text : (hover ? Theme.Text : Theme.Muted);
            IconPainter.DrawIcon(g, 22, (Height - 18) / 2, 18, iconColor, icon);

            TextRenderer.DrawText(g, Text, active ? Theme.F10B : Theme.F10,
                new Rectangle(52, 0, Width - 62, Height), textColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    public class BoostButton : Control
    {
        private bool active;
        private bool hover;

        public BoostButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Card;
            Cursor = Cursors.Hand;
            Size = new Size(190, 190);
        }

        public bool Active
        {
            get { return active; }
            set { active = value; Invalidate(); }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(BackColor);

            int size = Math.Min(Width, Height);
            RectangleF circle = new RectangleF((Width - size) / 2f + 6, (Height - size) / 2f + 6, size - 12, size - 12);

            Color fill;
            Color border;
            Color boltColor;
            Color titleColor;
            Color labelColor;

            if (active)
            {
                fill = hover ? Theme.Blend(Theme.Accent, Color.White, 0.10) : Theme.Accent;
                border = Theme.Accent;
                boltColor = Theme.Bg;
                titleColor = Theme.Bg;
                labelColor = Color.FromArgb(200, Theme.Bg);
            }
            else
            {
                fill = hover ? Theme.CardAlt : Theme.Card;
                border = hover ? Theme.Blend(Theme.Accent, Theme.Text, 0.35) : Theme.Accent;
                boltColor = border;
                titleColor = Theme.Text;
                labelColor = Theme.Muted;
            }

            using (SolidBrush fb = new SolidBrush(fill))
                g.FillEllipse(fb, circle);
            using (Pen bp = new Pen(border, 1.6f))
                g.DrawEllipse(bp, circle);

            float bw = circle.Width * 0.26f;
            float bh = circle.Height * 0.36f;
            RectangleF bolt = new RectangleF(circle.X + (circle.Width - bw) / 2f, circle.Y + circle.Height * 0.16f, bw, bh);
            IconPainter.DrawBolt(g, bolt, boltColor);

            string label = active ? "ВЫКЛЮЧИТЬ" : "ВКЛЮЧИТЬ";
            TextRenderer.DrawText(g, "ТУРБО-РЕЖИМ", Theme.F9B,
                new Rectangle((int)circle.X, (int)(circle.Y + circle.Height * 0.57f), (int)circle.Width, 18),
                titleColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, label, Theme.F85,
                new Rectangle((int)circle.X, (int)(circle.Y + circle.Height * 0.70f), (int)circle.Width, 18),
                labelColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    public class ToggleSwitch : Control
    {
        private bool isChecked;
        private bool hover;
        private string labelText = "";
        public Color AccentColor = Theme.Accent;

        public event EventHandler CheckedChanged;

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            Cursor = Cursors.Hand;
            Height = 28;
            Width = 120;
        }

        public bool Checked
        {
            get { return isChecked; }
            set
            {
                if (isChecked == value) return;
                isChecked = value;
                Invalidate();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            }
        }

        public string LabelText
        {
            get { return labelText; }
            set
            {
                labelText = value ?? "";
                UpdateWidth();
                Invalidate();
            }
        }

        public void UpdateWidth()
        {
            Size ts = TextRenderer.MeasureText(labelText, Theme.F9, new Size(2000, 24), TextFormatFlags.NoPrefix);
            Width = 50 + ts.Width + 4;
        }

        protected override void OnClick(EventArgs e)
        {
            if (Enabled)
            {
                Checked = !Checked;
            }
            base.OnClick(e);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(BackColor);

            Rectangle track = new Rectangle(0, 4, 40, 20);
            Color fill;
            Color border;
            Color knob;

            if (!Enabled)
            {
                fill = isChecked ? Theme.Blend(AccentColor, BackColor, 0.6) : Theme.Card;
                border = Theme.Border;
                knob = isChecked ? Theme.Bg : Theme.Muted;
            }
            else if (isChecked)
            {
                fill = hover ? Theme.Blend(AccentColor, Color.White, 0.10) : AccentColor;
                border = fill;
                knob = Theme.Bg;
            }
            else
            {
                fill = hover ? Theme.CardAlt : Theme.Card;
                border = hover ? Theme.Blend(Theme.Border, Theme.Text, 0.3) : Theme.Border;
                knob = hover ? Theme.Text : Theme.Muted;
            }

            Theme.FillRoundRect(g, track, 2, fill);
            Theme.DrawRoundRect(g, track, 2, border, 1f);

            Rectangle knobRect = new Rectangle(isChecked ? 24 : 4, 8, 12, 12);
            Theme.FillRoundRect(g, knobRect, 1, knob);

            TextRenderer.DrawText(g, labelText, Theme.F9, new Rectangle(50, 0, Width - 50, Height),
                Enabled ? Theme.Text : Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    public class AccentButton : Button
    {
        public Color FillColor = Theme.CardAlt;
        public Color HoverColor = Color.FromArgb(42, 42, 42);
        public Color BorderColor = Theme.Border;
        public Color DisabledColor = Color.FromArgb(26, 26, 26);
        public Color TextColor = Theme.Text;
        public int Radius = 2;
        private bool hover;

        public AccentButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            BackColor = Theme.Bg;
            Font = Theme.F9B;
            ForeColor = Theme.Text;
            Cursor = Cursors.Hand;
            Height = 34;
            UseVisualStyleBackColor = false;
        }

        public void SetColors(Color fill, Color hoverCol, Color text, Color surface)
        {
            FillColor = fill;
            HoverColor = hoverCol;
            TextColor = text;
            BackColor = surface;
            BorderColor = Theme.Border;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(BackColor);

            Color fill = Enabled ? (hover ? HoverColor : FillColor) : DisabledColor;
            Color border = Enabled ? (hover ? Theme.Blend(BorderColor, Theme.Text, 0.25) : BorderColor) : Theme.Border;
            Color textCol = Enabled ? TextColor : Theme.Muted;

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.FillRoundRect(g, r, Radius, fill);
            Theme.DrawRoundRect(g, r, Radius, border, 1f);

            TextRenderer.DrawText(g, Text, Font, ClientRectangle, textCol,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    public class Pill : Control
    {
        public Color TextColor = Theme.Muted;
        public Color PillColor = Theme.Bg;

        public Pill()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            Height = 28;
            Width = 140;
            Font = Theme.F9B;
        }

        public void SetPill(string text, Color textColor, Color backColor)
        {
            Text = text;
            TextColor = textColor;
            PillColor = backColor;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(BackColor);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.FillRoundRect(g, r, 2, PillColor);
            Theme.DrawRoundRect(g, r, 2, TextColor, 1f);
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, TextColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    public class LogoControl : Control
    {
        public LogoControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Sidebar;
            Size = new Size(230, 86);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(BackColor);

            Rectangle logo = new Rectangle(20, 24, 38, 38);
            Theme.DrawRoundRect(g, logo, 3, Theme.Accent, 1.5f);
            IconPainter.DrawIcon(g, 25, 29, 28, Theme.Accent, NavIcon.Tweaks);

            TextRenderer.DrawText(g, "Наладчик", Theme.FLogo, new Rectangle(70, 21, 152, 28), Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, "ПОМОЩНИК ПО ПК", Theme.FTag, new Rectangle(71, 50, 152, 16), Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    public class TweakRow : Panel
    {
        private Label titleLbl;
        private Label descLbl;
        public ToggleSwitch Toggle;

        public TweakRow(string title, string description)
        {
            BackColor = Theme.Bg;
            Height = 68;
            DoubleBuffered = true;

            titleLbl = new Label();
            titleLbl.Text = title;
            titleLbl.Font = Theme.F10B;
            titleLbl.ForeColor = Theme.Text;
            titleLbl.BackColor = Theme.Bg;
            titleLbl.AutoSize = false;
            titleLbl.AutoEllipsis = true;
            Controls.Add(titleLbl);

            descLbl = new Label();
            descLbl.Text = description;
            descLbl.Font = Theme.F9;
            descLbl.ForeColor = Theme.Muted;
            descLbl.BackColor = Theme.Bg;
            descLbl.AutoSize = false;
            descLbl.AutoEllipsis = true;
            Controls.Add(descLbl);

            Toggle = new ToggleSwitch();
            Toggle.LabelText = "";
            Toggle.BackColor = Theme.Bg;
            Toggle.Size = new Size(44, 28);
            Controls.Add(Toggle);

            Resize += delegate { LayoutRow(); };
        }

        private void LayoutRow()
        {
            int w = Width;
            if (w < 120) return;
            Toggle.Location = new Point(w - 46, 20);
            int tw = w - 66;
            titleLbl.SetBounds(0, 10, tw, 22);
            descLbl.SetBounds(0, 34, tw, 22);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen p = new Pen(Theme.Border, 1f))
                e.Graphics.DrawLine(p, 0, Height - 1, Width, Height - 1);
        }
    }

    public class ActionRow : Panel
    {
        public AccentButton Button;
        private Label titleLbl;
        private Label descLbl;

        public ActionRow(string title, string description, string buttonText, int buttonWidth)
        {
            BackColor = Theme.Bg;
            Height = 64;
            DoubleBuffered = true;

            titleLbl = new Label();
            titleLbl.Text = title;
            titleLbl.Font = Theme.F10B;
            titleLbl.ForeColor = Theme.Text;
            titleLbl.BackColor = Theme.Bg;
            titleLbl.AutoSize = false;
            titleLbl.AutoEllipsis = true;
            Controls.Add(titleLbl);

            descLbl = new Label();
            descLbl.Text = description;
            descLbl.Font = Theme.F9;
            descLbl.ForeColor = Theme.Muted;
            descLbl.BackColor = Theme.Bg;
            descLbl.AutoSize = false;
            descLbl.AutoEllipsis = true;
            Controls.Add(descLbl);

            Button = new AccentButton();
            Button.Text = buttonText;
            Button.Height = 32;
            Button.Width = buttonWidth;
            Button.BackColor = Theme.Bg;
            Button.SetColors(Theme.CardAlt, Color.FromArgb(42, 42, 42), Theme.Text, Theme.Bg);
            Controls.Add(Button);

            Resize += delegate { LayoutRow(); };
        }

        public void SetDescription(string text)
        {
            descLbl.Text = text;
        }

        private void LayoutRow()
        {
            int w = Width;
            if (w < 200) return;
            Button.Location = new Point(w - Button.Width - 2, 16);
            int tw = w - Button.Width - 20;
            titleLbl.SetBounds(0, 9, tw, 22);
            descLbl.SetBounds(0, 32, tw, 22);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen p = new Pen(Theme.Border, 1f))
                e.Graphics.DrawLine(p, 0, Height - 1, Width, Height - 1);
        }
    }

    public class PlaceholderTextBox : TextBox
    {
        private string placeholder = "";
        private bool showingPlaceholder;

        public PlaceholderTextBox()
        {
            BorderStyle = BorderStyle.None;
            BackColor = Theme.Card;
            ForeColor = Theme.Text;
            Font = Theme.F9;
        }

        public string Placeholder
        {
            get { return placeholder; }
            set
            {
                placeholder = value ?? "";
                if (!Focused && Text.Length == 0) ShowPlaceholder();
            }
        }

        public string RealText
        {
            get { return showingPlaceholder ? "" : Text; }
        }

        private void ShowPlaceholder()
        {
            showingPlaceholder = true;
            Text = placeholder;
            ForeColor = Theme.Muted;
            Select(0, 0);
        }

        protected override void OnEnter(EventArgs e)
        {
            if (showingPlaceholder)
            {
                showingPlaceholder = false;
                Text = "";
                ForeColor = Theme.Text;
            }
            base.OnEnter(e);
        }

        protected override void OnLeave(EventArgs e)
        {
            if (Text.Length == 0)
            {
                ShowPlaceholder();
            }
            base.OnLeave(e);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            if (!showingPlaceholder && ForeColor != Theme.Text)
                ForeColor = Theme.Text;
            base.OnTextChanged(e);
        }
    }
}
