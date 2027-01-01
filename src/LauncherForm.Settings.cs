using System;
using System.Drawing;
using System.Windows.Forms;

namespace CnfLauncher
{
    internal sealed partial class LauncherForm
    {
        private static readonly string[] FpsValues = { "30", "40", "60", "90", "120" };
        private static readonly string[] FpsLabels = { "30", "40", "60", "90", "120" };
        private static readonly string[] GenValues = { "off", "2x", "3x", "4x" };
        private static readonly string[] GenLabels = { "Выкл.", "2×", "3×", "4×" };
        private static readonly string[] HdrValues = { "auto", "off" };
        private static readonly string[] HdrLabels = { "Авто", "Выкл." };

        private void DrawSettings(Graphics g)
        {
            Draw.Spaced(g, "CNF 2.0  ·  НАСТРОЙКИ", Theme.Ui(9.4f, true), Theme.Accent, ContentX, 40f, 1.55f);
            Draw.Text(g, "Настройки", Theme.Ui(32f, true), Theme.Text, ContentX - 1f, 57f);
            Draw.Text(g, "Главное — сразу под рукой. Остальное можно изменить в игре по F11.", Theme.Ui(13f, false), Theme.Muted, ContentX, 112f);

            float y = 142f;
            float step = 62f;
            float h = 55f;
            DrawSettingRow(g, new RectangleF(ContentX, y, ContentWidth, h), "Лимит кадров",
                "Потолок кадров, которые рисует сама игра.");
            DrawSegmented(g, new RectangleF(ContentX, y, ContentWidth, h), CnfSettings.KeyFrameRateCap, FpsValues, FpsLabels, _settings.FrameRateCap, 47f);
            y += step;
            DrawSettingRow(g, new RectangleF(ContentX, y, ContentWidth, h), "Генерация кадров",
                "Промежуточные кадры DLSS или FSR.");
            DrawSegmented(g, new RectangleF(ContentX, y, ContentWidth, h), CnfSettings.KeyFrameGeneration, GenValues, GenLabels, _settings.FrameGeneration, 54f);
            y += step;
            DrawSettingRow(g, new RectangleF(ContentX, y, ContentWidth, h), "NVIDIA Reflex",
                "Низкая задержка ввода на видеокартах NVIDIA.");
            DrawToggle(g, new RectangleF(ContentX, y, ContentWidth, h), CnfSettings.KeyReflex, _settings.Reflex == "on");
            y += step;
            DrawSettingRow(g, new RectangleF(ContentX, y, ContentWidth, h), "Оверлей производительности",
                "F10 — показать или скрыть показатели.");
            DrawToggle(g, new RectangleF(ContentX, y, ContentWidth, h), CnfSettings.KeyOverlay, _settings.Overlay == "on");
            y += step;
            DrawSettingRow(g, new RectangleF(ContentX, y, ContentWidth, h), "Полноэкранный режим",
                "Окно без рамки. Alt+Enter переключает в игре.");
            DrawToggle(g, new RectangleF(ContentX, y, ContentWidth, h), CnfSettings.KeyFullscreen, _settings.Fullscreen == "on");
            y += step;
            DrawSettingRow(g, new RectangleF(ContentX, y, ContentWidth, h), "HDR",
                "Авто включает HDR, если он активен в Windows.");
            DrawSegmented(g, new RectangleF(ContentX, y, ContentWidth, h), CnfSettings.KeyHdr, HdrValues, HdrLabels, _settings.Hdr, 61f);

            DrawSettingsFooter(g);
        }

        private void DrawSettingRow(Graphics g, RectangleF row, string title, string subtitle)
        {
            Draw.FillRound(g, Theme.Panel, row, 14f);
            Draw.StrokeRound(g, Color.FromArgb(33, 44, 63), 1f, new RectangleF(row.X + 0.5f, row.Y + 0.5f, row.Width - 1f, row.Height - 1f), 13.5f);
            Draw.Text(g, title, Theme.Ui(14f, true), Theme.Text, row.X + 16f, row.Y + 8.5f);
            Draw.Text(g, subtitle, Theme.Ui(10.4f, false), Theme.Muted, row.X + 16f, row.Y + 30f);
        }

        private void DrawSegmented(Graphics g, RectangleF row, string key, string[] values, string[] labels, string selected, float segWidth)
        {
            int n = values.Length;
            float trackW = n * segWidth + 6f;
            RectangleF track = new RectangleF(row.Right - 16f - trackW, row.Y + 10f, trackW, 35f);
            Draw.FillRound(g, Theme.Inset, track, 11f);
            Draw.StrokeRound(g, Color.FromArgb(34, 45, 64), 1f, new RectangleF(track.X + 0.5f, track.Y + 0.5f, track.Width - 1f, track.Height - 1f), 10.5f);
            for (int i = 0; i < n; i++)
            {
                RectangleF seg = new RectangleF(track.X + 3f + i * segWidth, track.Y + 3f, segWidth, 29f);
                string id = "set:" + key + ":" + values[i];
                bool active = string.Equals(values[i], selected, StringComparison.OrdinalIgnoreCase);
                bool hover = _hoverId == id;
                bool down = _pressedId == id;
                if (active)
                {
                    Draw.FillRoundGradient(g, seg, 8f, Theme.AccentWarm, Theme.AccentHot, 0f);
                }
                else if (hover)
                {
                    Draw.FillRound(g, down ? Color.FromArgb(17, 24, 37) : Color.FromArgb(29, 40, 59), seg, 8f);
                }
                Color tc = active ? Theme.Ink : (hover ? Theme.Text : Theme.TextSoft);
                Draw.TextCentered(g, labels[i], Theme.Ui(11.2f, true), tc, new RectangleF(seg.X, seg.Y - 0.6f, seg.Width, seg.Height));
                string value = values[i];
                AddHot(id, seg, delegate { ChangeSetting(key, value); });
            }
        }

        private void DrawToggle(Graphics g, RectangleF row, string key, bool on)
        {
            RectangleF track = new RectangleF(row.Right - 16f - 48f, row.Y + 13.5f, 48f, 28f);
            string id = "set:" + key + ":toggle";
            bool hover = _hoverId == id;
            bool down = _pressedId == id;
            if (on)
            {
                Color a = down ? Color.FromArgb(243, 168, 105) : (hover ? Color.FromArgb(255, 208, 147) : Theme.AccentWarm);
                Color b = down ? Color.FromArgb(236, 91, 102) : (hover ? Color.FromArgb(255, 132, 132) : Theme.AccentHot);
                Draw.FillRoundGradient(g, track, 14f, a, b, 0f);
                using (SolidBrush knobShadow = new SolidBrush(Color.FromArgb(34, 42, 22, 26)))
                    g.FillEllipse(knobShadow, track.Right - 4f - 20f, track.Y + 5f, 20f, 20f);
                using (SolidBrush knob = new SolidBrush(Color.FromArgb(255, 248, 241)))
                    g.FillEllipse(knob, track.Right - 4f - 20f, track.Y + 4f, 20f, 20f);
            }
            else
            {
                Draw.FillRound(g, hover ? Color.FromArgb(41, 54, 78) : Color.FromArgb(33, 44, 63), track, 14f);
                Draw.StrokeRound(g, hover ? Color.FromArgb(67, 86, 118) : Color.FromArgb(51, 65, 90), 1f, new RectangleF(track.X + 0.5f, track.Y + 0.5f, track.Width - 1f, track.Height - 1f), 13.5f);
                using (SolidBrush knobShadow = new SolidBrush(Color.FromArgb(46, 0, 0, 0)))
                    g.FillEllipse(knobShadow, track.X + 4f, track.Y + 5f, 20f, 20f);
                using (SolidBrush knob = new SolidBrush(hover ? Color.FromArgb(196, 207, 224) : Color.FromArgb(151, 165, 189)))
                    g.FillEllipse(knob, track.X + 4f, track.Y + 4f, 20f, 20f);
            }
            string target = on ? "off" : "on";
            AddHot(id, track, delegate { ChangeSetting(key, target); });
        }

        private void DrawSettingsFooter(Graphics g)
        {
            RectangleF btn = new RectangleF(ContentX, 522f, 198f, 36f);
            string id = "set:openfile";
            bool hover = _hoverId == id;
            bool down = _pressedId == id;
            Draw.FillRound(g, down ? Color.FromArgb(18, 26, 40) : (hover ? Color.FromArgb(33, 46, 68) : Color.FromArgb(24, 34, 51)), btn, 11f);
            Draw.StrokeRound(g, hover ? Color.FromArgb(73, 94, 130) : Color.FromArgb(43, 57, 81), 1f, new RectangleF(btn.X + 0.5f, btn.Y + 0.5f, btn.Width - 1f, btn.Height - 1f), 10.5f);
            Color ic = hover ? Theme.AccentWarm : Theme.TextSoft;
            VectorIcon.Draw(g, IconKind.External, new RectangleF(btn.X + 12f, btn.Y + 10f, 16f, 16f), ic, 1.6f);
            Font f = Theme.Ui(11.4f, true);
            Draw.Text(g, "Открыть settings.ini", f, hover ? Theme.Text : Theme.TextSoft, btn.X + 35f, btn.Y + (btn.Height - f.GetHeight(g)) / 2f - 1f);
            AddHot(id, btn, OpenSettingsFile);

            float right = ContentX + ContentWidth;
            float maxW = right - (btn.Right + 12f);
            if (_settingsNotice == null)
            {
                Draw.TextRight(g, "Изменения сохраняются сразу", Theme.Ui(10.6f, false), Color.FromArgb(107, 121, 145), right, 533f);
                return;
            }
            Color color = _settingsNoticeError ? Theme.Red : Theme.GreenSoft;
            Font sf = Theme.Ui(10.6f, !_settingsNoticeError);
            float textW = Draw.Measure(g, _settingsNotice, sf);
            float available = maxW - 20f;
            float shown = Math.Min(textW, available);
            float x = right - shown - 20f;
            VectorIcon.Draw(g, _settingsNoticeError ? IconKind.Warning : IconKind.Check,
                new RectangleF(x, 533f, 14f, 14f), color, 2f);
            Draw.TextClipped(g, _settingsNotice, sf, color, new RectangleF(x + 20f, 530.5f, available, 24f), false);
        }
    }
}
