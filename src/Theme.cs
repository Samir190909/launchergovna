using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;

namespace CnfLauncher
{
    internal static class Theme
    {
        // Deep blue-black base with a warm, sunset-coloured accent.
        public static readonly Color Bg = Color.FromArgb(11, 14, 21);
        public static readonly Color Sidebar = Color.FromArgb(15, 19, 28);
        public static readonly Color Panel = Color.FromArgb(18, 24, 36);
        public static readonly Color PanelHover = Color.FromArgb(24, 33, 49);
        public static readonly Color PanelRaised = Color.FromArgb(22, 30, 45);
        public static readonly Color Inset = Color.FromArgb(11, 15, 24);
        public static readonly Color Border = Color.FromArgb(35, 45, 64);
        public static readonly Color BorderHover = Color.FromArgb(60, 78, 108);
        public static readonly Color BorderWarm = Color.FromArgb(124, 80, 76);
        public static readonly Color Text = Color.FromArgb(245, 241, 233);
        public static readonly Color TextSoft = Color.FromArgb(218, 224, 235);
        public static readonly Color Muted = Color.FromArgb(142, 153, 174);
        public static readonly Color Dim = Color.FromArgb(92, 105, 128);
        public static readonly Color Accent = Color.FromArgb(255, 145, 111);
        public static readonly Color AccentWarm = Color.FromArgb(255, 190, 124);
        public static readonly Color AccentHot = Color.FromArgb(255, 108, 112);
        public static readonly Color AccentPink = Color.FromArgb(255, 97, 119);
        public static readonly Color Ink = Color.FromArgb(27, 17, 30);
        public static readonly Color Green = Color.FromArgb(89, 220, 168);
        public static readonly Color GreenSoft = Color.FromArgb(125, 230, 193);
        public static readonly Color Teal = Color.FromArgb(88, 215, 201);
        public static readonly Color Red = Color.FromArgb(255, 113, 122);
        public static readonly Color Amber = Color.FromArgb(255, 198, 126);
        public static readonly Color TerminalText = Color.FromArgb(163, 176, 200);

        private static readonly Dictionary<string, Font> FontCache = new Dictionary<string, Font>();

        public static Font Font(float pixelSize, bool semibold, string family)
        {
            string styleName = semibold ? "Semibold" : "Regular";
            string key = family + "|" + styleName + "|" + pixelSize.ToString(System.Globalization.CultureInfo.InvariantCulture);
            Font f;
            if (!FontCache.TryGetValue(key, out f))
            {
                FontStyle fs = FontStyle.Regular;
                string realFamily = family;
                if (semibold && family == "Segoe UI") realFamily = "Segoe UI Semibold";
                else if (semibold) fs = FontStyle.Bold;
                try { f = new Font(realFamily, pixelSize, fs, GraphicsUnit.Pixel); }
                catch { f = new Font("Segoe UI", pixelSize, FontStyle.Regular, GraphicsUnit.Pixel); }
                FontCache[key] = f;
            }
            return f;
        }

        public static Font Ui(float px, bool semibold = false)
        {
            return Font(px, semibold, "Segoe UI");
        }

        public static Font Display(float px)
        {
            return Font(px, true, "Bahnschrift");
        }

        public static Font Mono(float px)
        {
            return Font(px, false, "Cascadia Mono");
        }

        public static Font MonoBold(float px)
        {
            return Font(px, true, "Cascadia Mono");
        }

        public static Color A(Color c, int alpha)
        {
            return Color.FromArgb(Math.Max(0, Math.Min(255, alpha)), c.R, c.G, c.B);
        }

        public static Color A(int r, int g, int b, int alpha)
        {
            return Color.FromArgb(Math.Max(0, Math.Min(255, alpha)), r, g, b);
        }

        public static Color Mix(Color a, Color b, float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return Color.FromArgb(
                (int)Math.Round(a.A + (b.A - a.A) * t),
                (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t),
                (int)Math.Round(a.B + (b.B - a.B) * t));
        }
    }

    internal static class Draw
    {
        private static readonly StringFormat Tight = MakeTight();
        private static readonly StringFormat EllipsisLeft = MakeEllipsis(StringAlignment.Near);
        private static readonly StringFormat EllipsisRight = MakeEllipsis(StringAlignment.Far);
        private static readonly StringFormat EllipsisCenter = MakeEllipsis(StringAlignment.Center);

        private static StringFormat MakeTight()
        {
            StringFormat sf = (StringFormat)StringFormat.GenericTypographic.Clone();
            sf.FormatFlags |= StringFormatFlags.NoWrap;
            sf.Trimming = StringTrimming.None;
            return sf;
        }

        private static StringFormat MakeEllipsis(StringAlignment align)
        {
            StringFormat sf = (StringFormat)StringFormat.GenericTypographic.Clone();
            sf.FormatFlags |= StringFormatFlags.NoWrap;
            sf.Trimming = StringTrimming.EllipsisCharacter;
            sf.Alignment = align;
            return sf;
        }

        public static void Quality(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.CompositingQuality = CompositingQuality.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        }

        public static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float max = Math.Min(r.Width, r.Height) / 2f;
            if (radius <= 0.01f) { path.AddRectangle(r); return path; }
            radius = Math.Min(radius, max);
            float d = radius * 2f;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillRound(Graphics g, Color color, RectangleF r, float radius)
        {
            using (GraphicsPath p = RoundRect(r, radius))
            using (SolidBrush b = new SolidBrush(color))
                g.FillPath(b, p);
        }

        public static void StrokeRound(Graphics g, Color color, float width, RectangleF r, float radius)
        {
            using (GraphicsPath p = RoundRect(r, radius))
            using (Pen pen = new Pen(color, width))
            {
                pen.Alignment = PenAlignment.Center;
                g.DrawPath(pen, p);
            }
        }

        public static void FillRoundGradient(Graphics g, RectangleF r, float radius, Color a, Color b, float angle)
        {
            using (GraphicsPath p = RoundRect(r, radius))
            using (LinearGradientBrush br = new LinearGradientBrush(r, a, b, angle))
                g.FillPath(br, p);
        }

        public static void FillGlow(Graphics g, RectangleF r, Color color)
        {
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(r);
                using (PathGradientBrush b = new PathGradientBrush(p))
                {
                    b.CenterPoint = new PointF(r.X + r.Width / 2f, r.Y + r.Height / 2f);
                    b.CenterColor = color;
                    Color[] surround = new Color[p.PointCount];
                    Color clear = Color.FromArgb(0, color.R, color.G, color.B);
                    for (int i = 0; i < surround.Length; i++) surround[i] = clear;
                    b.SurroundColors = surround;
                    g.FillPath(b, p);
                }
            }
        }

        public static float Measure(Graphics g, string text, Font font)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            return g.MeasureString(text, font, new PointF(0, 0), Tight).Width;
        }

        public static void Text(Graphics g, string text, Font font, Color color, float x, float y)
        {
            if (string.IsNullOrEmpty(text)) return;
            using (SolidBrush b = new SolidBrush(color))
                g.DrawString(text, font, b, new PointF(x, y), Tight);
        }

        public static void TextRight(Graphics g, string text, Font font, Color color, float right, float y)
        {
            float w = Measure(g, text, font);
            Text(g, text, font, color, right - w, y);
        }

        public static void TextCentered(Graphics g, string text, Font font, Color color, RectangleF area)
        {
            float w = Measure(g, text, font);
            float h = font.GetHeight(g);
            Text(g, text, font, color, area.X + (area.Width - w) / 2f, area.Y + (area.Height - h) / 2f);
        }

        public static void TextClipped(Graphics g, string text, Font font, Color color, RectangleF rect, bool right)
        {
            if (string.IsNullOrEmpty(text)) return;
            using (SolidBrush b = new SolidBrush(color))
            {
                StringFormat f = (right ? EllipsisRight : EllipsisLeft).Clone() as StringFormat;
                f.FormatFlags |= StringFormatFlags.NoWrap;
                f.Trimming = StringTrimming.EllipsisCharacter;
                g.DrawString(text, font, b, rect, f);
                f.Dispose();
            }
        }

        public static void TextCenteredClipped(Graphics g, string text, Font font, Color color, RectangleF rect)
        {
            if (string.IsNullOrEmpty(text)) return;
            using (SolidBrush b = new SolidBrush(color))
            {
                StringFormat f = EllipsisCenter.Clone() as StringFormat;
                f.FormatFlags |= StringFormatFlags.NoWrap;
                f.LineAlignment = StringAlignment.Center;
                f.Trimming = StringTrimming.EllipsisCharacter;
                g.DrawString(text, font, b, rect, f);
                f.Dispose();
            }
        }

        /// <summary>Uppercase caption with letter spacing, drawn glyph by glyph.</summary>
        public static float Spaced(Graphics g, string text, Font font, Color color, float x, float y, float tracking)
        {
            float cx = x;
            using (SolidBrush b = new SolidBrush(color))
            {
                foreach (char ch in text)
                {
                    string s = ch.ToString();
                    float w;
                    if (ch == ' ')
                    {
                        w = font.Size * 0.32f;
                    }
                    else
                    {
                        w = g.MeasureString(s, font, new PointF(0, 0), Tight).Width;
                        g.DrawString(s, font, b, new PointF(cx, y), Tight);
                    }
                    cx += w + tracking;
                }
            }
            return cx - tracking - x;
        }

        public static float SpacedWidth(Graphics g, string text, Font font, float tracking)
        {
            float total = 0f;
            foreach (char ch in text)
            {
                total += ch == ' ' ? font.Size * 0.32f : g.MeasureString(ch.ToString(), font, new PointF(0, 0), Tight).Width;
                total += tracking;
            }
            return Math.Max(0f, total - tracking);
        }
    }

    internal enum IconKind
    {
        Play,
        Stop,
        Home,
        Sliders,
        Log,
        Folder,
        Edit,
        ArrowRight,
        External,
        Refresh,
        Minimize,
        Close,
        Check,
        Warning,
        Info,
        Document,
        ChevronRight,
        Controller,
        Power
    }

    internal static class VectorIcon
    {
        public static void Draw(Graphics g, IconKind kind, RectangleF box, Color color, float stroke)
        {
            GraphicsState state = g.Save();
            try
            {
                g.TranslateTransform(box.X, box.Y);
                float sx = box.Width / 24f;
                float sy = box.Height / 24f;
                g.ScaleTransform(sx, sy);
                // The pen is scaled together with the 24x24 view box; compensate so "stroke" stays in UI pixels.
                float pw = stroke / ((sx + sy) / 2f);
                using (Pen pen = new Pen(color, pw))
                using (SolidBrush fill = new SolidBrush(color))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    switch (kind)
                    {
                        case IconKind.Play:
                            g.FillPolygon(fill, new PointF[] { new PointF(7.5f, 4.5f), new PointF(20f, 12f), new PointF(7.5f, 19.5f) });
                            break;
                        case IconKind.Stop:
                            using (GraphicsPath p = CnfLauncher.Draw.RoundRect(new RectangleF(6f, 6f, 12f, 12f), 2.6f))
                                g.FillPath(fill, p);
                            break;
                        case IconKind.Home:
                            g.DrawLines(pen, new PointF[] { new PointF(3f, 11.2f), new PointF(12f, 3.3f), new PointF(21f, 11.2f) });
                            g.DrawLines(pen, new PointF[] { new PointF(5.5f, 9.5f), new PointF(5.5f, 20.2f), new PointF(18.5f, 20.2f), new PointF(18.5f, 9.5f) });
                            g.DrawLines(pen, new PointF[] { new PointF(9.8f, 20.2f), new PointF(9.8f, 14f), new PointF(14.2f, 14f), new PointF(14.2f, 20.2f) });
                            break;
                        case IconKind.Sliders:
                            g.DrawLine(pen, 3.5f, 6.5f, 20.5f, 6.5f);
                            g.DrawLine(pen, 3.5f, 12f, 20.5f, 12f);
                            g.DrawLine(pen, 3.5f, 17.5f, 20.5f, 17.5f);
                            g.FillEllipse(fill, 7.3f, 4.3f, 4.4f, 4.4f);
                            g.FillEllipse(fill, 13.1f, 9.8f, 4.4f, 4.4f);
                            g.FillEllipse(fill, 6.3f, 15.3f, 4.4f, 4.4f);
                            break;
                        case IconKind.Log:
                            using (GraphicsPath p = CnfLauncher.Draw.RoundRect(new RectangleF(4f, 3f, 16f, 18f), 3f))
                                g.DrawPath(pen, p);
                            g.DrawLine(pen, 8f, 9f, 16f, 9f);
                            g.DrawLine(pen, 8f, 13f, 16f, 13f);
                            g.DrawLine(pen, 8f, 17f, 13f, 17f);
                            break;
                        case IconKind.Folder:
                            using (GraphicsPath p = new GraphicsPath())
                            {
                                p.AddLines(new PointF[] {
                                    new PointF(3f, 7f), new PointF(3f, 18.5f),
                                    new PointF(5f, 20f), new PointF(19f, 20f),
                                    new PointF(21f, 18.5f), new PointF(21f, 8.7f),
                                    new PointF(19f, 7.2f), new PointF(12.2f, 7.2f),
                                    new PointF(10f, 4.5f), new PointF(4.5f, 4.5f),
                                    new PointF(3f, 6.2f)
                                });
                                p.CloseFigure();
                                g.DrawPath(pen, p);
                            }
                            break;
                        case IconKind.Edit:
                            g.DrawLines(pen, new PointF[] { new PointF(16.2f, 3.6f), new PointF(20.4f, 7.8f), new PointF(8.3f, 19.9f), new PointF(3.5f, 20.5f), new PointF(4.1f, 15.7f), new PointF(16.2f, 3.6f) });
                            g.DrawLine(pen, 14.4f, 5.4f, 18.6f, 9.6f);
                            break;
                        case IconKind.ArrowRight:
                            g.DrawLine(pen, 4f, 12f, 20f, 12f);
                            g.DrawLines(pen, new PointF[] { new PointF(14f, 6f), new PointF(20f, 12f), new PointF(14f, 18f) });
                            break;
                        case IconKind.External:
                            g.DrawLines(pen, new PointF[] { new PointF(9.5f, 5f), new PointF(5f, 5f), new PointF(5f, 19f), new PointF(19f, 19f), new PointF(19f, 14.5f) });
                            g.DrawLine(pen, 11f, 13f, 20f, 4f);
                            g.DrawLines(pen, new PointF[] { new PointF(14.5f, 4f), new PointF(20f, 4f), new PointF(20f, 9.5f) });
                            break;
                        case IconKind.Refresh:
                            g.DrawArc(pen, 4f, 4f, 16f, 16f, -55f, 285f);
                            g.DrawLines(pen, new PointF[] { new PointF(16.8f, 4.2f), new PointF(17.4f, 9.2f), new PointF(12.5f, 8.6f) });
                            break;
                        case IconKind.Minimize:
                            g.DrawLine(pen, 5f, 12f, 19f, 12f);
                            break;
                        case IconKind.Close:
                            g.DrawLine(pen, 6.3f, 6.3f, 17.7f, 17.7f);
                            g.DrawLine(pen, 17.7f, 6.3f, 6.3f, 17.7f);
                            break;
                        case IconKind.Check:
                            g.DrawLines(pen, new PointF[] { new PointF(4.5f, 12.6f), new PointF(9.7f, 17.8f), new PointF(19.5f, 6.5f) });
                            break;
                        case IconKind.Warning:
                            g.DrawLine(pen, 12f, 4f, 12f, 13.5f);
                            g.FillEllipse(fill, 10.8f, 17f, 2.4f, 2.4f);
                            break;
                        case IconKind.Info:
                            g.DrawEllipse(pen, 4f, 4f, 16f, 16f);
                            g.DrawLine(pen, 12f, 10.8f, 12f, 16.3f);
                            g.FillEllipse(fill, 10.8f, 7.3f, 2.4f, 2.4f);
                            break;
                        case IconKind.Document:
                            g.DrawLines(pen, new PointF[] { new PointF(6f, 3f), new PointF(14.2f, 3f), new PointF(19f, 8f), new PointF(19f, 21f), new PointF(6f, 21f), new PointF(6f, 3f) });
                            g.DrawLines(pen, new PointF[] { new PointF(14.2f, 3f), new PointF(14.2f, 8f), new PointF(19f, 8f) });
                            g.DrawLine(pen, 9f, 12.5f, 16f, 12.5f);
                            g.DrawLine(pen, 9f, 16.5f, 14.2f, 16.5f);
                            break;
                        case IconKind.ChevronRight:
                            g.DrawLines(pen, new PointF[] { new PointF(9.5f, 5.5f), new PointF(16f, 12f), new PointF(9.5f, 18.5f) });
                            break;
                        case IconKind.Controller:
                            using (GraphicsPath p = CnfLauncher.Draw.RoundRect(new RectangleF(2f, 6.5f, 20f, 11f), 5f))
                                g.DrawPath(pen, p);
                            g.DrawLine(pen, 7.7f, 9.7f, 7.7f, 14.3f);
                            g.DrawLine(pen, 5.4f, 12f, 10f, 12f);
                            g.FillEllipse(fill, 14.3f, 9.7f, 2.1f, 2.1f);
                            g.FillEllipse(fill, 17.3f, 12.3f, 2.1f, 2.1f);
                            break;
                        case IconKind.Power:
                            g.DrawArc(pen, 4.2f, 4.7f, 15.6f, 15.6f, -55f, 290f);
                            g.DrawLine(pen, 12f, 3f, 12f, 12.5f);
                            break;
                    }
                }
            }
            finally
            {
                g.Restore(state);
            }
        }
    }
}
