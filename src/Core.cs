using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace CnfLauncher
{
    internal static class AppIdentity
    {
        public const string DisplayName = "CNF 2.0 Launcher";
        public const string ShortName = "CNF 2.0";
        public const string Version = "1.1.0";
        public const string ExeName = "CNF-Launcher.exe";
    }

    /// <summary>Where the launcher keeps its own small config and where CNF keeps its data.</summary>
    internal sealed class AppPaths
    {
        public string ExeDir;
        public string HomeDir;
        public string ConfigFile;
        public bool Portable;

        public static AppPaths Resolve()
        {
            string exeDir = TrimDir(AppDomain.CurrentDomain.BaseDirectory);
            bool portable = File.Exists(Path.Combine(exeDir, "portable.flag"));
            string home = Environment.GetEnvironmentVariable("CNF_LAUNCHER_HOME");
            if (!string.IsNullOrWhiteSpace(home))
            {
                home = Path.GetFullPath(home.Trim());
            }
            else if (portable)
            {
                home = Path.Combine(exeDir, "data");
            }
            else
            {
                string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                home = Path.Combine(local, "cnf-launcher");
            }

            AppPaths p = new AppPaths();
            p.ExeDir = exeDir;
            p.HomeDir = TrimDir(home);
            p.ConfigFile = Path.Combine(p.HomeDir, "config.ini");
            p.Portable = portable;
            return p;
        }

        public static string TrimDir(string path)
        {
            if (path == null) return "";
            string full = Path.GetFullPath(path.Trim());
            if (full.Length > 3) full = full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return full;
        }
    }

    internal sealed class AppConfig
    {
        public string CnfDir = "";
        public string DataDir = "";

        public static AppConfig Load(string path)
        {
            AppConfig cfg = new AppConfig();
            try
            {
                if (!File.Exists(path)) return cfg;
                string[] lines = File.ReadAllLines(path);
                bool inSection = false;
                foreach (string raw in lines)
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line[0] == '#' || line[0] == ';') continue;
                    if (line[0] == '[') { inSection = true; continue; }
                    if (inSection) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim().ToLowerInvariant();
                    string val = line.Substring(eq + 1).Trim();
                    if (key == "cnf_dir") cfg.CnfDir = val;
                    else if (key == "data_dir") cfg.DataDir = val;
                }
            }
            catch
            {
                // A damaged config is treated as an empty one; paths are detected again.
            }
            return cfg;
        }

        public void Save(string path)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# CNF 2.0 Launcher - user settings");
            sb.AppendLine("# cnf_dir: root of a CNF build (the folder that contains bin\\cnf.exe)");
            sb.AppendLine("cnf_dir=" + (CnfDir ?? ""));
            if (!string.IsNullOrEmpty(DataDir)) sb.AppendLine("data_dir=" + DataDir);
            FileUtil.WriteAllTextAtomic(path, sb.ToString(), new UTF8Encoding(false));
        }

        public string ResolveDataDir(AppPaths paths)
        {
            string env = Environment.GetEnvironmentVariable("CNF_LAUNCHER_DATA_DIR");
            if (!string.IsNullOrWhiteSpace(env)) return AppPaths.TrimDir(env);
            if (!string.IsNullOrWhiteSpace(DataDir)) return AppPaths.TrimDir(DataDir);
            if (paths.Portable) return Path.Combine(paths.HomeDir, "cnf-data");
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "cnf");
        }
    }

    internal static class FileUtil
    {
        public static void WriteAllTextAtomic(string path, string text, Encoding encoding)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string temp = path + ".launcher-" + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllText(temp, text, encoding);
            try
            {
                if (File.Exists(path))
                {
                    try
                    {
                        File.Replace(temp, path, null, true);
                    }
                    catch
                    {
                        File.Copy(temp, path, true);
                        File.Delete(temp);
                    }
                }
                else
                {
                    File.Move(temp, path);
                }
            }
            finally
            {
                try { if (File.Exists(temp)) File.Delete(temp); } catch { }
            }
        }

        public static string FormatSize(long bytes)
        {
            CultureInfo ci = CultureInfo.CurrentCulture;
            if (bytes < 1024) return bytes.ToString(ci) + " Б";
            if (bytes < 1024L * 1024L) return (bytes / 1024.0).ToString("0.#", ci) + " КБ";
            if (bytes < 1024L * 1024L * 1024L) return (bytes / (1024.0 * 1024.0)).ToString("0.#", ci) + " МБ";
            return (bytes / (1024.0 * 1024.0 * 1024.0)).ToString("0.##", ci) + " ГБ";
        }
    }

    internal sealed class CnfInstallation
    {
        public string RootDir;
        public string BinDir;
        public string CnfExe;
        public string LogsDir;
        public string BuildLabel;

        public static CnfInstallation TryCreate(string root)
        {
            if (string.IsNullOrWhiteSpace(root)) return null;
            string full;
            try { full = AppPaths.TrimDir(root); } catch { return null; }
            string bin = Path.Combine(full, "bin");
            string exe = Path.Combine(bin, "cnf.exe");
            if (!File.Exists(exe)) return null;

            CnfInstallation cnf = new CnfInstallation();
            cnf.RootDir = full;
            cnf.BinDir = bin;
            cnf.CnfExe = exe;
            cnf.LogsDir = Path.Combine(full, "logs");
            Match m = Regex.Match(Path.GetFileName(full), "^cnf-([0-9a-fA-F]{6,40})$", RegexOptions.IgnoreCase);
            cnf.BuildLabel = m.Success ? m.Groups[1].Value.ToLowerInvariant() : "";
            return cnf;
        }

        /// <summary>Accepts the cnf.exe the user picked, or a folder that is a CNF build root.</summary>
        public static CnfInstallation FromSelection(string selected)
        {
            if (string.IsNullOrWhiteSpace(selected)) return null;
            string full;
            try { full = Path.GetFullPath(selected.Trim().Trim('"')); } catch { return null; }

            if (File.Exists(full) && Path.GetFileName(full).Equals("cnf.exe", StringComparison.OrdinalIgnoreCase))
            {
                string bin = Path.GetDirectoryName(full);
                string root = Path.GetDirectoryName(bin);
                CnfInstallation byExe = TryCreate(root);
                if (byExe != null) return byExe;
            }
            if (Directory.Exists(full))
            {
                CnfInstallation direct = TryCreate(full);
                if (direct != null) return direct;
                try
                {
                    if (Path.GetFileName(full).Equals("bin", StringComparison.OrdinalIgnoreCase))
                    {
                        CnfInstallation parent = TryCreate(Path.GetDirectoryName(full));
                        if (parent != null) return parent;
                    }
                }
                catch { }
            }
            return null;
        }
    }

    /// <summary>Finds the CNF build without asking: beside the launcher, in its config, or nearby.</summary>
    internal static class CnfLocator
    {
        public static CnfInstallation Resolve(AppPaths paths, AppConfig cfg)
        {
            CnfInstallation saved = CnfInstallation.TryCreate(cfg.CnfDir);
            if (saved != null) return saved;

            // Keeps diagnostic/test launches isolated from builds lying around on the machine.
            if (Environment.GetEnvironmentVariable("CNF_LAUNCHER_NO_DETECT") == "1") return null;
            CnfInstallation found = AutoDetect(paths.ExeDir);
            if (found != null)
            {
                cfg.CnfDir = found.RootDir;
                try { cfg.Save(paths.ConfigFile); } catch { }
            }
            return found;
        }

        public static CnfInstallation AutoDetect(string exeDir)
        {
            // 1. The launcher is inside a CNF folder, or in a subfolder next to it.
            string dir = exeDir;
            for (int i = 0; i < 4 && !string.IsNullOrEmpty(dir); i++)
            {
                CnfInstallation here = CnfInstallation.TryCreate(dir);
                if (here != null) return here;
                DirectoryInfo parent = Directory.GetParent(dir);
                if (parent == null) break;
                dir = parent.FullName;
            }

            // 2. A small, bounded scan of the usual places where a downloaded build lives.
            List<string> roots = new List<string>();
            AddRoot(roots, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
            AddRoot(roots, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"));
            AddRoot(roots, Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
            AddRoot(roots, Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
            AddRoot(roots, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Games"));
            string systemDrive = Path.GetPathRoot(Environment.SystemDirectory);
            if (!string.IsNullOrEmpty(systemDrive))
            {
                AddRoot(roots, Path.Combine(systemDrive, "Games"));
                AddRoot(roots, Path.Combine(systemDrive, "CNF"));
            }

            Stopwatch watch = Stopwatch.StartNew();
            int visited = 0;
            foreach (string root in roots)
            {
                if (watch.ElapsedMilliseconds > 2200 || visited > 5000) break;
                CnfInstallation direct = CnfInstallation.TryCreate(root);
                if (direct != null) return direct;

                Queue<KeyValuePair<string, int>> queue = new Queue<KeyValuePair<string, int>>();
                try
                {
                    foreach (string child in Directory.GetDirectories(root))
                    {
                        if (IsCnfNamed(child)) queue.Enqueue(new KeyValuePair<string, int>(child, 1));
                    }
                }
                catch { continue; }

                while (queue.Count > 0 && watch.ElapsedMilliseconds <= 2200 && visited <= 5000)
                {
                    KeyValuePair<string, int> item = queue.Dequeue();
                    visited++;
                    CnfInstallation candidate = CnfInstallation.TryCreate(item.Key);
                    if (candidate != null) return candidate;
                    if (item.Value >= 4) continue;
                    try
                    {
                        DirectoryInfo di = new DirectoryInfo(item.Key);
                        if ((di.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                        foreach (string child in Directory.GetDirectories(item.Key))
                        {
                            string name = Path.GetFileName(child);
                            if (name.Equals("bin", StringComparison.OrdinalIgnoreCase) ||
                                name.Equals("obj", StringComparison.OrdinalIgnoreCase) ||
                                name.Equals("node_modules", StringComparison.OrdinalIgnoreCase) ||
                                name.Equals(".git", StringComparison.OrdinalIgnoreCase)) continue;
                            queue.Enqueue(new KeyValuePair<string, int>(child, item.Value + 1));
                        }
                    }
                    catch { }
                }
            }
            return null;
        }

        private static void AddRoot(List<string> roots, string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return;
            string full;
            try { full = AppPaths.TrimDir(path); } catch { return; }
            if (roots.Any(r => r.Equals(full, StringComparison.OrdinalIgnoreCase))) return;
            roots.Add(full);
        }

        private static bool IsCnfNamed(string dir)
        {
            string name = Path.GetFileName(dir);
            return name.IndexOf("cnf", StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }

    internal enum GameIssue
    {
        None,
        NotChosen,
        FileMissing,
        MissingData
    }

    internal sealed class GameInfo
    {
        public string ExePath = "";
        public string Folder = "";
        public GameIssue Issue = GameIssue.NotChosen;
        public string Detail = "";

        public bool IsValid { get { return Issue == GameIssue.None; } }

        public static GameInfo FromDataDir(string dataDir)
        {
            string path = Path.Combine(dataDir, "game.txt");
            if (!File.Exists(path))
            {
                GameInfo none = new GameInfo();
                none.Detail = "Файл игры ещё не выбран.";
                return none;
            }
            string exe;
            try { exe = File.ReadAllText(path).Trim().Trim('\uFEFF').Trim('"'); }
            catch (Exception ex)
            {
                GameInfo bad = new GameInfo();
                bad.Detail = "Не удалось прочитать game.txt: " + ex.Message;
                return bad;
            }
            return Check(exe);
        }

        public static GameInfo Check(string exePath)
        {
            GameInfo info = new GameInfo();
            info.ExePath = (exePath ?? "").Trim().Trim('"');
            if (info.ExePath.Length == 0)
            {
                info.Issue = GameIssue.NotChosen;
                info.Detail = "Файл игры ещё не выбран.";
                return info;
            }
            try { info.Folder = Path.GetDirectoryName(info.ExePath); }
            catch { info.Folder = ""; }
            if (string.IsNullOrEmpty(info.Folder) || !File.Exists(info.ExePath))
            {
                info.Issue = GameIssue.FileMissing;
                info.Detail = "Исполняемый файл игры не найден по сохранённому пути.";
                return info;
            }
            List<string> missing = new List<string>();
            if (!File.Exists(Path.Combine(info.Folder, "shaders.rpf"))) missing.Add("shaders.rpf");
            if (!File.Exists(Path.Combine(info.Folder, "audio.rpf"))) missing.Add("audio.rpf");
            if (missing.Count > 0)
            {
                info.Issue = GameIssue.MissingData;
                info.Detail = "Рядом с exe нет " + string.Join(" и ", missing.ToArray()) + ".";
                return info;
            }
            info.Issue = GameIssue.None;
            info.Detail = "";
            return info;
        }

        public static void SaveToDataDir(string dataDir, string exePath)
        {
            Directory.CreateDirectory(dataDir);
            string path = Path.Combine(dataDir, "game.txt");
            FileUtil.WriteAllTextAtomic(path, exePath + "\r\n", new UTF8Encoding(false));
        }
    }

    /// <summary>
    /// A line-preserving INI document. Only the keys the launcher owns are replaced; comments, sections and all other
    /// lines stay exactly as CNF wrote them.
    /// </summary>
    internal sealed class IniDocument
    {
        private readonly List<string> _lines = new List<string>();
        private string _newline = "\r\n";
        private bool _trailingNewline = true;

        public static IniDocument Load(string path)
        {
            IniDocument doc = new IniDocument();
            if (!File.Exists(path)) return doc;
            string text = File.ReadAllText(path, Encoding.UTF8);
            doc._newline = text.Contains("\r\n") ? "\r\n" : "\n";
            doc._trailingNewline = text.Length == 0 || text.EndsWith("\n") || text.EndsWith("\r");
            string normalized = text.Replace("\r\n", "\n").Replace('\r', '\n');
            string[] parts = normalized.Split('\n');
            int count = parts.Length;
            if (count > 0 && parts[count - 1].Length == 0) count--;
            for (int i = 0; i < count; i++) doc._lines.Add(parts[i]);
            return doc;
        }

        private static bool IsSection(string line)
        {
            string t = line.Trim();
            return t.Length >= 2 && t[0] == '[' && t.IndexOf(']') > 0;
        }

        private static bool TryTopLevel(string line, out string key, out string value)
        {
            key = null;
            value = null;
            string trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed[0] == '#' || trimmed[0] == ';' || IsSection(trimmed)) return false;
            int eq = line.IndexOf('=');
            if (eq <= 0) return false;
            string k = line.Substring(0, eq).Trim();
            if (k.Length == 0) return false;
            key = k;
            value = line.Substring(eq + 1).Trim();
            return true;
        }

        public bool TryGetTopLevel(string key, out string value)
        {
            value = null;
            foreach (string line in _lines)
            {
                if (IsSection(line)) break;
                string k, v;
                if (TryTopLevel(line, out k, out v) && k.Equals(key, StringComparison.OrdinalIgnoreCase))
                {
                    value = v;
                    return true;
                }
            }
            return false;
        }

        public void SetTopLevel(string key, string value)
        {
            int firstSection = -1;
            for (int i = 0; i < _lines.Count; i++)
            {
                if (IsSection(_lines[i])) { firstSection = i; break; }
                string k, v;
                if (TryTopLevel(_lines[i], out k, out v) && k.Equals(key, StringComparison.OrdinalIgnoreCase))
                {
                    _lines[i] = key + " = " + value;
                    return;
                }
            }

            string newLine = key + " = " + value;
            if (firstSection < 0)
            {
                _lines.Add(newLine);
            }
            else
            {
                int at = firstSection;
                while (at > 0 && _lines[at - 1].Trim().Length == 0) at--;
                _lines.Insert(at, newLine);
            }
        }

        public string Render()
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < _lines.Count; i++)
            {
                sb.Append(_lines[i]);
                if (i < _lines.Count - 1 || _trailingNewline) sb.Append(_newline);
            }
            return sb.ToString();
        }

        public void Save(string path)
        {
            FileUtil.WriteAllTextAtomic(path, Render(), new UTF8Encoding(false));
        }
    }

    /// <summary>The few top-level options shown on the launcher's settings page, with CNF's defaults.</summary>
    internal sealed class CnfSettings
    {
        public const string KeyFrameRateCap = "frame_rate_cap";
        public const string KeyFrameGeneration = "frame_generation";
        public const string KeyFrameGenerator = "frame_generator";
        public const string KeyReflex = "reflex";
        public const string KeyOverlay = "overlay";
        public const string KeyFullscreen = "fullscreen";
        public const string KeyHdr = "hdr";

        private IniDocument _doc;

        private CnfSettings() { }

        public static CnfSettings Load(string dataDir)
        {
            CnfSettings s = new CnfSettings();
            try { s._doc = IniDocument.Load(Path.Combine(dataDir, "settings.ini")); }
            catch { s._doc = new IniDocument(); }
            return s;
        }

        private string Normalized(string key, string fallback, params string[] allowed)
        {
            string raw;
            if (_doc.TryGetTopLevel(key, out raw))
            {
                string low = raw.Trim().ToLowerInvariant();
                foreach (string a in allowed)
                {
                    if (low == a) return a;
                }
            }
            return fallback;
        }

        public string FrameRateCap
        {
            get { return Normalized(KeyFrameRateCap, "60", "30", "40", "60", "90", "120"); }
        }

        public string FrameGeneration
        {
            get { return Normalized(KeyFrameGeneration, "off", "off", "2x", "3x", "4x"); }
        }

        public string FrameGenerator
        {
            get { return Normalized(KeyFrameGenerator, "auto", "auto", "dlss", "fsr"); }
        }

        public string Reflex
        {
            get { return Normalized(KeyReflex, "off", "on", "off"); }
        }

        public string Overlay
        {
            get { return Normalized(KeyOverlay, "on", "on", "off"); }
        }

        public string Fullscreen
        {
            get { return Normalized(KeyFullscreen, "on", "on", "off"); }
        }

        public string Hdr
        {
            get { return Normalized(KeyHdr, "auto", "auto", "off"); }
        }

        public bool Bool(string key, string fallback)
        {
            return Normalized(key, fallback, "on", "off") == "on";
        }

        /// <summary>Writes only the changed keys, in one atomic operation, keeping the rest of the file intact.</summary>
        public static void SaveChanges(string dataDir, IDictionary<string, string> changes)
        {
            Directory.CreateDirectory(dataDir);
            string path = Path.Combine(dataDir, "settings.ini");
            IniDocument doc = IniDocument.Load(path);
            foreach (KeyValuePair<string, string> kv in changes) doc.SetTopLevel(kv.Key, kv.Value);
            doc.Save(path);
        }
    }

    internal sealed class LogFileInfo
    {
        public string Path;
        public string FileName;
        public string Directory;
        public long Size;
        public DateTime Modified;
    }

    internal static class LogDiscovery
    {
        public static List<LogFileInfo> Find(CnfInstallation cnf, string dataDir)
        {
            List<LogFileInfo> list = new List<LogFileInfo>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<string> dirs = new List<string>();
            if (cnf != null) dirs.Add(cnf.LogsDir);
            dirs.Add(Path.Combine(dataDir, "logs"));
            foreach (string dir in dirs)
            {
                if (!Directory.Exists(dir) || !seen.Add(dir)) continue;
                try
                {
                    foreach (string file in Directory.GetFiles(dir, "cnf-*.log"))
                    {
                        try
                        {
                            FileInfo fi = new FileInfo(file);
                            LogFileInfo info = new LogFileInfo();
                            info.Path = fi.FullName;
                            info.FileName = fi.Name;
                            info.Directory = fi.DirectoryName;
                            info.Size = fi.Length;
                            info.Modified = fi.LastWriteTime;
                            list.Add(info);
                        }
                        catch { }
                    }
                }
                catch { }
            }
            list.Sort(delegate(LogFileInfo a, LogFileInfo b)
            {
                int c = b.Modified.CompareTo(a.Modified);
                return c != 0 ? c : string.Compare(b.FileName, a.FileName, StringComparison.OrdinalIgnoreCase);
            });
            return list;
        }

        public static string[] ReadRecordsTail(string path, int maxLines)
        {
            List<string> records = new List<string>();
            List<string> fallback = new List<string>();
            try
            {
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    const int cap = 128 * 1024;
                    long take = Math.Min(fs.Length, cap);
                    fs.Seek(-take, SeekOrigin.End);
                    byte[] buf = new byte[take];
                    int read = 0;
                    while (read < buf.Length)
                    {
                        int n = fs.Read(buf, read, buf.Length - read);
                        if (n <= 0) break;
                        read += n;
                    }
                    string text = Encoding.UTF8.GetString(buf, 0, read);
                    string[] all = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
                    int start = 0;
                    if (fs.Length > take) start = 1; // first line is probably cut in half
                    Regex record = new Regex(@"^\s*\d+(?:\.\d+)?\s+(INFO|WARN|WARNING|ERROR|DEBUG|TRACE|FATAL)\b");
                    for (int i = start; i < all.Length; i++)
                    {
                        string line = all[i].TrimEnd();
                        if (line.Trim().Length == 0) continue;
                        fallback.Add(line);
                        if (fallback.Count > maxLines * 3) fallback.RemoveAt(0);
                        if (record.IsMatch(line))
                        {
                            records.Add(line);
                            if (records.Count > maxLines) records.RemoveAt(0);
                        }
                    }
                }
            }
            catch { }
            if (records.Count > 0) return records.ToArray();
            if (fallback.Count > maxLines) fallback.RemoveRange(0, fallback.Count - maxLines);
            return fallback.ToArray();
        }
    }

    internal static class CommandLine
    {
        /// <summary>Quotes one argument the way CommandLineToArgvW / the MSVC CRT expect.</summary>
        public static string Quote(string arg)
        {
            if (arg == null) return "\"\"";
            if (arg.Length > 0 && arg.IndexOfAny(new char[] { ' ', '\t', '\n', '\v', '"' }) < 0) return arg;
            StringBuilder sb = new StringBuilder();
            sb.Append('"');
            int backslashes = 0;
            foreach (char c in arg)
            {
                if (c == '\\')
                {
                    backslashes++;
                }
                else if (c == '"')
                {
                    sb.Append('\\', backslashes * 2 + 1);
                    sb.Append('"');
                    backslashes = 0;
                }
                else
                {
                    sb.Append('\\', backslashes);
                    backslashes = 0;
                    sb.Append(c);
                }
            }
            sb.Append('\\', backslashes * 2);
            sb.Append('"');
            return sb.ToString();
        }
    }

    internal static class ErrorLog
    {
        public static void Write(AppPaths paths, string context, Exception ex)
        {
            try
            {
                if (paths == null) return;
                Directory.CreateDirectory(paths.HomeDir);
                string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + context + ": " + ex + "\r\n";
                File.AppendAllText(Path.Combine(paths.HomeDir, "launcher.log"), line, new UTF8Encoding(false));
            }
            catch { }
        }
    }
}
