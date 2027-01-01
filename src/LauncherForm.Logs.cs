using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace CnfLauncher
{
    internal sealed partial class LauncherForm
    {
        private void DrawLogs(Graphics g)
        {
            Draw.Spaced(g, "CNF 2.0  ·  ЖУРНАЛ", Theme.Ui(9.4f, true), Theme.Accent, ContentX, 40f, 1.55f);
            Draw.Text(g, "Журнал CNF", Theme.Ui(32f, true), Theme.Text, ContentX - 1f, 57f);
            Draw.Text(g, "Здесь остаётся запись каждого запуска. Она поможет, если игра не запускается.", Theme.Ui(13f, false), Theme.Muted, ContentX, 112f);

            RectangleF latest = new RectangleF(ContentX, 148f, ContentWidth, 190f);
            if (_logs.Count > 0) DrawLatestLog(g, latest, _logs[0]);
            else DrawEmptyLogs(g, latest);

            if (_logs.Count > 1)
            {
                Draw.Spaced(g, "РАНЕЕ", Theme.Ui(9.1f, true), Theme.Muted, ContentX + 2f, 355f, 1.5f);
                int shown = Math.Min(2, _logs.Count - 1);
                for (int i = 0; i < shown; i++)
                {
                    RectangleF row = new RectangleF(ContentX, 373f + i * 51f, ContentWidth, 45f);
                    DrawOldLogRow(g, row, _logs[i + 1], "logs:item:" + (i + 1).ToString(CultureInfo.InvariantCulture));
                }
                int more = _logs.Count - 1 - shown;
                if (more > 0)
                {
                    Draw.TextRight(g, "Ещё " + more.ToString(CultureInfo.CurrentCulture) + " — в папке", Theme.Ui(10.2f, false), Theme.Dim,
                        ContentX + ContentWidth - 2f, 355f);
                }
            }
            else if (_logs.Count == 1)
            {
                Draw.Spaced(g, "РАНЕЕ", Theme.Ui(9.1f, true), Color.FromArgb(105, 118, 141), ContentX + 2f, 355f, 1.5f);
                Draw.Text(g, "Других запусков пока нет.", Theme.Ui(10.6f, false), Theme.Dim, ContentX + 2f, 377f);
            }
            DrawLogsFooter(g);
        }

        private void DrawLatestLog(Graphics g, RectangleF r, LogFileInfo info)
        {
            string id = "logs:latest";
            bool hover = _hoverId == id;
            Draw.FillRound(g, Color.FromArgb(42, 0, 0, 0), new RectangleF(r.X, r.Y + 3f, r.Width, r.Height), 18f);
            Draw.FillRoundGradient(g, r, 18f, hover ? Color.FromArgb(24, 33, 50) : Color.FromArgb(22, 30, 46), Color.FromArgb(14, 20, 31), 0f);
            Draw.StrokeRound(g, hover ? Theme.BorderWarm : Color.FromArgb(38, 50, 72), 1f,
                new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f), 17.5f);

            Draw.Spaced(g, "ПОСЛЕДНИЙ ЖУРНАЛ", Theme.Ui(9.2f, true), Theme.Accent, r.X + 16f, r.Y + 14f, 1.55f);
            string right = info.Modified.ToString("dd.MM.yyyy  ·  HH:mm", CultureInfo.InvariantCulture) + "   " + FileUtil.FormatSize(info.Size);
            Draw.TextRight(g, right, Theme.Ui(10.3f, false), Theme.Muted, r.Right - 16f, r.Y + 14.5f);

            Draw.TextClipped(g, info.FileName, Theme.Ui(13.6f, true), Theme.TextSoft,
                new RectangleF(r.X + 16f, r.Y + 33f, r.Width - 16f - 42f, 23f), false);
            VectorIcon.Draw(g, IconKind.External, new RectangleF(r.Right - 32f, r.Y + 35f, 16f, 16f),
                hover ? Theme.AccentWarm : Color.FromArgb(126, 141, 166), 1.6f);

            RectangleF term = new RectangleF(r.X + 16f, r.Y + 63f, r.Width - 32f, 111f);
            Draw.FillRound(g, Color.FromArgb(8, 12, 20), term, 12f);
            Draw.StrokeRound(g, Color.FromArgb(27, 37, 53), 1f, new RectangleF(term.X + 0.5f, term.Y + 0.5f, term.Width - 1f, term.Height - 1f), 11.5f);
            Font mono = Theme.Mono(11.1f);
            float lineY = term.Y + 9f;
            if (_latestTail.Length == 0)
            {
                Draw.Text(g, "Журнал пуст.", mono, Theme.Dim, term.X + 12f, lineY);
            }
            else
            {
                for (int i = 0; i < _latestTail.Length; i++)
                {
                    string line = _latestTail[i].TrimStart();
                    Color color = Theme.TerminalText;
                    if (line.IndexOf(" ERROR ", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        line.IndexOf(" FATAL ", StringComparison.OrdinalIgnoreCase) >= 0) color = Color.FromArgb(255, 142, 146);
                    else if (line.IndexOf(" WARN ", StringComparison.OrdinalIgnoreCase) >= 0 ||
                             line.IndexOf(" WARNING ", StringComparison.OrdinalIgnoreCase) >= 0) color = Theme.Amber;
                    Draw.TextClipped(g, line, mono, color,
                        new RectangleF(term.X + 12f, lineY + i * 18.7f, term.Width - 24f, 18f), false);
                }
            }
            string path = info.Path;
            AddHot(id, r, delegate { OpenLogFile(path); });
        }

        private void DrawEmptyLogs(Graphics g, RectangleF r)
        {
            Draw.FillRound(g, Color.FromArgb(42, 0, 0, 0), new RectangleF(r.X, r.Y + 3f, r.Width, r.Height), 18f);
            Draw.FillRoundGradient(g, r, 18f, Color.FromArgb(22, 30, 46), Color.FromArgb(14, 20, 31), 0f);
            Draw.StrokeRound(g, Color.FromArgb(38, 50, 72), 1f, new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f), 17.5f);
            RectangleF circle = new RectangleF(r.X + r.Width / 2f - 25f, r.Y + 30f, 50f, 50f);
            Draw.FillRound(g, Color.FromArgb(27, 38, 56), circle, 16f);
            VectorIcon.Draw(g, IconKind.Document, new RectangleF(circle.X + 14f, circle.Y + 14f, 23f, 23f), Color.FromArgb(118, 137, 167), 1.55f);
            Draw.TextCentered(g, "Журналов пока нет", Theme.Ui(16f, true), Theme.TextSoft, new RectangleF(r.X, r.Y + 92f, r.Width, 25f));
            Draw.TextCentered(g, "Они появятся после первого запуска CNF 2.0.", Theme.Ui(11.4f, false), Theme.Muted, new RectangleF(r.X, r.Y + 121f, r.Width, 20f));
        }

        private void DrawOldLogRow(Graphics g, RectangleF row, LogFileInfo info, string id)
        {
            bool hover = _hoverId == id;
            Draw.FillRound(g, hover ? Theme.PanelHover : Theme.Panel, row, 12f);
            Draw.StrokeRound(g, hover ? Theme.BorderWarm : Theme.Border, 1f,
                new RectangleF(row.X + 0.5f, row.Y + 0.5f, row.Width - 1f, row.Height - 1f), 11.5f);
            VectorIcon.Draw(g, IconKind.Document, new RectangleF(row.X + 13f, row.Y + 13f, 18f, 18f),
                hover ? Theme.AccentWarm : Color.FromArgb(130, 147, 178), 1.5f);
            string right = info.Modified.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture) + "   ·   " + FileUtil.FormatSize(info.Size);
            Font rf = Theme.Ui(10.2f, false);
            float rw = Draw.Measure(g, right, rf);
            Draw.TextRight(g, right, rf, Theme.Muted, row.Right - 14f, row.Y + (row.Height - rf.GetHeight(g)) / 2f - 0.6f);
            Font nf = Theme.Ui(12.2f, true);
            Draw.TextClipped(g, info.FileName, nf, hover ? Theme.Text : Theme.TextSoft,
                new RectangleF(row.X + 40f, row.Y + (row.Height - nf.GetHeight(g)) / 2f - 1.2f, row.Width - 40f - rw - 30f, 22f), false);
            string path = info.Path;
            AddHot(id, row, delegate { OpenLogFile(path); });
        }

        private void DrawLogsFooter(Graphics g)
        {
            RectangleF folder = new RectangleF(ContentX, 486f, 210f, 36f);
            RectangleF refresh = new RectangleF(folder.Right + 10f, 486f, 112f, 36f);
            DrawFooterButton(g, folder, "logs:folder", IconKind.Folder, "Открыть папку журналов", 1.6f, OpenLogsFolder);
            DrawFooterButton(g, refresh, "logs:refresh", IconKind.Refresh, "Обновить", 1.65f, delegate { RefreshLogs(); });
            if (_logs.Count > 0)
            {
                Font cf = Theme.Ui(10.4f, false);
                string count = "Журналов: " + _logs.Count.ToString(CultureInfo.CurrentCulture);
                Draw.TextRight(g, count, cf, Theme.Dim, ContentX + ContentWidth - 2f, 486f + (36f - cf.GetHeight(g)) / 2f - 0.4f);
            }
        }

        private void DrawFooterButton(Graphics g, RectangleF btn, string id, IconKind icon, string label, float stroke, Action click)
        {
            bool hover = _hoverId == id;
            bool down = _pressedId == id;
            Draw.FillRound(g, down ? Color.FromArgb(18, 26, 40) : (hover ? Color.FromArgb(33, 46, 68) : Color.FromArgb(24, 34, 51)), btn, 11f);
            Draw.StrokeRound(g, hover ? Color.FromArgb(73, 94, 130) : Color.FromArgb(43, 57, 81), 1f,
                new RectangleF(btn.X + 0.5f, btn.Y + 0.5f, btn.Width - 1f, btn.Height - 1f), 10.5f);
            VectorIcon.Draw(g, icon, new RectangleF(btn.X + 12f, btn.Y + 10f, 16f, 16f),
                hover ? Theme.AccentWarm : Theme.TextSoft, stroke);
            Font f = Theme.Ui(11.4f, true);
            Draw.Text(g, label, f, hover ? Theme.Text : Theme.TextSoft, btn.X + 35f, btn.Y + (btn.Height - f.GetHeight(g)) / 2f - 1f);
            AddHot(id, btn, click);
        }
    }
}
