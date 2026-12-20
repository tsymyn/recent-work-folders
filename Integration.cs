using System.Text;
using System.Runtime.InteropServices;

partial class Program
{
    // Keep test installs and other copies from stopping the installed helper.
    static string StopName => @"Local\WorkFoldersStop-" + Convert.ToHexString(
        System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(dir.ToUpperInvariant())));

    static void RequestStop()
    {
        if (!EventWaitHandle.TryOpenExisting(StopName, out var stop)) return;
        using (stop)
        {
            stop.Set();
            for (int i = 0; i < 100 && Mutex.TryOpenExisting(@"Local\EricksonWorkFoldersV1", out var m); i++)
            {
                m.Dispose();
                Thread.Sleep(50);
            }
        }
    }

    static void EnsureDefaults()
    {
        string path = Path.Combine(dir, "roots.txt");
        if (File.Exists(path)) return;
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var roots = new List<string> { home };
        var cloud = Environment.GetEnvironmentVariable("OneDrive");
        if (!string.IsNullOrWhiteSpace(cloud) && !cloud.StartsWith(home + "\\", StringComparison.OrdinalIgnoreCase))
            roots.Add(cloud);
        File.WriteAllLines(path, roots);
    }

    static void ConfigureShell(bool install)
    {
        if (install)
        {
            EnsureDefaults();
            Directory.CreateDirectory(hub);
            string ini = Path.Combine(hub, "desktop.ini");
            if (!File.Exists(ini) || File.ReadAllText(ini).Contains("WorkClock.ico", StringComparison.OrdinalIgnoreCase))
            {
                File.WriteAllText(ini, "[.ShellClassInfo]\r\nIconResource=" + Path.Combine(dir, "WorkClock.ico") + ",0\r\n", Encoding.Unicode);
                File.SetAttributes(ini, FileAttributes.Hidden | FileAttributes.System);
                File.SetAttributes(hub, File.GetAttributes(hub) | FileAttributes.ReadOnly);
                SHChangeNotify(0x2000, 0x2005, hub, IntPtr.Zero);
            }
        }
        if (!Directory.Exists(hub)) return;
        dynamic explorer = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
        dynamic quick = explorer.NameSpace("shell:::{3936E9E4-D92C-4EEE-A85A-BC16D5EA0819}");
        if (quick != null)
        {
            foreach (dynamic entry in quick.Items())
            {
                if (!ci.Equals((string)entry.Path, hub)) continue;
                if (!install) entry.InvokeVerb("unpinfromhome");
                return;
            }
        }
        if (!install) return;
        dynamic item = explorer.NameSpace(hub).Self;
        foreach (dynamic verb in item.Verbs())
        {
            if (!ci.Equals(((string)verb.Name).Replace("&", ""), "Pin to Quick access")) continue;
            verb.DoIt();
            break;
        }
    }
}
