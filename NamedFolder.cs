using System.Runtime.InteropServices;
static class NamedFolder
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool CreateDirectoryW(string path, IntPtr security);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    static extern void SHChangeNotify(int evt, uint flags, string path, IntPtr unused);
    internal static void Create(string parent, string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name == "." || name == ".." || name.EndsWith('.') || name.EndsWith(' ') || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
           System.Text.RegularExpressions.Regex.IsMatch(name, @"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(\.|$)", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
            throw new IOException("Enter a valid folder name.");
        string path = Path.Combine(parent, name);
        if (!CreateDirectoryW(path, IntPtr.Zero)) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        SHChangeNotify(8, 0x2005, path, IntPtr.Zero);
    }
    internal static void Show(string parent)
    {
        ApplicationConfiguration.Initialize();
        using var form = new Form { Text = "New named folder", ClientSize = new Size(465, 141), StartPosition = FormStartPosition.CenterScreen, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, AutoScaleMode = AutoScaleMode.Dpi };
        var label = new Label { Text = parent, AutoEllipsis = true, UseMnemonic = false, Left = 16, Top = 15, Width = 430, Height = 23 };
        var name = new TextBox { Left = 16, Top = 44, Width = 430, MaxLength = 255, TabIndex = 0 };
        var create = new Button { Text = "Create", Left = 251, Top = 90, Width = 95, Height = 32, TabIndex = 1 };
        var cancel = new Button { Text = "Cancel", Left = 351, Top = 90, Width = 95, Height = 32, DialogResult = DialogResult.Cancel, TabIndex = 2 };
        create.Click += (_, _) => { try { Create(parent, name.Text); form.Close(); } catch (Exception e) { MessageBox.Show(form, e.Message, form.Text); name.Focus(); } };
        form.Controls.AddRange(new Control[] { label, name, create, cancel }); form.AcceptButton = create; form.CancelButton = cancel; form.ShowDialog();
    }
}
