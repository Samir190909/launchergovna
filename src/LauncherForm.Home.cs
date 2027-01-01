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
        private void DrawHome(Graphics g)
        {
            string title;
            string subtitle;
            if (_runState == RunState.Launching)
            {
                title = "Запускаем CNF 2.0";
                subtitle = "Подготавливаем игру. Это может занять несколько секунд…";
            }
            else if (_runState == RunState.Closing)
            {
                title = "Закрываем игру";
                subtitle = "Отправлен запрос на обычное завершение. Ждём, пока CNF 2.0 закроется…";
            }
            else if (_runState == RunState.ForcePrompt)
            {
                title = "Игра не отвечает";
                subtitle = "Запрос на закрытие отправлен, но процесс всё ещё работает. Выберите действие.";
            }
            else if (_runState == RunState.Running)
            {
                title = "Игра запущена";
                subtitle = "CNF 2.0 работает. Закройте игру кнопкой справа или выйдите из неё как обычно.";
            }
            else if (_cnf == null)
            {
                title = "CNF 2.0 не найден";
                subtitle = "Укажите файл bin\\cnf.exe из распакованной сборки CNF 2.0 — лаунчер запомнит путь.";
            }
            else if (!_game.IsValid)
            {
                title = _game.Issue == GameIssue.NotChosen ? "Игра не выбрана" : "Игра не найдена";
                subtitle = _game.Issue == GameIssue.NotChosen
                    ? "Выберите исполняемый файл игры — лаунчер запомнит его для следующих запусков."
                    : _game.Detail;
            }
            else if (_justExited)
            {
                title = "Всё готово к игре";
                subtitle = _justExitedForced
                    ? "Игра закрыта принудительно. Можно запускать снова."
                    : "Игра закрыта. Можно запускать снова.";
            }
            else
            {
                title = "Всё готово к игре";
                subtitle = "Игра найдена. CNF 2.0 запустит её с вашими настройками.";
            }

            Draw.Spaced(g, "CNF 2.0  ·  ГЛАВНАЯ", Theme.Ui(9.4f, true), Theme.Accent, ContentX, 40f, 1.55f);
            Draw.Text(g, title, Theme.Ui(32f, true), Theme.Text, ContentX - 1f, 57f);
            Draw.TextClipped(g, subtitle, Theme.Ui(13f, false), Theme.Muted,
                new RectangleF(ContentX, 112f, ContentWidth - 10f, 24f), false);

            DrawGameCard(g, new RectangleF(ContentX, 146f, ContentWidth, 138f));
            DrawPlayButton(g, new RectangleF(ContentX, 302f, ContentWidth, 66f));
            DrawSummaryCards(g, 384f, 86f);
            DrawHomeFooter(g);
        }

        private void DrawGameCard(Graphics g, RectangleF r)
        {
            Draw.FillRound(g, Color.FromArgb(42, 0, 0, 0), new RectangleF(r.X, r.Y + 3f, r.Width, r.Height), 18f);
            Draw.FillRoundGradient(g, r, 18f, Color.FromArgb(22, 30, 46), Color.FromArgb(15, 21, 33), 0f);
            Draw.StrokeRound(g, Color.FromArgb(38, 50, 72), 1f, new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f), 17.5f);
            float x = r.X + 20f;
            Font label = Theme.Ui(9.2f, true);
            Font nameFont = Theme.Ui(19f, true);
            Font small = Theme.Ui(11.4f, false);

            if (_game.IsValid)
            {
                Draw.Spaced(g, "ИГРА", label, Theme.Accent, x, r.Y + 14f, 1.8f);
                string exeName = Path.GetFileName(_game.ExePath);
                Draw.TextClipped(g, exeName, nameFont, Theme.Text,
                    new RectangleF(x, r.Y + 32f, r.Width - 20f - 100f, 30f), false);
                Draw.TextClipped(g, _game.Folder, small, Theme.Muted,
                    new RectangleF(x, r.Y + 67f, r.Width - 20f - 94f, 20f), false);

                RectangleF btn = new RectangleF(x, r.Y + 94f, 139f, 28f);
                bool hover = _hoverId == "home:changegame";
                Draw.FillRound(g, hover ? Color.FromArgb(38, 50, 72) : Color.FromArgb(29, 39, 57), btn, 9f);
                Draw.StrokeRound(g, hover ? Color.FromArgb(73, 94, 131) : Color.FromArgb(46, 61, 86), 1f,
                    new RectangleF(btn.X + 0.5f, btn.Y + 0.5f, btn.Width - 1f, btn.Height - 1f), 8.5f);
                VectorIcon.Draw(g, IconKind.Edit, new RectangleF(btn.X + 10f, btn.Y + 7f, 14f, 14f), hover ? Theme.AccentWarm : Theme.TextSoft, 1.6f);
                Font btnFont = Theme.Ui(11.4f, true);
                Draw.Text(g, "Изменить игру", btnFont, hover ? Theme.Text : Theme.TextSoft, btn.X + 31f, btn.Y + (btn.Height - btnFont.GetHeight(g)) / 2f - 1f);
                AddHot("home:changegame", btn, ChooseGame);

                DrawGameTile(g, new RectangleF(r.Right - 20f - 72f, r.Y + 33f, 72f, 72f), true);
            }
            else
            {
                Draw.Spaced(g, "ИГРА", label, Theme.Accent, x, r.Y + 14f, 1.8f);
                string title = _game.Issue == GameIssue.NotChosen ? "Игра не выбрана" : "Игра не найдена";
                Draw.Text(g, title, nameFont, Theme.Text, x, r.Y + 32f);
                Color detailColor = _game.Issue == GameIssue.NotChosen ? Theme.Muted : Theme.Amber;
                Draw.TextClipped(g, _game.Detail, small, detailColor,
                    new RectangleF(x, r.Y + 67f, r.Width - 20f - 94f, 20f), false);

                RectangleF btn = new RectangleF(x, r.Y + 93f, 155f, 30f);
                bool hover = _hoverId == "home:choosegame";
                bool down = _pressedId == "home:choosegame";
                Color a = down ? Color.FromArgb(242, 166, 106) : (hover ? Color.FromArgb(255, 209, 146) : Theme.AccentWarm);
                Color b = down ? Color.FromArgb(236, 93, 102) : (hover ? Color.FromArgb(255, 132, 132) : Theme.AccentHot);
                Draw.FillRoundGradient(g, btn, 10f, a, b, 0f);
                VectorIcon.Draw(g, IconKind.Folder, new RectangleF(btn.X + 11f, btn.Y + 7f, 16f, 16f), Theme.Ink, 1.7f);
                Font btnFont = Theme.Ui(11.7f, true);
                Draw.Text(g, "Указать игру", btnFont, Theme.Ink, btn.X + 34f, btn.Y + (btn.Height - btnFont.GetHeight(g)) / 2f - 1f);
                AddHot("home:choosegame", btn, ChooseGame);

                DrawGameTile(g, new RectangleF(r.Right - 20f - 72f, r.Y + 33f, 72f, 72f), false);
            }
        }

        private void DrawGameTile(Graphics g, RectangleF tile, bool warm)
        {
            if (warm)
            {
                Draw.FillGlow(g, new RectangleF(tile.X - 26f, tile.Y - 26f, tile.Width + 52f, tile.Height + 52f), Theme.A(Theme.AccentHot, 44));
                Draw.FillRoundGradient(g, tile, 20f, Theme.AccentWarm, Theme.AccentHot, 0f);
                using (GraphicsPath clip = Draw.RoundRect(tile, 20f))
                {
                    GraphicsState state = g.Save();
                    g.SetClip(clip, CombineMode.Intersect);
                    using (SolidBrush sheen = new SolidBrush(Color.FromArgb(22, 255, 255, 255)))
                    {
                        PointF[] pts = { new PointF(tile.X + 39f, tile.Y - 2f), new PointF(tile.X + 76f, tile.Y - 2f), new PointF(tile.X + 37f, tile.Bottom + 2f), new PointF(tile.X, tile.Bottom + 2f) };
                        g.FillPolygon(sheen, pts);
                    }
                    g.Restore(state);
                }
                Draw.StrokeRound(g, Color.FromArgb(68, 255, 244, 225), 1f, new RectangleF(tile.X + 0.6f, tile.Y + 0.6f, tile.Width - 1.2f, tile.Height - 1.2f), 19.4f);
                Font logoTile = Theme.Display(25f);
                Draw.TextCentered(g, "2.0", logoTile, Theme.Ink, new RectangleF(tile.X, tile.Y - 1f, tile.Width, tile.Height));
            }
            else
            {
                Draw.FillRound(g, Color.FromArgb(27, 37, 54), tile, 20f);
                Draw.StrokeRound(g, Color.FromArgb(48, 62, 87), 1f, new RectangleF(tile.X + 0.5f, tile.Y + 0.5f, tile.Width - 1f, tile.Height - 1f), 19.5f);
                VectorIcon.Draw(g, IconKind.Controller, new RectangleF(tile.X + 17f, tile.Y + 17f, 38f, 38f), Color.FromArgb(122, 140, 170), 1.55f);
            }
        }

        private void DrawPlayButton(Graphics g, RectangleF r)
        {
            bool cnfMissing = _cnf == null;
            bool canPlay = _runState == RunState.Idle && (cnfMissing || _game.IsValid);
            string hoverId = "home:primary";
            bool hover = canPlay && _hoverId == hoverId;
            bool down = canPlay && _pressedId == hoverId;

            if (_runState == RunState.Running || _runState == RunState.Closing)
            {
                DrawRunningControls(g, r);
                return;
            }
            if (_runState == RunState.ForcePrompt)
            {
                DrawForcePromptControls(g, r);
                return;
            }
            if (_runState == RunState.Launching)
            {
                Draw.FillRoundGradient(g, r, 19f, Color.FromArgb(244, 176, 112), Color.FromArgb(232, 97, 108), 0f);
                Font f = Theme.Ui(16f, true);
                float ty = r.Y + (r.Height - f.GetHeight(g)) / 2f - 1.2f;
                Draw.Spaced(g, "ЗАПУСК…", f, Theme.Ink, r.X + 64f, ty, 1.05f);
                using (Pen spin = new Pen(Theme.A(255, 255, 255, 190), 2.6f))
                {
                    spin.StartCap = LineCap.Round;
                    spin.EndCap = LineCap.Round;
                    float start = (Environment.TickCount % 1000) / 1000f * 360f;
                    g.DrawArc(spin, r.Right - 44f, r.Y + 22f, 20f, 20f, start, 250f);
                }
                return;
            }
            if (!canPlay)
            {
                Draw.FillRound(g, Color.FromArgb(23, 31, 47), r, 19f);
                Draw.StrokeRound(g, Color.FromArgb(37, 49, 72), 1f, new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f), 18.5f);
                VectorIcon.Draw(g, IconKind.Play, new RectangleF(r.X + 28f, r.Y + 22f, 22f, 22f), Color.FromArgb(94, 108, 132), 2f);
                Font f = Theme.Ui(16f, true);
                Draw.Spaced(g, "ИГРАТЬ", f, Color.FromArgb(105, 120, 145), r.X + 64f, r.Y + (r.Height - f.GetHeight(g)) / 2f - 1.2f, 1.15f);
                return;
            }

            Color ga, gb;
            if (down) { ga = Color.FromArgb(243, 168, 105); gb = Color.FromArgb(237, 91, 102); }
            else if (hover) { ga = Color.FromArgb(255, 211, 148); gb = Color.FromArgb(255, 133, 133); }
            else { ga = Theme.AccentWarm; gb = Theme.AccentHot; }
            if (hover)
                Draw.FillGlow(g, new RectangleF(r.X - 32f, r.Y - 34f, r.Width + 64f, r.Height + 68f), Theme.A(Theme.AccentHot, down ? 22 : 42));
            Draw.FillRoundGradient(g, r, 19f, ga, gb, 0f);
            Draw.StrokeRound(g, Color.FromArgb(74, 255, 248, 232), 1f, new RectangleF(r.X + 0.7f, r.Y + 0.7f, r.Width - 1.4f, r.Height - 1.4f), 18.3f);
            VectorIcon.Draw(g, cnfMissing ? IconKind.Folder : IconKind.Play, new RectangleF(r.X + 28f, r.Y + 21f, 24f, 24f), Theme.Ink, 2f);
            Font label = Theme.Ui(16f, true);
            string text = cnfMissing ? "УКАЗАТЬ CNF.EXE" : "ИГРАТЬ";
            Draw.Spaced(g, text, label, Theme.Ink, r.X + 65f, r.Y + (r.Height - label.GetHeight(g)) / 2f - 1.2f, 1.15f);

            if (!cnfMissing)
            {
                RectangleF hint = new RectangleF(r.Right - 20f - 74f, r.Y + (r.Height - 28f) / 2f, 74f, 28f);
                Draw.FillRound(g, Color.FromArgb(31, 33, 24, 34), hint, 9f);
                Draw.TextCentered(g, "ENTER", Theme.Ui(9.2f, true), Theme.A(Theme.Ink, 205), new RectangleF(hint.X, hint.Y - 0.5f, hint.Width, hint.Height));
            }
            AddHot(hoverId, r, cnfMissing ? (Action)ChooseCnf : (Action)StartGame);
        }

        private void DrawRunningControls(Graphics g, RectangleF r)
        {
            bool closing = _runState == RunState.Closing;
            float statusWidth = 344f;
            float gap = 12f;
            RectangleF status = new RectangleF(r.X, r.Y, statusWidth, r.Height);
            RectangleF action = new RectangleF(status.Right + gap, r.Y, r.Right - status.Right - gap, r.Height);

            // The left tile reports the state; the right button is the only action while the game is running.
            Draw.FillRoundGradient(g, status, 19f, Color.FromArgb(25, 57, 55), Color.FromArgb(17, 39, 41), 0f);
            Draw.StrokeRound(g, Color.FromArgb(48, 106, 97), 1f, new RectangleF(status.X + 0.5f, status.Y + 0.5f, status.Width - 1f, status.Height - 1f), 18.5f);
            if (closing)
            {
                using (Pen spin = new Pen(Theme.Teal, 2.6f))
                {
                    spin.StartCap = LineCap.Round;
                    spin.EndCap = LineCap.Round;
                    float start = (Environment.TickCount % 1000) / 1000f * 360f;
                    g.DrawArc(spin, status.X + 25f, status.Y + 23f, 20f, 20f, start, 250f);
                }
            }
            else
            {
                VectorIcon.Draw(g, IconKind.Play, new RectangleF(status.X + 24f, status.Y + 22f, 22f, 22f), Theme.Teal, 2f);
            }
            Font stateFont = Theme.Ui(closing ? 14.2f : 15.1f, true);
            string stateText = closing ? "ЗАКРЫВАЕМ ИГРУ…" : "ИГРА ЗАПУЩЕНА";
            Draw.Spaced(g, stateText, stateFont, Color.FromArgb(185, 240, 227), status.X + 58f,
                status.Y + (status.Height - stateFont.GetHeight(g)) / 2f - 1.1f, closing ? 0.75f : 0.95f);
            TimeSpan elapsed = DateTime.UtcNow - _launchStartedUtc;
            if (elapsed.TotalSeconds < 0) elapsed = TimeSpan.Zero;
            string timer = elapsed.TotalHours >= 1 ? elapsed.ToString(@"h\:mm\:ss") : elapsed.ToString(@"mm\:ss");
            Font timerFont = Theme.Ui(13.4f, true);
            Draw.TextRight(g, timer, timerFont, closing ? Color.FromArgb(128, 194, 182) : Theme.GreenSoft,
                status.Right - 18f, status.Y + (status.Height - timerFont.GetHeight(g)) / 2f - 1f);

            if (closing)
            {
                Draw.FillRound(g, Color.FromArgb(32, 21, 28), action, 19f);
                Draw.StrokeRound(g, Color.FromArgb(76, 42, 53), 1f, new RectangleF(action.X + 0.5f, action.Y + 0.5f, action.Width - 1f, action.Height - 1f), 18.5f);
                Font disabledFont = Theme.Ui(12.6f, true);
                Draw.TextCentered(g, "ЗАКРЫТИЕ…", disabledFont, Color.FromArgb(154, 107, 116),
                    new RectangleF(action.X, action.Y - 1f, action.Width, action.Height));
                return;
            }

            string id = "home:stopgame";
            bool hover = _hoverId == id;
            bool down = _pressedId == id;
            Color a, b;
            if (down) { a = Color.FromArgb(179, 69, 90); b = Color.FromArgb(151, 50, 71); }
            else if (hover) { a = Color.FromArgb(241, 113, 132); b = Color.FromArgb(206, 74, 100); }
            else { a = Color.FromArgb(217, 86, 104); b = Color.FromArgb(180, 63, 88); }
            if (hover)
                Draw.FillGlow(g, new RectangleF(action.X - 26f, action.Y - 28f, action.Width + 52f, action.Height + 56f),
                    Theme.A(Theme.AccentHot, down ? 22 : 46));
            Draw.FillRoundGradient(g, action, 19f, a, b, 0f);
            Draw.StrokeRound(g, Color.FromArgb(104, 255, 205, 204), 1f,
                new RectangleF(action.X + 0.7f, action.Y + 0.7f, action.Width - 1.4f, action.Height - 1.4f), 18.3f);
            Font buttonFont = Theme.Ui(13.4f, true);
            string buttonText = "ЗАКРЫТЬ ИГРУ";
            float tracking = 0.9f;
            float textWidth = Draw.SpacedWidth(g, buttonText, buttonFont, tracking);
            float iconSize = 15f;
            float iconGap = 10f;
            float groupX = action.X + (action.Width - iconSize - iconGap - textWidth) / 2f;
            VectorIcon.Draw(g, IconKind.Stop, new RectangleF(groupX, action.Y + (action.Height - iconSize) / 2f, iconSize, iconSize),
                Color.FromArgb(255, 248, 241), 1.5f);
            Draw.Spaced(g, buttonText, buttonFont, Color.FromArgb(255, 248, 243), groupX + iconSize + iconGap,
                action.Y + (action.Height - buttonFont.GetHeight(g)) / 2f - 1.05f, tracking);
            AddHot(id, action, BeginCloseGame);
        }

        private void DrawForcePromptControls(Graphics g, RectangleF r)
        {
            float statusWidth = 260f;
            float gap = 12f;
            float cancelWidth = 112f;
            float gap2 = 8f;
            RectangleF status = new RectangleF(r.X, r.Y, statusWidth, r.Height);
            RectangleF cancel = new RectangleF(status.Right + gap, r.Y, cancelWidth, r.Height);
            RectangleF force = new RectangleF(cancel.Right + gap2, r.Y, r.Right - cancel.Right - gap2, r.Height);

            Draw.FillRoundGradient(g, status, 19f, Color.FromArgb(56, 35, 40), Color.FromArgb(36, 25, 32), 0f);
            Draw.StrokeRound(g, Color.FromArgb(116, 68, 78), 1f, new RectangleF(status.X + 0.5f, status.Y + 0.5f, status.Width - 1f, status.Height - 1f), 18.5f);
            using (SolidBrush circle = new SolidBrush(Color.FromArgb(54, Theme.Amber)))
                g.FillEllipse(circle, status.X + 20f, status.Y + 20f, 26f, 26f);
            VectorIcon.Draw(g, IconKind.Warning, new RectangleF(status.X + 26f, status.Y + 26f, 14f, 14f), Theme.Amber, 1.9f);
            Font stateFont = Theme.Ui(12.8f, true);
            Draw.Spaced(g, "ИГРА НЕ ОТВЕЧАЕТ", stateFont, Color.FromArgb(255, 204, 186), status.X + 58f,
                status.Y + (status.Height - stateFont.GetHeight(g)) / 2f - 1f, 0.75f);

            string cancelId = "home:cancelclose";
            bool cHover = _hoverId == cancelId;
            bool cDown = _pressedId == cancelId;
            Draw.FillRound(g, cDown ? Color.FromArgb(18, 27, 43) : (cHover ? Color.FromArgb(37, 51, 76) : Color.FromArgb(26, 38, 59)), cancel, 19f);
            Draw.StrokeRound(g, cHover ? Color.FromArgb(83, 107, 150) : Color.FromArgb(52, 72, 102), 1f,
                new RectangleF(cancel.X + 0.5f, cancel.Y + 0.5f, cancel.Width - 1f, cancel.Height - 1f), 18.5f);
            Font cancelFont = Theme.Ui(13.2f, true);
            Draw.TextCentered(g, "Отмена", cancelFont, cHover ? Theme.Text : Theme.TextSoft,
                new RectangleF(cancel.X, cancel.Y - 1f, cancel.Width, cancel.Height));
            AddHot(cancelId, cancel, CancelForceClose);

            string forceId = "home:forceclose";
            bool fHover = _hoverId == forceId;
            bool fDown = _pressedId == forceId;
            Color a, b;
            if (fDown) { a = Color.FromArgb(179, 70, 84); b = Color.FromArgb(152, 50, 72); }
            else if (fHover) { a = Color.FromArgb(244, 116, 124); b = Color.FromArgb(217, 75, 99); }
            else { a = Color.FromArgb(221, 96, 103); b = Color.FromArgb(196, 61, 86); }
            if (fHover)
                Draw.FillGlow(g, new RectangleF(force.X - 24f, force.Y - 28f, force.Width + 48f, force.Height + 56f),
                    Theme.A(Theme.AccentHot, fDown ? 20 : 42));
            Draw.FillRoundGradient(g, force, 19f, a, b, 0f);
            Draw.StrokeRound(g, Color.FromArgb(106, 255, 205, 198), 1f,
                new RectangleF(force.X + 0.7f, force.Y + 0.7f, force.Width - 1.4f, force.Height - 1.4f), 18.3f);
            Font forceFont = Theme.Ui(11.3f, true);
            string forceText = "ЗАВЕРШИТЬ ПРИНУДИТЕЛЬНО";
            float forceTracking = 0.55f;
            float textWidth = Draw.SpacedWidth(g, forceText, forceFont, forceTracking);
            Draw.Spaced(g, forceText, forceFont, Color.FromArgb(255, 246, 241), force.X + (force.Width - textWidth) / 2f,
                force.Y + (force.Height - forceFont.GetHeight(g)) / 2f - 0.9f, forceTracking);
            AddHot(forceId, force, ForceCloseGame);
        }

        private void DrawSummaryCards(Graphics g, float y, float h)
        {
            string gen = _settings.FrameGeneration;
            string genValue;
            if (gen == "off") genValue = "Выключена";
            else
            {
                string who = _settings.FrameGenerator == "dlss" ? "DLSS" : (_settings.FrameGenerator == "fsr" ? "FSR" : "Авто");
                genValue = who + " · " + gen.Replace("x", "×");
            }
            string overlay = _settings.Overlay == "on" ? "Включён · F10" : "Выключен";
            string[] captions = { "ГЕНЕРАЦИЯ КАДРОВ", "ЛИМИТ КАДРОВ", "ОВЕРЛЕЙ" };
            string[] values = { genValue, _settings.FrameRateCap + " FPS", overlay };
            float gap = 12f;
            float w = (ContentWidth - gap * 2f) / 3f;
            Font capFont = Theme.Ui(9.1f, true);
            Font valFont = Theme.Ui(17.2f, true);
            for (int i = 0; i < 3; i++)
            {
                RectangleF r = new RectangleF(ContentX + i * (w + gap), y, w, h);
                string id = "home:sum:" + i.ToString(CultureInfo.InvariantCulture);
                bool hover = _hoverId == id;
                Draw.FillRound(g, hover ? Theme.PanelHover : Theme.Panel, r, 16f);
                Draw.StrokeRound(g, hover ? Theme.BorderWarm : Theme.Border, 1f,
                    new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f), 15.5f);
                Draw.Spaced(g, captions[i], capFont, hover ? Theme.AccentWarm : Theme.Muted, r.X + 16f, r.Y + 14f, 1.1f);
                Draw.TextClipped(g, values[i], valFont, Theme.Text, new RectangleF(r.X + 16f, r.Y + 37f, r.Width - 42f, 28f), false);
                VectorIcon.Draw(g, IconKind.ChevronRight, new RectangleF(r.Right - 29f, r.Y + 15f, 13f, 13f), hover ? Theme.AccentWarm : Theme.Dim, 1.7f);
                AddHot(id, r, delegate { GoPage(Page.Settings); });
            }
        }

        private void DrawHomeFooter(Graphics g)
        {
            if (_runState == RunState.ForcePrompt)
            {
                VectorIcon.Draw(g, IconKind.Warning, new RectangleF(ContentX, 500f, 14f, 14f), Theme.Amber, 1.9f);
                Font warningFont = Theme.Ui(11.2f, false);
                Draw.Text(g, "Принудительное завершение может потерять несохранённый прогресс.", warningFont,
                    Color.FromArgb(255, 193, 139), ContentX + 22f, 501f);
                return;
            }
            if (_homeError != null)
            {
                RectangleF r = new RectangleF(ContentX, 491f, ContentWidth, 36f);
                Draw.FillRound(g, Color.FromArgb(43, 26, 34), r, 11f);
                Draw.StrokeRound(g, Color.FromArgb(103, 56, 66), 1f, new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f), 10.5f);
                using (SolidBrush circle = new SolidBrush(Color.FromArgb(44, Theme.AccentHot)))
                    g.FillEllipse(circle, r.X + 9f, r.Y + 7f, 22f, 22f);
                VectorIcon.Draw(g, IconKind.Warning, new RectangleF(r.X + 13.5f, r.Y + 11.5f, 13f, 13f), Theme.A(Theme.Red, 255), 1.9f);
                Font msgFont = Theme.Ui(11.2f, false);
                Draw.TextClipped(g, _homeError, msgFont, Color.FromArgb(255, 196, 188),
                    new RectangleF(r.X + 39f, r.Y + (r.Height - msgFont.GetHeight(g)) / 2f - 0.4f, r.Width - 39f - 87f, 22f), false);
                Font linkFont = Theme.Ui(11.2f, true);
                bool linkHover = _hoverId == "home:errorlog";
                Draw.TextRight(g, "Журнал →", linkFont, linkHover ? Theme.Text : Theme.AccentWarm, r.Right - 12f, r.Y + (r.Height - linkFont.GetHeight(g)) / 2f - 0.4f);
                AddHot("home:errorlog", new RectangleF(r.Right - 88f, r.Y, 88f, r.Height), delegate { GoPage(Page.Logs); });
                return;
            }
            Font hintFont = Theme.Ui(11.2f, false);
            string hint = "F10 — оверлей   ·   F11 — настройки в игре   ·   Alt+Enter — окно";
            Draw.Text(g, hint, hintFont, Color.FromArgb(112, 127, 152), ContentX, 501f);
        }
    }
}
