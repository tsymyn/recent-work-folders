using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Collections.Concurrent;
using System.Text.Json;

partial class Program
{
    [DllImport("user32")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out int pid);
    [DllImport("kernel32")] static extern bool GetProcessIoCounters(IntPtr h, [Out] ulong[] io);
    static string dir = AppContext.BaseDirectory, hub = Path.Combine(dir, "Recent Work Folders"), state = Path.Combine(dir, "folders.json");
    static dynamic shell;
    static List<string> folders = new();
    static readonly StringComparer ci = StringComparer.OrdinalIgnoreCase;
    static HashSet<string> apps;
    static readonly ConcurrentQueue<(string path, bool recent, long time)> queue = new();
    static List<FileSystemWatcher> watchers = new();
    static readonly string[] skip = @"\Codex\|\ChatGPT\|\target\|\build\|\dist\|\fingerprint\|\.fingerprint\|\.cargo\|\.rustup\|\.cache\|\.next\|\out\|\.idea\|\.vscode\|\.gradle\|\packages\|\vendor\|\AppData\|\node_modules\|\.git\|\obj\|\bin\|\Cache\|\Temp\|\Auto-Save\|\Adobe Premiere Pro Auto-Save\|\Recovery\|\.vs\|\__pycache__\|\$Recycle.Bin\|\System Volume Information\|\.venv\|\Windows\|\Program Files\|\ProgramData\|\.codex\".Split('|');
    static bool Candidate(string p)
    {
        string n = Path.GetFileName(p);
        return Allowed(p)
            && !n.StartsWith('~') && !n.StartsWith('.') && !n.StartsWith("desktop.ini", StringComparison.OrdinalIgnoreCase)

            && !".tmp .lnk .log .db .sqlite .lock .lck .bak .crdownload .part .partial .ini .dll .exe .cache .dat .journal .dmp .idlk .pek .cfa .xmp .pdb .etl .sys".Split().Contains(Path.GetExtension(n), ci);
    }
    static readonly HashSet<string> formats = new(".psd .psb .ai .indd .idml .pdf .eps .svg .png .jpeg .jpg .webp .avif .heic .tif .tiff .bmp .gif .dng .raw .cr2 .cr3 .nef .arw .pcraft .vcraft .lcraft .pdfcraft .photocraft .presscanvas .afphoto .afdesign .afpub .doc .docx .docm .xls .xlsx .xlsm .ppt .pptx .pptm .pub .rtf .csv .txt .md .odt .ods .odp .aep .aepx .prproj .mogrt .aepx .indb .mp4 .m4v .mov .avi .mkv .webm .wav .mp3 .flac .aac .m4a .aif .aiff .sesx .drp .blend .stl .3mf .step .obj .fbx .gltf .glb .zip .7z .rar .html .css .js .ts .cs .py .json .xml .yaml .yml .php .sql .ps1 .sc .heif .tga .webp .raw .aac .mxf .eps .rar .7z".Split(), ci);
    static bool Document(string path) => formats.Contains(Path.GetExtension(path));
    static void Log(Exception e) { try { File.WriteAllText(Path.Combine(dir, "last-error.txt"), DateTime.Now + " " + e); } catch { } }
    static void Promote(string p)
    {
        folders.RemoveAll(x => ci.Equals(x, p)); folders.Insert(0, p);
        folders = folders.Take(50).ToList();
    }
    static string Short(string s, int limit)
    {
        if (s.Length <= limit) return s;
        int end = limit - 1;
        if (char.IsHighSurrogate(s[end - 1])) end--;
        return s[..end].TrimEnd() + "…";
    }
    static string Recent(string link, TimeSpan tolerance)
    {
        try
        {
            if (!File.Exists(link)) return null;
            string p = shell.CreateShortcut(link).TargetPath;
            if (!Candidate(p) || !Document(p) || !File.Exists(p)) return null;
            var f = new FileInfo(p);
            var t = File.GetLastWriteTimeUtc(link);
            if ((f.LastWriteTimeUtc - t).Duration() > tolerance) return null;
            return Path.GetDirectoryName(p);
        }
        catch { return null; }
    }
    static void Watch(string root, bool recent)
    {
        var w = new FileSystemWatcher(root, recent ? "*.lnk" : "*") { IncludeSubdirectories = !recent, NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size, InternalBufferSize = 65536 };
        void Push(string p) { if ((recent || Candidate(p)) && queue.Count < 4096) queue.Enqueue((p, recent, Environment.TickCount64)); }
        w.Created += (_, e) => Push(e.FullPath); w.Changed += (_, e) => Push(e.FullPath); w.Renamed += (_, e) => Push(e.FullPath);
        w.Error += (_, e) => Log(e.GetException()); w.EnableRaisingEvents = true; watchers.Add(w);
    }
    static int lastPid; static ulong writes; static long lastWrite = -10000;
    static string Active()
    {
        var hwnd = GetForegroundWindow(); GetWindowThreadProcessId(hwnd, out int id);
        try
        {
            using var p = Process.GetProcessById(id);
            if (ci.Equals(p.ProcessName, "explorer") || !apps.Contains(p.ProcessName)) { lastPid = 0; return null; }
            var io = new ulong[6]; if (!GetProcessIoCounters(p.Handle, io)) return null;
            if (id != lastPid) lastWrite = -10000;
            else if (io[1] > writes) lastWrite = Environment.TickCount64;
            lastPid = id; writes = io[1];
            if (Environment.TickCount64 - lastWrite >= 1250) return null;
            var text = new System.Text.StringBuilder(1024);
            GetWindowText(hwnd, text, text.Capacity); return text.ToString();
        }
        catch { return null; }
    }
    [STAThread]
    static void Main(string[] args)
    {
        try
        {
            if (args.Length == 1 && args[0] == "--setup") { ConfigureShell(true); return; }
            if (args.Length == 1 && args[0] == "--remove-pin") { ConfigureShell(false); return; }
            if (args.Length == 1 && args[0] == "--stop") { RequestStop(); return; }
            if (args.Length == 1 && args[0] == "settings") { Settings(); return; }
            if (args.Length == 2 && args[0] == "new") { NamedFolder.Show(Path.GetFullPath(args[1])); return; }
            if (args.Length == 2 && args[0] == "verify-create") { NamedFolder.Create(args[1], "Named folder test"); return; }
            using var mutex = new Mutex(true, @"Local\EricksonWorkFoldersV1" + (args.Contains("test") ? "Test" : ""), out bool first);
            if (!first) return;
            shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            var recent = Environment.GetFolderPath(Environment.SpecialFolder.Recent);
            if (args.Contains("test"))
            {
                SelfTest(); return;
            }
            using var stop = new EventWaitHandle(false, EventResetMode.ManualReset, StopName);
            EnsureDefaults();
            apps = new HashSet<string>(File.ReadAllLines(Path.Combine(dir, "apps.txt")), ci);
            if (!File.Exists(config)) File.WriteAllText(config, "5");
            limit = ReadCount();
            if (File.Exists(state))
            {
                try { folders = (JsonSerializer.Deserialize<List<string>>(File.ReadAllText(state)) ?? new()).Where(p => Allowed(p + "\\") && Directory.Exists(p)).Distinct(ci).Take(50).ToList(); }
                catch (JsonException ex) { Log(ex); }
            }
            Fill(recent);
            try { Publish(true); } catch (Exception e) { Log(e); }
            Watch(recent, true);
            foreach (string root in File.ReadAllLines(Path.Combine(dir, "roots.txt"))) try { Watch(root, false); } catch (Exception e) { Log(e); }
            var pending = new Dictionary<string, long>(ci);
            long dirty = 0, nextCheck = 0, nextConfig = 0;
            while (true)
            {
                if (stop.WaitOne(300)) break;
                long now = Environment.TickCount64;
                string title = Active();
                if (now >= nextConfig)
                {
                    nextConfig = now + 1500;
                    try { int n = ReadCount(); if (n != limit) { limit = n; dirty = now; Fill(recent); } } catch (Exception e) { Log(e); }
                }
                while (queue.TryDequeue(out var entry))
                {
                    if (entry.recent || (title != null && Document(entry.path) && TitleMatch(entry.path, title))) pending[entry.path] = entry.time;
                }
                foreach (var pair in pending.Where(x => now - x.Value > 550).OrderBy(x => x.Value).ToArray())
                {
                    pending.Remove(pair.Key);
                    try
                    {
                        string p = pair.Key;
                        string folder = p.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) ? Recent(p, TimeSpan.FromSeconds(10)) :
                            File.Exists(p) && (DateTime.UtcNow - File.GetLastWriteTimeUtc(p)).Duration() < TimeSpan.FromSeconds(10) ? Path.GetDirectoryName(p) : null;
                        if (folder != null && !ci.Equals(folder, folders.FirstOrDefault())) { Promote(folder); dirty = now; }
                    }
                    catch (Exception e) { Log(e); }
                }
                if (now >= nextCheck || (dirty != 0 && now - dirty > 500))
                {
                    try { Publish(); dirty = 0; nextCheck = now + 60000; }
                    catch (Exception e) { Log(e); dirty = 0; nextCheck = now + 5000; }
                }
            }
        }
        catch (Exception e) { Log(e); Environment.ExitCode = 1; }
    }
}





