partial class Program
{
    static void SelfTest()
    {
        dir = Directory.CreateDirectory(Path.Combine(dir, "checks-" + Guid.NewGuid())).FullName;
        hub = Path.Combine(dir, "Recent Work Folders"); state = Path.Combine(dir, "folders.json");
        void Check(bool ok, string msg) { if (!ok) throw new Exception(msg); }
        foreach (string p in new[] { @"C:\Users\a\Documents\Codex\out.jpg", @"C:\work\proj\target\release\build\x\id\fingerprint\a.json", @"C:\work\.fingerprint\x.json", @"C:\work\fingerprint\a.png", @"C:\Users\a\OneDrive\Documents\ChatGPT\Example\Sample\demo.png", @"C:\work\~$x.docx" }) Check(!Candidate(p), p);
        Check(Candidate(@"C:\work\client\poster.pcraft") && TitleMatch(@"C:\work\client\poster.pcraft", "Poster.pcraft — PhotoCraft") && !TitleMatch(@"C:\work\x.png", "index.png — PhotoCraft"), "matching");
        Directory.CreateDirectory(hub);
        void Link(string n, string path, bool owned)
        {
            dynamic s = shell.CreateShortcut(Path.Combine(hub, n + ".lnk")); s.TargetPath = path; if (owned) s.Description = path; s.Save();
        }
        foreach (string n in new[] { "A", "B", "C", "D", "E", "F", "G", "H", "I" })
        {
            string path = Directory.CreateDirectory(Path.Combine(dir, n)).FullName;
            Link((folders.Count % 3 + 1) + " - " + n, path, true); Promote(path);
        }
        Link("1 - Personal", dir, false);
        Promote(Path.Combine(dir, "E")); Publish();
        int Count() => Directory.GetFiles(hub, "*.lnk").Count(f => ManagedTarget(f) != null);
        Check(Count() == 5 && File.Exists(Path.Combine(hub, "1 - Personal.lnk")), "five and preservation");
        Check(folders.Take(5).Select(Path.GetFileName).SequenceEqual(new[] { "E", "I", "H", "G", "F" }), "order");
        foreach (int n in new[] { 1, 3, 5, 12, 2, 5 })
        {
            File.WriteAllText(config, n.ToString()); limit = ReadCount(); Publish(); Publish();
            Check(Count() == Math.Min(n, folders.Count), "resize " + n);
        }
        File.WriteAllText(config, "0"); Check(ReadCount() == 5, "bounds");
        File.Delete(Directory.GetFiles(hub, "2 - *.lnk").Single()); Publish(); Check(Count() == 5, "repair");
        Check(Directory.Exists(Path.Combine(dir, "A")), "target preserved");
        File.WriteAllText(Path.Combine(dir, "passed.txt"), "ok");
    }
}

