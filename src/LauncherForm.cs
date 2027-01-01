using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CnfLauncher
{
    internal sealed partial class LauncherForm : Form
    {
        private const float UiWidth = 880f;
        private const float UiHeight = 600f;
        private const float ContentX = 246f;
        private const float ContentWidth = 606f;

        private enum Page { Home, Settings, Logs }
        private enum RunState { Idle, Launching, Running, Closing, ForcePrompt }
        private const double CloseGracePeriodSeconds = 5.0;

        private sealed class Hotspot
        {
            public string Id;
            public RectangleF Bounds;
            public Action Click;
        }

        private readonly AppPaths _paths;
        private AppConfig _config;
        private string _dataDir;
        private CnfInstallation _cnf;
        private GameInfo _game;
        private CnfSettings _settings;
        private Page _page = Page.Home;
        private RunState _runState = RunState.Idle;
        private Process _process;
        private readonly Timer _timer;
        private readonly HashSet<string> _logsBeforeLaunch = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private DateTime _launchStartedLocal;
        private DateTime _launchStartedUtc;
        private DateTime _closeRequestedUtc = DateTime.MinValue;
        private bool _justExited;
        private bool _justExitedForced;
        private bool _closedByUser;
        private bool _forcedClose;
        private string _homeError;
        private string _settingsNotice;
        private bool _settingsNoticeError;
        private List<LogFileInfo> _logs = new List<LogFileInfo>();
        private string[] _latestTail = new string[0];
        private string _hoverId = "";
        private string _pressedId = "";
        private float _scale = 1f;
        private readonly List<Hotspot> _hotspots = new List<Hotspot>();

        public LauncherForm()
        {
            _paths = AppPaths.Resolve();
            _config = AppConfig.Load(_paths.ConfigFile);
            _cnf = CnfLocator.Resolve(_paths, _config);
            _dataDir = _config.ResolveDataDir(_paths);
            _settings = CnfSettings.Load(_dataDir);
            _game = GameInfo.FromDataDir(_dataDir);
            RefreshLogs();

            Text = "CNF 2.0 — лаунчер";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = true;
            AutoScaleMode = AutoScaleMode.None;
            KeyPreview = true;
            DoubleBuffered = true;
            BackColor = Theme.Bg;
            ClientSize = new Size((int)UiWidth, (int)UiHeight);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Opaque, true);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            _timer = new Timer();
            _timer.Interval = 100;
            _timer.Tick += OnTimerTick;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x00020000; // CS_DROPSHADOW
                return cp;
            }
        }

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr hwnd);
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                uint dpi = GetDpiForWindow(Handle);
                if (dpi >= 96) _scale = dpi / 96f;
                ClientSize = new Size((int)Math.Round(UiWidth * _scale), (int)Math.Round(UiHeight * _scale));
            }
            catch { _scale = 1f; }
            ApplyWindowAppearance();
        }

        private void ApplyWindowAppearance()
        {
            try
            {
                int dark = 1;
                DwmSetWindowAttribute(Handle, 20, ref dark, sizeof(int)); // DWMWA_USE_IMMERSIVE_DARK_MODE
                int round = 2;
                DwmSetWindowAttribute(Handle, 33, ref round, sizeof(int)); // DWMWA_WINDOW_CORNER_PREFERENCE = ROUND
                int colorRef = Theme.Border.R | (Theme.Border.G << 8) | (Theme.Border.B << 16);
                DwmSetWindowAttribute(Handle, 34, ref colorRef, sizeof(int)); // DWMWA_BORDER_COLOR
            }
            catch { }
        }

        private void ApplyUiClientSize()
        {
            ClientSize = new Size((int)Math.Round(UiWidth * _scale), (int)Math.Round(UiHeight * _scale));
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            ApplyUiClientSize();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            ApplyUiClientSize();
        }

        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);
            _scale = e.DeviceDpiNew / 96f;
            ApplyUiClientSize();
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // The whole surface is painted in OnPaint.
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Bg);
            Draw.Quality(g);
            GraphicsState state = g.Save();
            try
            {
                g.ScaleTransform(_scale, _scale);
                _hotspots.Clear();
                DrawBackdrop(g);
                DrawSidebar(g);
                if (_page == Page.Home) DrawHome(g);
                else if (_page == Page.Settings) DrawSettings(g);
                else DrawLogs(g);
                DrawWindowButtons(g);
            }
            finally
            {
                g.Restore(state);
            }
        }

        private void AddHot(string id, RectangleF bounds, Action click)
        {
            Hotspot h = new Hotspot();
            h.Id = id;
            h.Bounds = bounds;
            h.Click = click;
            _hotspots.Add(h);
        }

        private Hotspot HitAt(PointF p)
        {
            for (int i = _hotspots.Count - 1; i >= 0; i--)
            {
                if (_hotspots[i].Bounds.Contains(p.X, p.Y)) return _hotspots[i];
            }
            return null;
        }

        private PointF LogicalPoint(MouseEventArgs e)
        {
            return new PointF(e.X / _scale, e.Y / _scale);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Hotspot hit = HitAt(LogicalPoint(e));
            string id = hit == null ? "" : hit.Id;
            if (id != _hoverId)
            {
                _hoverId = id;
                Cursor = id.Length > 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverId.Length > 0 || _pressedId.Length > 0)
            {
                _hoverId = "";
                _pressedId = "";
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            PointF p = LogicalPoint(e);
            Hotspot hit = HitAt(p);
            if (hit != null)
            {
                Focus();
                _pressedId = hit.Id;
                Invalidate();
                return;
            }
            if (p.Y < 72f)
            {
                try
                {
                    ReleaseCapture();
                    SendMessage(Handle, 0x00A1, (IntPtr)0x0002, IntPtr.Zero); // WM_NCLBUTTONDOWN / HTCAPTION
                }
                catch { }
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left || _pressedId.Length == 0) return;
            string pressed = _pressedId;
            _pressedId = "";
            Hotspot hit = HitAt(LogicalPoint(e));
            Invalidate();
            if (hit == null || !string.Equals(hit.Id, pressed, StringComparison.Ordinal)) return;
            try
            {
                hit.Click();
            }
            catch (Exception ex)
            {
                ErrorLog.Write(_paths, "click " + hit.Id, ex);
                _homeError = "Ошибка лаунчера: " + ex.Message;
                _justExited = false;
                _runState = _process == null ? RunState.Idle : _runState;
                Invalidate();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Enter && _page == Page.Home && _runState == RunState.Idle)
            {
                e.SuppressKeyPress = true;
                if (_cnf == null) ChooseCnf();
                else if (_game.IsValid) StartGame();
            }
            else if (e.KeyCode == Keys.Escape && _runState == RunState.ForcePrompt)
            {
                e.SuppressKeyPress = true;
                CancelForceClose();
            }
            else if (e.Control && e.KeyCode == Keys.Tab)
            {
                e.SuppressKeyPress = true;
                if (_page == Page.Home) GoPage(Page.Settings);
                else if (_page == Page.Settings) GoPage(Page.Logs);
                else GoPage(Page.Home);
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _timer.Stop();
            if (_process != null)
            {
                try { _process.Dispose(); } catch { }
                _process = null;
            }
            base.OnFormClosing(e);
        }

        private void GoPage(Page p)
        {
            if (_page == p) return;
            _page = p;
            _hoverId = "";
            _pressedId = "";
            Cursor = Cursors.Default;
            if (p == Page.Logs) RefreshLogs();
            Invalidate();
        }

        private void RefreshLogs()
        {
            _logs = LogDiscovery.Find(_cnf, _dataDir);
            if (_logs.Count > 0) _latestTail = LogDiscovery.ReadRecordsTail(_logs[0].Path, 5);
            else _latestTail = new string[0];
        }

        private void ChooseCnf()
        {
            if (_runState != RunState.Idle) return;
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Title = "Выберите bin\\cnf.exe из сборки CNF 2.0";
                d.Filter = "CNF 2.0 (cnf.exe)|cnf.exe|Программы (*.exe)|*.exe";
                d.CheckFileExists = true;
                d.Multiselect = false;
                d.RestoreDirectory = true;
                if (d.ShowDialog(this) != DialogResult.OK) return;

                CnfInstallation found = CnfInstallation.FromSelection(d.FileName);
                if (found == null)
                {
                    _homeError = "Это не похоже на CNF 2.0. Нужен файл bin\\cnf.exe из папки сборки.";
                    _justExited = false;
                    Invalidate();
                    return;
                }
                _cnf = found;
                _config.CnfDir = found.RootDir;
                try { _config.Save(_paths.ConfigFile); }
                catch (Exception ex)
                {
                    ErrorLog.Write(_paths, "save config", ex);
                    _homeError = "CNF найден, но путь не сохранился: " + ex.Message;
                }
                _settings = CnfSettings.Load(_dataDir);
                _homeError = null;
                _justExited = false;
                RefreshLogs();
                Invalidate();
            }
        }

        private void ChooseGame()
        {
            if (_runState != RunState.Idle) return;
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Title = "Выберите исполняемый файл игры";
                d.Filter = "Исполняемый файл игры (*.exe)|*.exe|Все файлы (*.*)|*.*";
                d.CheckFileExists = true;
                d.Multiselect = false;
                d.RestoreDirectory = true;
                if (d.ShowDialog(this) != DialogResult.OK) return;

                GameInfo info = GameInfo.Check(d.FileName);
                if (!info.IsValid)
                {
                    _homeError = info.Detail;
                    _justExited = false;
                    Invalidate();
                    return;
                }
                _game = info;
                _homeError = null;
                _justExited = false;
                try { GameInfo.SaveToDataDir(_dataDir, info.ExePath); }
                catch (Exception ex)
                {
                    ErrorLog.Write(_paths, "save game.txt", ex);
                    _homeError = "Игра выбрана, но game.txt не сохранился: " + ex.Message;
                }
                Invalidate();
            }
        }

        private void OpenSettingsFile()
        {
            try
            {
                Directory.CreateDirectory(_dataDir);
                string path = Path.Combine(_dataDir, "settings.ini");
                if (!File.Exists(path)) FileUtil.WriteAllTextAtomic(path, "", new System.Text.UTF8Encoding(false));
                Process.Start(new ProcessStartInfo("notepad.exe", CommandLine.Quote(path)) { UseShellExecute = false });
            }
            catch (Exception ex)
            {
                ErrorLog.Write(_paths, "open settings.ini", ex);
                _settingsNotice = "Не удалось открыть settings.ini: " + ex.Message;
                _settingsNoticeError = true;
                Invalidate();
            }
        }

        private void OpenLogFile(string path)
        {
            try
            {
                if (!File.Exists(path)) { RefreshLogs(); Invalidate(); return; }
                Process.Start(new ProcessStartInfo("notepad.exe", CommandLine.Quote(path)) { UseShellExecute = false });
            }
            catch (Exception ex)
            {
                ErrorLog.Write(_paths, "open log", ex);
                MessageBox.Show(this, "Не удалось открыть журнал:\r\n" + ex.Message, "CNF 2.0", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OpenLogsFolder()
        {
            string dir = null;
            if (_logs.Count > 0) dir = _logs[0].Directory;
            else if (_cnf != null && Directory.Exists(_cnf.LogsDir)) dir = _cnf.LogsDir;
            else dir = Path.Combine(_dataDir, "logs");
            try
            {
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                Process.Start(new ProcessStartInfo("explorer.exe", CommandLine.Quote(dir)) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                ErrorLog.Write(_paths, "open logs folder", ex);
                MessageBox.Show(this, "Не удалось открыть папку журналов:\r\n" + ex.Message, "CNF 2.0", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ChangeSetting(string key, string value)
        {
            if (string.Equals(GetSettingValue(key), value, StringComparison.OrdinalIgnoreCase)) return;
            Dictionary<string, string> changes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            changes[key] = value;
            if (key == CnfSettings.KeyFrameGeneration &&
                (value == "3x" || value == "4x") &&
                _settings.FrameGenerator == "fsr")
            {
                // FSR Frame Generation offers only 2x. Let CNF choose its automatic generator for 3x/4x.
                changes[CnfSettings.KeyFrameGenerator] = "auto";
            }
            try
            {
                CnfSettings.SaveChanges(_dataDir, changes);
                _settings = CnfSettings.Load(_dataDir);
                _settingsNotice = "Сохранено. Применится при следующем запуске.";
                _settingsNoticeError = false;
                _justExited = false;
            }
            catch (Exception ex)
            {
                ErrorLog.Write(_paths, "save settings.ini", ex);
                _settingsNotice = "Не удалось сохранить: " + ex.Message;
                _settingsNoticeError = true;
            }
            Invalidate();
        }

        private void StartGame()
        {
            if (_runState != RunState.Idle) return;
            if (_cnf == null)
            {
                ChooseCnf();
                return;
            }
            if (!_game.IsValid)
            {
                _homeError = _game.Detail;
                Invalidate();
                return;
            }

            _logsBeforeLaunch.Clear();
            foreach (LogFileInfo info in LogDiscovery.Find(_cnf, _dataDir))
                _logsBeforeLaunch.Add(info.Path);

            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = _cnf.CnfExe;
            psi.Arguments = CommandLine.Quote(_game.ExePath);
            psi.WorkingDirectory = _cnf.RootDir;
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            try
            {
                Process p = Process.Start(psi);
                if (p == null) throw new InvalidOperationException("Процесс не был создан.");
                _process = p;
                _launchStartedLocal = DateTime.Now;
                _launchStartedUtc = DateTime.UtcNow;
                _runState = RunState.Launching;
                _homeError = null;
                _justExited = false;
                _justExitedForced = false;
                _closedByUser = false;
                _forcedClose = false;
                _closeRequestedUtc = DateTime.MinValue;
                _hoverId = "";
                _pressedId = "";
                _timer.Start();
                Invalidate();
                WindowState = FormWindowState.Minimized;
            }
            catch (Exception ex)
            {
                ErrorLog.Write(_paths, "start cnf.exe", ex);
                _process = null;
                _runState = RunState.Idle;
                _homeError = "Не удалось запустить CNF 2.0: " + ex.Message;
                _timer.Stop();
                Invalidate();
            }
        }

        /// <summary>Asks the game window to close the normal way (the same as clicking its X).</summary>
        private void BeginCloseGame()
        {
            if (_runState != RunState.Running || _process == null) return;
            try
            {
                if (_process.HasExited) return;
                _closedByUser = true;
                _forcedClose = false;
                _homeError = null;
                _justExited = false;
                _hoverId = "";
                _pressedId = "";
                Cursor = Cursors.Default;
                _runState = RunState.Closing;
                _closeRequestedUtc = DateTime.UtcNow;
                // WM_CLOSE. A false result is tolerated for now: the process may still be creating its window,
                // and if it does not react the forced-close prompt appears after the grace period.
                _process.CloseMainWindow();
                _timer.Start();
                Invalidate();
            }
            catch (Exception ex)
            {
                ErrorLog.Write(_paths, "close cnf.exe", ex);
                _closedByUser = false;
                _runState = RunState.Running;
                _homeError = "Не удалось попросить игру закрыться: " + ex.Message;
                Invalidate();
            }
        }

        /// <summary>Backs out of the forced-close prompt; the game is left running.</summary>
        private void CancelForceClose()
        {
            if (_runState != RunState.ForcePrompt) return;
            _runState = RunState.Running;
            _closedByUser = false;
            _forcedClose = false;
            _closeRequestedUtc = DateTime.MinValue;
            _hoverId = "";
            _pressedId = "";
            Cursor = Cursors.Default;
            Invalidate();
        }

        /// <summary>Ends the process the launcher started, after the user confirms in the forced-close prompt.</summary>
        private void ForceCloseGame()
        {
            if (_runState != RunState.ForcePrompt || _process == null) return;
            try
            {
                if (_process.HasExited) return;
                _closedByUser = true;
                _forcedClose = true;
                _hoverId = "";
                _pressedId = "";
                Cursor = Cursors.Default;
                _runState = RunState.Closing;
                _closeRequestedUtc = DateTime.MaxValue;
                _process.Kill();
                _timer.Start();
                Invalidate();
            }
            catch (Exception ex)
            {
                ErrorLog.Write(_paths, "force close cnf.exe", ex);
                _forcedClose = false;
                _runState = RunState.ForcePrompt;
                _hoverId = "";
                Invalidate();
                MessageBox.Show(this, "Не удалось завершить игру принудительно:\r\n\r\n" + ex.Message,
                    "CNF 2.0", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnTimerTick(object sender, EventArgs e)
        {
            if (_process == null)
            {
                _timer.Stop();
                return;
            }
            bool exited;
            int code = 0;
            try
            {
                exited = _process.HasExited;
                if (exited) code = _process.ExitCode;
            }
            catch (Exception ex)
            {
                ErrorLog.Write(_paths, "poll cnf.exe", ex);
                _timer.Stop();
                return;
            }

            if (!exited)
            {
                if (_runState == RunState.Launching) _runState = RunState.Running;
                if (_runState == RunState.Closing &&
                    _closeRequestedUtc != DateTime.MaxValue &&
                    (DateTime.UtcNow - _closeRequestedUtc).TotalSeconds >= CloseGracePeriodSeconds)
                {
                    _runState = RunState.ForcePrompt;
                    _hoverId = "";
                    _pressedId = "";
                    Cursor = Cursors.Default;
                    if (WindowState != FormWindowState.Minimized) Invalidate();
                    return;
                }
                if (WindowState != FormWindowState.Minimized && _runState != RunState.ForcePrompt) Invalidate();
                return;
            }
            FinishGame(code);
        }

        private void FinishGame(int exitCode)
        {
            bool requestedByUser = _closedByUser;
            bool forced = _forcedClose;
            _timer.Stop();
            try { if (_process != null) _process.Dispose(); } catch { }
            _process = null;
            _runState = RunState.Idle;
            _launchStartedUtc = DateTime.MinValue;
            _closeRequestedUtc = DateTime.MinValue;
            _closedByUser = false;
            _forcedClose = false;

            if (exitCode == 0 || requestedByUser)
            {
                _homeError = null;
                _justExited = true;
                _justExitedForced = forced;
            }
            else
            {
                string newLog = null;
                foreach (LogFileInfo info in LogDiscovery.Find(_cnf, _dataDir))
                {
                    if (!_logsBeforeLaunch.Contains(info.Path)) { newLog = info.Path; break; }
                }
                _homeError = "CNF 2.0 завершился с кодом " + exitCode + ". Игра не запущена.";
                _justExited = false;
                _justExitedForced = false;
            }
            RefreshLogs();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Show();
            try { Activate(); SetForegroundWindow(Handle); } catch { }
            Invalidate();
        }

        private string GetSettingValue(string key)
        {
            if (key == CnfSettings.KeyFrameRateCap) return _settings.FrameRateCap;
            if (key == CnfSettings.KeyFrameGeneration) return _settings.FrameGeneration;
            if (key == CnfSettings.KeyFrameGenerator) return _settings.FrameGenerator;
            if (key == CnfSettings.KeyReflex) return _settings.Reflex;
            if (key == CnfSettings.KeyOverlay) return _settings.Overlay;
            if (key == CnfSettings.KeyFullscreen) return _settings.Fullscreen;
            if (key == CnfSettings.KeyHdr) return _settings.Hdr;
            return "";
        }
    }
}
