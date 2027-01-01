using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CnfLauncher
{
    internal sealed partial class LauncherForm
    {
        private void DrawBackdrop(Graphics g)
        {
            using (SolidBrush b = new SolidBrush(Theme.Bg))
                g.FillRectangle(b, 0f, 0f, UiWidth, UiHeight);

            // A sunset glow in the upper-right corner and a quieter teal glow below it.
            Draw.FillGlow(g, new RectangleF(566f, -245f, 620f, 620f), Theme.A(Theme.AccentHot, 66));
            Draw.FillGlow(g, new RectangleF(690f, -135f, 360f, 360f), Theme.A(Theme.AccentWarm, 44));
            Draw.FillGlow(g, new RectangleF(650f, 370f, 480f, 480f), Theme.A(Theme.Teal, 26));

            // Sparse dot grid, only in the ambient part of the window. Cards hide the rest.
            using (SolidBrush dots = new SolidBrush(Theme.A(Theme.Muted, 24)))
            {
                for (int y = 76; y <= 524; y += 16)
                {
                    for (int x = 764; x <= 852; x += 16)
                        g.FillEllipse(dots, x, y, 1.6f, 1.6f);
                }
            }

            using (LinearGradientBrush side = new LinearGradientBrush(
                new RectangleF(0, 0, 218, UiHeight),
                Color.FromArgb(17, 22, 33), Color.FromArgb(13, 17, 26), 90f))
                g.FillRectangle(side, 0f, 0f, 218f, UiHeight);
            Draw.FillGlow(g, new RectangleF(-170f, -160f, 380f, 380f), Theme.A(Theme.AccentWarm, 26));
            using (Pen edge = new Pen(Color.FromArgb(30, 39, 56), 1f))
                g.DrawLine(edge, 218.5f, 0f, 218.5f, UiHeight);
        }

        private void DrawSidebar(Graphics g)
        {
            // Brand mark.
            RectangleF mark = new RectangleF(26f, 28f, 40f, 40f);
            Draw.FillRoundGradient(g, mark, 12f, Theme.AccentWarm, Theme.AccentHot, 0f);
            Draw.StrokeRound(g, Color.FromArgb(56, 255, 242, 226), 1f, new RectangleF(26.7f, 28.7f, 38.6f, 38.6f), 11.5f);
            VectorIcon.Draw(g, IconKind.Play, new RectangleF(34f, 36f, 24f, 24f), Theme.Ink, 2f);

            Font brandFont = Theme.Display(28f);
            Draw.Text(g, "CNF", brandFont, Theme.Text, 78f, 26f);
            float brandW = Draw.Measure(g, "CNF", brandFont);
            RectangleF badge = new RectangleF(78f + brandW + 7f, 36f, 36f, 20f);
            Draw.FillRound(g, Color.FromArgb(46, 255, 132, 102), badge, 7f);
            Draw.StrokeRound(g, Color.FromArgb(98, 255, 146, 108), 1f, badge, 7f);
            Draw.TextCentered(g, "2.0", Theme.Ui(10.2f, true), Theme.AccentWarm, new RectangleF(badge.X, badge.Y - 1f, badge.Width, badge.Height));

            Draw.Spaced(g, "ИГРОВОЙ ЛАУНЧЕР", Theme.Ui(9.1f, true), Color.FromArgb(112, 125, 149), 28f, 82f, 1.55f);
            using (Pen divider = new Pen(Color.FromArgb(31, 40, 57), 1f))
                g.DrawLine(divider, 26f, 114.5f, 192f, 114.5f);

            string[] titles = { "Главная", "Настройки", "Журнал" };
            IconKind[] icons = { IconKind.Home, IconKind.Sliders, IconKind.Log };
            Page[] pages = { Page.Home, Page.Settings, Page.Logs };
            string[] ids = { "nav:home", "nav:settings", "nav:logs" };
            Font navActive = Theme.Ui(13.4f, true);
            Font navIdle = Theme.Ui(13.4f, false);
            for (int i = 0; i < 3; i++)
            {
                RectangleF r = new RectangleF(18f, 132f + i * 53f, 182f, 46f);
                bool active = _page == pages[i];
                bool hover = _hoverId == ids[i];
                if (active)
                {
                    Draw.FillRoundGradient(g, r, 13f, Color.FromArgb(37, 48, 70), Color.FromArgb(24, 33, 51), 0f);
                    Draw.StrokeRound(g, Color.FromArgb(57, 73, 102), 1f, new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f), 12.5f);
                    Draw.FillRoundGradient(g, new RectangleF(r.X, r.Y + 12f, 3f, 22f), 1.5f, Theme.AccentWarm, Theme.AccentHot, 90f);
                }
                else if (hover)
                {
                    Draw.FillRound(g, _pressedId == ids[i] ? Color.FromArgb(20, 28, 42) : Color.FromArgb(25, 34, 50), r, 13f);
                }
                Color iconColor = active ? Theme.AccentWarm : (hover ? Theme.TextSoft : Color.FromArgb(125, 138, 162));
                VectorIcon.Draw(g, icons[i], new RectangleF(r.X + 21f, r.Y + 13f, 20f, 20f), iconColor, 1.65f);
                Color textColor = active ? Theme.Text : (hover ? Theme.TextSoft : Theme.Muted);
                Font font = active ? navActive : navIdle;
                float textY = r.Y + (r.Height - font.GetHeight(g)) / 2f - 1.1f;
                Draw.Text(g, titles[i], font, textColor, r.X + 51f, textY);
                Page target = pages[i];
                AddHot(ids[i], r, delegate { GoPage(target); });
            }

            // CNF runtime status card.
            RectangleF status = new RectangleF(18f, 456f, 182f, 58f);
            Draw.FillRound(g, Color.FromArgb(18, 25, 38), status, 14f);
            Draw.StrokeRound(g, Color.FromArgb(33, 44, 63), 1f, new RectangleF(status.X + 0.5f, status.Y + 0.5f, status.Width - 1f, status.Height - 1f), 13.5f);
            if (_cnf != null)
            {
                Draw.FillGlow(g, new RectangleF(24f, 462f, 22f, 22f), Theme.A(Theme.Green, 85));
                using (SolidBrush b = new SolidBrush(Theme.Green))
                    g.FillEllipse(b, 31.2f, 469.2f, 7.6f, 7.6f);
                Draw.Text(g, "CNF 2.0 найден", Theme.Ui(12f, true), Theme.TextSoft, 47f, 466f);
                string second = _cnf.BuildLabel.Length > 0 ? "сборка " + _cnf.BuildLabel : "готов к запуску";
                Draw.Text(g, second, Theme.Ui(10.3f, false), Theme.Muted, 47f, 485.5f);
            }
            else
            {
                using (SolidBrush b = new SolidBrush(Theme.AccentHot))
                    g.FillEllipse(b, 31.2f, 469.2f, 7.6f, 7.6f);
                Draw.Text(g, "CNF не найден", Theme.Ui(12f, true), Theme.Amber, 47f, 466f);
                Draw.Text(g, "укажите bin\\cnf.exe", Theme.Ui(10.3f, false), Theme.Muted, 47f, 485.5f);
            }
            Draw.Text(g, "Лаунчер  ·  v" + AppIdentity.Version, Theme.Ui(10f, false), Color.FromArgb(83, 98, 122), 28f, 536f);
        }

        private void DrawWindowButtons(Graphics g)
        {
            RectangleF min = new RectangleF(790f, 16f, 32f, 32f);
            RectangleF close = new RectangleF(830f, 16f, 32f, 32f);

            bool hMin = _hoverId == "win:min";
            bool hClose = _hoverId == "win:close";
            if (hMin)
            {
                Draw.FillRound(g, _pressedId == "win:min" ? Color.FromArgb(19, 27, 41) : Color.FromArgb(29, 39, 56), min, 10f);
                Draw.StrokeRound(g, Color.FromArgb(53, 68, 94), 1f, new RectangleF(min.X + 0.5f, min.Y + 0.5f, min.Width - 1f, min.Height - 1f), 9.5f);
            }
            if (hClose)
            {
                Draw.FillRound(g, _pressedId == "win:close" ? Color.FromArgb(184, 55, 73) : Color.FromArgb(221, 73, 92), close, 10f);
            }
            VectorIcon.Draw(g, IconKind.Minimize, new RectangleF(min.X + 7f, min.Y + 7f, 18f, 18f), hMin ? Theme.Text : Theme.Muted, 1.8f);
            VectorIcon.Draw(g, IconKind.Close, new RectangleF(close.X + 8f, close.Y + 8f, 16f, 16f), hClose ? Color.White : Theme.Muted, 1.9f);

            AddHot("win:min", min, delegate { WindowState = FormWindowState.Minimized; });
            AddHot("win:close", close, delegate { Close(); });
        }
    }
}
