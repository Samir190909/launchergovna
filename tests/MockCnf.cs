using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace CnfLauncherTests
{
    /// <summary>
    /// Stand-in for bin\cnf.exe used by the isolated UI/launch tests.
    ///  - a name containing "fail" exits headless with code 7 after writing an ERROR log;
    ///  - a name containing "hang" shows a window that ignores WM_CLOSE (for the forced-close prompt);
    ///  - other names show a normal window and exit after the timer, or earlier when closed via WM_CLOSE.
    /// It records the arguments, working directory and how it was closed in last-launch.txt next to the build root.
    /// </summary>
    internal static class MockCnf
    {
        [STAThread]
        private static int Main(string[] args)
        {
            string exeDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            string root = Path.GetDirectoryName(exeDir);
            string logs = Path.Combine(root, "logs");
            Directory.CreateDirectory(logs);
            string game = args.Length > 0 ? args[0] : "";
            string name = Path.GetFileName(game).ToLowerInvariant();
            bool fail = name.Contains("fail");
            bool hang = name.Contains("hang");
            bool slow = name.Contains("slow");
            bool auto = name.Contains("auto");
            int pid = Process.GetCurrentProcess().Id;
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            string logPath = Path.Combine(logs, "cnf-" + stamp + "-" + pid.ToString() + ".log");

            if (fail)
            {
                using (StreamWriter w = OpenLog(logPath, pid, game))
                {
                    w.Flush();
                    Thread.Sleep(600);
                    w.WriteLine("    0.610000 ERROR host    [" + pid + "] mock runtime failure: exit code 7");
                }
                WriteMarker(root, 7, args, "failure");
                return 7;
            }
            return RunWindow(root, logPath, pid, game, args, hang, slow, auto);
        }

        private static StreamWriter OpenLog(string logPath, int pid, string game)
        {
            StreamWriter w = new StreamWriter(logPath, false, new UTF8Encoding(false));
            w.WriteLine("    0.010000 INFO  host    [" + pid + "] mock CNF 2.0 started");
            w.WriteLine("    0.020000 INFO  host    [" + pid + "] game argument " + game);
            w.WriteLine("    0.030000 INFO  host    [" + pid + "] working directory " + Environment.CurrentDirectory);
            return w;
        }

        private static int RunWindow(string root, string logPath, int pid, string game, string[] args, bool hang, bool slow, bool auto)
        {
            StreamWriter log = OpenLog(logPath, pid, game);
            log.Flush();
            string closedBy = "";
            bool allowClose = false;
            Form window = new Form();
            window.Text = hang ? "Mock CNF 2.0 — ignored close" : "Mock CNF 2.0 — running";
            window.ClientSize = new Size(390, 104);
            window.StartPosition = FormStartPosition.CenterScreen;
            window.FormBorderStyle = FormBorderStyle.FixedSingle;
            window.MaximizeBox = false;
            window.MinimizeBox = false;
            window.ShowInTaskbar = true;
            Label label = new Label();
            label.Dock = DockStyle.Fill;
            label.TextAlign = ContentAlignment.MiddleCenter;
            label.Font = new Font("Segoe UI", 10f);
            label.Text = hang
                ? "Макет CNF: игнорирую запрос закрытия"
                : "Макет CNF 2.0 запущен\r\nОкно закроется по команде лаунчера";
            window.Controls.Add(label);

            System.Windows.Forms.Timer closeTimer = new System.Windows.Forms.Timer();
            closeTimer.Interval = 900;
            closeTimer.Tick += delegate
            {
                closeTimer.Stop();
                allowClose = true;
                window.Close();
            };

            System.Windows.Forms.Timer autoTimer = new System.Windows.Forms.Timer();
            autoTimer.Interval = slow ? 15000 : (auto ? 3000 : 250);
            autoTimer.Tick += delegate
            {
                autoTimer.Stop();
                if (allowClose) return;
                closedBy = "timer";
                allowClose = true;
                window.Close();
            };

            window.FormClosing += delegate(object sender, FormClosingEventArgs e)
            {
                if (hang)
                {
                    // A stuck/hung game: WM_CLOSE is acknowledged but the process stays alive until killed.
                    e.Cancel = true;
                    closedBy = "ignored";
                    return;
                }
                if (!allowClose)
                {
                    // Take a moment to close, so the launcher's "Closing…" state is visible and testable.
                    e.Cancel = true;
                    closedBy = "window";
                    label.Text = "Макет CNF: закрываюсь по WM_CLOSE…";
                    closeTimer.Start();
                }
            };

            window.Shown += delegate
            {
                if (!hang) autoTimer.Start();
            };
            try
            {
                Application.Run(window);
            }
            finally
            {
                autoTimer.Stop();
                closeTimer.Stop();
                autoTimer.Dispose();
                closeTimer.Dispose();
                log.WriteLine("    0.400000 INFO  os      [" + pid + "] the mock title was closed (" + closedBy + "); the process ends");
                log.Dispose();
                window.Dispose();
            }
            WriteMarker(root, 0, args, closedBy);
            return 0;
        }

        private static void WriteMarker(string root, int code, string[] args, string closedBy)
        {
            StringBuilder marker = new StringBuilder();
            marker.AppendLine("exitCode=" + code.ToString());
            marker.AppendLine("argumentCount=" + args.Length.ToString());
            marker.AppendLine("argument=" + (args.Length > 0 ? args[0] : ""));
            marker.AppendLine("workingDirectory=" + Environment.CurrentDirectory);
            marker.AppendLine("closedBy=" + closedBy);
            File.WriteAllText(Path.Combine(root, "last-launch.txt"), marker.ToString(), new UTF8Encoding(false));
        }
    }
}
