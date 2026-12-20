using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.RegularExpressions;

partial class Program
{
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    static extern void SHChangeNotify(int evt, uint flags, string path, IntPtr unused);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetWindowText(IntPtr h, System.Text.StringBuilder text, int length);

    static string config => Path.Combine(dir, "count.txt");
    static int limit = 5;
    static int ReadCount() => File.Exists(config) && int.TryParse(File.ReadAllText(config), out int n) && n >= 1 && n <= 50 ? n : limit;
    static void Settings()
    {
        ApplicationConfiguration.Initialize();
        using var f = new Form { Text = "Recent Work Folders", ClientSize = new Size(330, 122), StartPosition = FormStartPosition.CenterScreen, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, AutoScaleMode = AutoScaleMode.Dpi };
        var number = new NumericUpDown { Minimum = 1, Maximum = 50, Value = ReadCount(), Left = 229, Top = 20, Width = 80 };
        var save = new Button { Text = "Save", Left = 121, Top = 68, Width = 90, Height = 32 };
        var cancel = new Button { Text = "Cancel", Left = 219, Top = 68, Width = 90, Height = 32, DialogResult = DialogResult.Cancel };
        f.Controls.AddRange(new Control[] { number, new Label { Text = "Folders to show (1–50)", AutoSize = true, Left = 18, Top = 23 }, save, cancel });
        f.AcceptButton = save; f.CancelButton = cancel;
        save.Click += (_, _) => { try { File.WriteAllText(config, number.Value.ToString()); f.Close(); } catch (Exception e) { MessageBox.Show(f, e.Message); } };
        f.ShowDialog();
    }
    static bool Allowed(string p) => !string.IsNullOrWhiteSpace(p) && p.Length > 2 && p[1] == ':' && Path.IsPathFullyQualified(p)
        && !p.StartsWith(dir, StringComparison.OrdinalIgnoreCase)
        && !skip.Any(x => p.Contains(x, StringComparison.OrdinalIgnoreCase));
    static bool TitleMatch(string file, string title)
    {
        var n = Path.GetFileName(file);
        return !string.IsNullOrEmpty(title) && Regex.IsMatch(title, @"(?<![\w.])" + Regex.Escape(n) + @"(?![\w.])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }
    static string Label(int i, string p)
    {
        string name = Path.GetFileName(p.TrimEnd('\\'));
        if (name.Length == 0) name = p[0] + " drive";
        string parent = Path.GetDirectoryName(p.TrimEnd('\\'));
        string label = parent == null ? "" : Path.GetFileName(parent);
        if (parent != null && label.Length == 0) label = parent[..2].Replace(":", " drive");
        string suffix = label.Length > 0 ? " (" + Short(label, 32) + ")" : "";
        return i + " - " + Short(name, 72) + suffix + ".lnk";
    }
    static string ManagedTarget(string file)
    {
        var m = Regex.Match(Path.GetFileName(file), @"^(\d+) - .+\.lnk$", RegexOptions.IgnoreCase);
        if (!m.Success || !int.TryParse(m.Groups[1].Value, out int i)) return null;
        dynamic l = shell.CreateShortcut(file);
        string p = l.TargetPath;
        if (string.IsNullOrEmpty(p) || !ci.Equals(p, l.Description) || !string.IsNullOrEmpty(l.Arguments)) return null;
        var name = Path.GetFileName(p.TrimEnd('\\'));
        return ci.Equals(Path.GetFileName(file), Label(i, p)) || ci.Equals(Path.GetFileName(file), i + " - " + Short(name, 80) + ".lnk") ? p : null;
    }
    static void Publish(bool refresh = false)
    {
        Directory.CreateDirectory(hub);
        var desired = folders.Take(limit).Select((p, i) => (file: Path.Combine(hub, Label(i + 1, p)), p)).ToDictionary(x => x.file, x => x.p, ci);
        var existing = new Dictionary<string, string>(ci);
        foreach (var file in Directory.GetFiles(hub, "*.lnk"))
        {
            try { string target = ManagedTarget(file); if (target != null) existing[file] = target; } catch (Exception e) { Log(e); }
        }
        // Stage new links outside the visible folder. Never overwrite an unrelated link.
        foreach (var (file, target) in desired)
        {
            bool known = existing.TryGetValue(file, out string prior);
            if (ci.Equals(prior, target)) continue;
            if (!known && File.Exists(file)) { Log(new IOException("Unmanaged shortcut at " + file)); continue; }
            string tmp = Path.Combine(dir, "slot-" + Guid.NewGuid() + ".lnk");
            try
            {
                dynamic l = shell.CreateShortcut(tmp);
                l.TargetPath = target; l.Description = target; l.Save();
                File.Move(tmp, file, known);
                refresh = true;
            }
            finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }
        foreach (var file in existing.Keys.Where(f => !desired.ContainsKey(f)))
        {
            File.Delete(file); refresh = true;
        }
        string json = JsonSerializer.Serialize(folders);
        if (!File.Exists(state) || File.ReadAllText(state) != json)
        {
            File.WriteAllText(state + ".tmp", json); File.Move(state + ".tmp", state, true);
        }
        if (refresh) SHChangeNotify(0x1000, 0x2005, hub, IntPtr.Zero);
    }
    static void Fill(string recent)
    {
        if (folders.Count >= limit) return;
        foreach (var link in new DirectoryInfo(recent).GetFiles("*.lnk").OrderByDescending(f => f.LastWriteTimeUtc).Take(300))
        {
            var p = Recent(link.FullName, TimeSpan.FromSeconds(10));
            if (p != null && !folders.Contains(p, ci)) folders.Add(p);
            if (folders.Count >= limit) break;
        }
    }
}
