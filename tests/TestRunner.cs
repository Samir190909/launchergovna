using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using CnfLauncher;

namespace CnfLauncherTests
{
    internal static class TestRunner
    {
        private static int _passed;
        private static int _failed;

        private static void Check(bool condition, string name)
        {
            if (condition) { _passed++; Console.WriteLine("  ok   " + name); }
            else { _failed++; Console.WriteLine("  FAIL " + name); }
        }

        private static void Equal(string actual, string expected, string name)
        {
            bool ok = string.Equals(actual, expected, StringComparison.Ordinal);
            Check(ok, name);
            if (!ok) Console.WriteLine("       expected: " + Show(expected) + "\n       actual:   " + Show(actual));
        }

        private static string Show(string s)
        {
            if (s == null) return "<null>";
            return s.Replace("\r", "\\r").Replace("\n", "\\n");
        }

        private static void Touch(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, "", new UTF8Encoding(false));
        }

        [STAThread]
        private static int Main()
        {
            string temp = Path.Combine(Path.GetTempPath(), "cnf-launcher-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            try
            {
                Console.WriteLine("[CommandLine.Quote]");
                TestQuote();
                Console.WriteLine("[IniDocument]");
                TestIni(temp);
                Console.WriteLine("[CnfSettings]");
                TestSettings(temp);
                Console.WriteLine("[GameInfo]");
                TestGame(temp);
                Console.WriteLine("[CnfInstallation / locator]");
                TestCnf(temp);
                Console.WriteLine("[LogDiscovery]");
                TestLogs(temp);
                Console.WriteLine("[AppConfig]");
                TestConfig(temp);
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine("UNHANDLED: " + ex);
            }
            finally
            {
                try { Directory.Delete(temp, true); } catch { }
            }
            Console.WriteLine();
            Console.WriteLine("Passed: " + _passed + ", failed: " + _failed);
            return _failed == 0 ? 0 : 1;
        }

        private static void TestQuote()
        {
            Equal(CommandLine.Quote(@"C:\Games\game.exe"), @"C:\Games\game.exe", "plain path stays plain");
            Equal(CommandLine.Quote(@"C:\My Games\game.exe"), "\"C:\\My Games\\game.exe\"", "path with spaces is quoted");
            Equal(CommandLine.Quote("a \"b\" c"), "\"a \\\"b\\\" c\"", "embedded quotes are escaped");
            Equal(CommandLine.Quote("a b\\"), "\"a b\\\\\"", "trailing backslash is doubled before closing quote");
            Equal(CommandLine.Quote(@"C:\Игры\Моя игра\game.exe"), "\"C:\\Игры\\Моя игра\\game.exe\"", "Cyrillic path with spaces is quoted");
        }

        private static void TestIni(string temp)
        {
            string path = Path.Combine(temp, "doc.ini");
            string original = "# top comment\r\noverlay = on\r\nframe_rate_cap = 60\r\n\r\n[picture]\r\nbloom = on\r\nframe_rate_cap = 999\r\n";
            File.WriteAllText(path, original, new UTF8Encoding(false));
            IniDocument doc = IniDocument.Load(path);
            string v;
            Check(doc.TryGetTopLevel("overlay", out v) && v == "on", "reads top-level value");
            Check(!doc.TryGetTopLevel("bloom", out v), "does not read keys inside a section as top-level");
            doc.SetTopLevel("overlay", "off");
            doc.SetTopLevel("frame_rate_cap", "90");
            doc.SetTopLevel("reflex", "on");
            string expected = "# top comment\r\noverlay = off\r\nframe_rate_cap = 90\r\nreflex = on\r\n\r\n[picture]\r\nbloom = on\r\nframe_rate_cap = 999\r\n";
            Equal(doc.Render(), expected, "updates top-level keys, inserts missing one before sections, leaves section/comments intact");

            string lf = Path.Combine(temp, "lf.ini");
            File.WriteAllText(lf, "overlay=on\n[picture]\nbloom=on", new UTF8Encoding(false));
            IniDocument lfDoc = IniDocument.Load(lf);
            lfDoc.SetTopLevel("overlay", "off");
            lfDoc.SetTopLevel("hdr", "off");
            Equal(lfDoc.Render(), "overlay = off\nhdr = off\n[picture]\nbloom=on", "LF is kept and no-trailing-newline file stays that way");

            string missing = Path.Combine(temp, "new.ini");
            IniDocument fresh = IniDocument.Load(missing);
            fresh.SetTopLevel("overlay", "off");
            Equal(fresh.Render(), "overlay = off\r\n", "new document gets CRLF and a trailing newline");

            // Repeated save through the public API keeps every unrelated byte.
            string data = Path.Combine(temp, "data-ini");
            Directory.CreateDirectory(data);
            string settings = Path.Combine(data, "settings.ini");
            File.WriteAllText(settings, original, new UTF8Encoding(false));
            CnfSettings.SaveChanges(data, new Dictionary<string, string> { { "reflex", "on" } });
            CnfSettings.SaveChanges(data, new Dictionary<string, string> { { "overlay", "off" } });
            string after = File.ReadAllText(settings, Encoding.UTF8);
            Check(after.Contains("# top comment\r\n") && after.Contains("\r\n\r\n[picture]\r\nbloom = on\r\nframe_rate_cap = 999\r\n"), "SaveChanges preserves comments, blank lines and section values");
            Check(after.Contains("reflex = on\r\n") && after.Contains("overlay = off\r\n"), "SaveChanges writes requested values");
            Check(Directory.GetFiles(data, "*.tmp").Length == 0, "no temp files are left behind");
        }

        private static void TestSettings(string temp)
        {
            string data = Path.Combine(temp, "no-settings");
            CnfSettings d = CnfSettings.Load(data);
            Equal(d.FrameRateCap, "60", "default frame_rate_cap 60");
            Equal(d.FrameGeneration, "off", "default frame_generation off");
            Equal(d.FrameGenerator, "auto", "default frame_generator auto");
            Equal(d.Reflex, "off", "default reflex off");
            Equal(d.Overlay, "on", "default overlay on");
            Equal(d.Fullscreen, "on", "default fullscreen on");
            Equal(d.Hdr, "auto", "default hdr auto");

            string data2 = Path.Combine(temp, "parse-settings");
            Directory.CreateDirectory(data2);
            File.WriteAllText(Path.Combine(data2, "settings.ini"),
                "overlay = off\r\nreflex = on\r\nframe_generation = 4x\r\nframe_generator = dlss\r\nframe_rate_cap = 77\r\nfullscreen = off\r\nhdr = on\r\n[picture]\r\nhdr = off\r\n",
                new UTF8Encoding(false));
            CnfSettings s = CnfSettings.Load(data2);
            Equal(s.FrameRateCap, "60", "unknown frame_rate_cap falls back to default");
            Equal(s.FrameGeneration, "4x", "reads 4x frame generation");
            Equal(s.FrameGenerator, "dlss", "reads frame_generator");
            Equal(s.Overlay, "off", "reads overlay");
            Equal(s.Reflex, "on", "reads reflex");
            Equal(s.Fullscreen, "off", "reads fullscreen");
            Equal(s.Hdr, "auto", "invalid hdr and a section value do not override top-level default");

            string data3 = Path.Combine(temp, "fresh-settings-dir");
            CnfSettings.SaveChanges(data3, new Dictionary<string, string> { { "frame_rate_cap", "90" }, { "frame_generation", "3x" }, { "frame_generator", "auto" } });
            string text = File.ReadAllText(Path.Combine(data3, "settings.ini"));
            Check(text.Contains("frame_rate_cap = 90\r\n") && text.Contains("frame_generation = 3x\r\n") && text.Contains("frame_generator = auto\r\n"), "creates a settings file from changed values only");
            CnfSettings s3 = CnfSettings.Load(data3);
            Equal(s3.FrameRateCap, "90", "reads back saved cap");
            Equal(s3.FrameGeneration, "3x", "reads back saved generation");
            Equal(s3.FrameGenerator, "auto", "reads back saved generator");
            Check(File.Exists(Path.Combine(data3, "settings.ini")), "settings.ini exists");
        }

        private static void TestGame(string temp)
        {
            string dir = Path.Combine(temp, "My Games", "Игра");
            Directory.CreateDirectory(dir);
            string exe = Path.Combine(dir, "game_scarlett_master.exe");
            File.WriteAllText(exe, "mock");

            GameInfo none = GameInfo.Check("");
            Check(none.Issue == GameIssue.NotChosen && !none.IsValid, "empty path -> NotChosen");
            GameInfo missing = GameInfo.Check(Path.Combine(dir, "absent.exe"));
            Check(missing.Issue == GameIssue.FileMissing, "absent exe -> FileMissing");
            GameInfo noData = GameInfo.Check(exe);
            Check(noData.Issue == GameIssue.MissingData && noData.Detail.Contains("shaders.rpf") && noData.Detail.Contains("audio.rpf"), "missing rpf files are named");
            File.WriteAllText(Path.Combine(dir, "shaders.rpf"), "mock");
            GameInfo oneMissing = GameInfo.Check(exe);
            Check(oneMissing.Issue == GameIssue.MissingData && oneMissing.Detail.Contains("audio.rpf") && !oneMissing.Detail.Contains("shaders.rpf"), "only the remaining missing file is named");
            File.WriteAllText(Path.Combine(dir, "audio.rpf"), "mock");
            GameInfo valid = GameInfo.Check(" \"" + exe + "\" ");
            Check(valid.IsValid && valid.ExePath == exe && valid.Folder == dir, "quoted valid path -> ready, Unicode folder kept");

            string data = Path.Combine(temp, "game-data");
            GameInfo.SaveToDataDir(data, exe);
            GameInfo loaded = GameInfo.FromDataDir(data);
            Check(loaded.IsValid && loaded.ExePath == exe, "game.txt round-trips a Cyrillic path with spaces");
            string saved = File.ReadAllText(Path.Combine(data, "game.txt"));
            Check(saved == exe + "\r\n", "game.txt contains just the path and CRLF");
            Check(GameInfo.FromDataDir(Path.Combine(temp, "nonexistent-data")).Issue == GameIssue.NotChosen, "missing game.txt -> NotChosen");
        }

        private static void TestCnf(string temp)
        {
            string root = Path.Combine(temp, "cnf-abc123def456");
            string cnfExe = Path.Combine(root, "bin", "cnf.exe");
            Touch(cnfExe);
            CnfInstallation c = CnfInstallation.TryCreate(root);
            Check(c != null && c.CnfExe == cnfExe && c.LogsDir == Path.Combine(root, "logs"), "root is valid when bin\\cnf.exe exists");
            Equal(c.BuildLabel, "abc123def456", "build label from the cnf-<hash> folder name");
            CnfInstallation none = CnfInstallation.TryCreate(Path.Combine(temp, "no-cnf"));
            Check(none == null, "folder without bin\\cnf.exe is rejected");
            CnfInstallation byExe = CnfInstallation.FromSelection(cnfExe);
            Check(byExe != null && byExe.RootDir == root, "FromSelection accepts bin\\cnf.exe");
            CnfInstallation byRoot = CnfInstallation.FromSelection(root);
            Check(byRoot != null && byRoot.RootDir == root, "FromSelection accepts the root folder");
            Check(CnfInstallation.FromSelection(Path.Combine(root, "bin", "not-cnf.exe")) == null, "another exe is rejected");

            string launcherDir = Path.Combine(root, "launcher");
            Directory.CreateDirectory(launcherDir);
            AppPaths paths = new AppPaths();
            paths.ExeDir = launcherDir;
            paths.HomeDir = Path.Combine(temp, "home-for-detect");
            paths.ConfigFile = Path.Combine(paths.HomeDir, "config.ini");
            AppConfig cfg = new AppConfig();
            CnfInstallation detected = CnfLocator.Resolve(paths, cfg);
            Check(detected != null && detected.RootDir == root, "launcher in a subfolder detects the CNF root above it");
            Equal(cfg.CnfDir, root, "detected path is remembered in config");
            Check(File.Exists(paths.ConfigFile), "config was written on detection");

            AppConfig savedCfg = new AppConfig();
            savedCfg.CnfDir = root;
            Check(CnfLocator.Resolve(paths, savedCfg).RootDir == root, "saved cnf_dir is used first");
        }

        private static void TestLogs(string temp)
        {
            string root = Path.Combine(temp, "cnf-logs-test");
            string rootLogs = Path.Combine(root, "logs");
            string data = Path.Combine(temp, "logs-data");
            string dataLogs = Path.Combine(data, "logs");
            Directory.CreateDirectory(rootLogs);
            Directory.CreateDirectory(dataLogs);
            CnfInstallation cnf = new CnfInstallation();
            cnf.RootDir = root;
            cnf.LogsDir = rootLogs;
            string oldLog = Path.Combine(rootLogs, "cnf-20260101-100000-1111.log");
            string newLog = Path.Combine(dataLogs, "cnf-20260102-120000-2222.log");
            File.WriteAllText(oldLog, "old log", Encoding.UTF8);
            File.SetLastWriteTime(oldLog, new DateTime(2026, 1, 1, 10, 0, 0));
            File.WriteAllText(newLog, "new log", Encoding.UTF8);
            File.SetLastWriteTime(newLog, new DateTime(2026, 1, 2, 12, 0, 0));
            File.WriteAllText(Path.Combine(rootLogs, "not-a-log.txt"), "x");
            List<LogFileInfo> logs = LogDiscovery.Find(cnf, data);
            Check(logs.Count == 2, "finds CNF logs in the build logs and the LocalAppData fallback");
            Check(logs[0].Path == newLog && logs[1].Path == oldLog, "newest log comes first");
            Equal(logs[0].Directory, dataLogs, "log knows its folder");

            string records = "    0.100000 INFO  host    [1] first record\n" +
                             "                                     continuation, not a record\n" +
                             "    0.200000 WARN  d3d12x  [1] second record\n" +
                             "    0.300000 ERROR host    [1] third record\n" +
                             "    0.400000 INFO  os      [1] fourth record\n";
            string rp = Path.Combine(temp, "records.log");
            File.WriteAllText(rp, records, Encoding.UTF8);
            string[] tail = LogDiscovery.ReadRecordsTail(rp, 2);
            Check(tail.Length == 2, "tail returns the requested number of record lines");
            Check(tail[0].Contains("ERROR host") && tail[1].Contains("fourth record"), "continuation lines are skipped and order is oldest to newest");
            Check(LogDiscovery.ReadRecordsTail(Path.Combine(temp, "absent.log"), 5).Length == 0, "missing log returns an empty tail");
        }

        private static void TestConfig(string temp)
        {
            string path = Path.Combine(temp, "cfg-home", "config.ini");
            AppConfig c = new AppConfig();
            c.CnfDir = @"C:\Games\CNF 2.0\cnf-ee424ca0e9";
            c.DataDir = @"D:\Данные CNF";
            c.Save(path);
            AppConfig l = AppConfig.Load(path);
            Equal(l.CnfDir, c.CnfDir, "cnf_dir round-trips spaces and Cyrillic");
            Equal(l.DataDir, c.DataDir, "data_dir round-trips");
            File.WriteAllText(path, "garbage\r\nnot-an-ini\r\n[section]\r\ncnf_dir = inside-section\r\n", Encoding.UTF8);
            AppConfig bad = AppConfig.Load(path);
            Equal(bad.CnfDir, "", "malformed config is ignored safely");
            Check(FileUtil.FormatSize(512).EndsWith("Б"), "size formatting returns bytes");
            Check(FileUtil.FormatSize(2048).Contains("КБ"), "size formatting returns KB");
        }
    }
}
