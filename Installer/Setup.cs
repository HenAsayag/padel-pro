// Installer and uninstaller of Padel Pro. One source, two programs (UNINSTALL is defined for the second). Uses only what Windows brings along.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Padel Pro")]
[assembly: AssemblyProduct("Padel Pro")]
[assembly: AssemblyVersion(App.Version + ".0")]
[assembly: AssemblyFileVersion(App.Version + ".0")]

static class App
{
    public const string Version = "1.3.0", Name = "Padel Pro", Exe = "Padel.exe", List = "installed-files.txt", Remover = "Uninstall.exe";
    const string Key = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\PadelPro", Saves = @"Software\Padel\Padel Pro";
    public static string DefaultFolder { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", Name); } }
    static string Desktop { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Name + ".lnk"); } }
    static string StartMenu { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Name + ".lnk"); } }

    [STAThread]
    static int Main(string[] args)
    {
        bool silent = Array.Exists(args, a => a.Equals("/S", StringComparison.OrdinalIgnoreCase)); string folder = null; foreach (var a in args) if (a.StartsWith("/D=", StringComparison.OrdinalIgnoreCase)) folder = a.Substring(3).Trim('"');
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
#if UNINSTALL
        string here = folder ?? Path.GetDirectoryName(Application.ExecutablePath);
        if (folder == null)
        {   // a program cannot delete itself: go on from a copy in the temporary folder
            string copy = Path.Combine(Path.GetTempPath(), "PadelPro-uninstall-" + Guid.NewGuid().ToString("N") + ".exe"); File.Copy(Application.ExecutablePath, copy); Process.Start(new ProcessStartInfo(copy, (silent ? "/S " : "") + "\"/D=" + here.TrimEnd('\\') + "\"") { UseShellExecute = false }); return 0;
        }
        if (!File.Exists(Path.Combine(here, List))) { if (!silent) MessageBox.Show("The game was not found in this folder.", Name, MessageBoxButtons.OK, MessageBoxIcon.Information, MessageBoxDefaultButton.Button1); return 2; }
        if (silent) { try { Remove(here, false, null); return 0; } catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; } }
#else
        if (silent) { try { Install(folder ?? DefaultFolder, Array.IndexOf(args, "/NOSHORTCUTS") < 0, null); return 0; } catch (Exception e) { File.WriteAllText(Path.Combine(Path.GetTempPath(), "PadelPro-setup-error.txt"), e.ToString()); return 1; } }
        string here = Existing() ?? DefaultFolder;
#endif
        var w = new Window(here); Application.Run(w); return w.Done ? 0 : 3;
    }

    /// <summary>Folder of a copy that is already installed, or null.</summary>
    public static string Existing() { using (var k = Registry.CurrentUser.OpenSubKey(Key)) { var s = k == null ? null : k.GetValue("InstallLocation") as string; return s != null && File.Exists(Path.Combine(s, List)) ? s : null; } }
    public static bool Running(string folder)
    {
        foreach (var p in Process.GetProcessesByName("Padel")) try { if (p.MainModule.FileName.StartsWith(folder.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)) return true; } catch { } return false;
    }
    static Stream Part(string n) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(n); }
    public static Image Picture(string n) { var s = Part(n); return s == null ? null : Image.FromStream(s); }

    /// <summary>Unpacked size in bytes.</summary>
    public static long Size() { using (var z = new ZipArchive(Part("game.zip"), ZipArchiveMode.Read)) { long n = 0; foreach (var e in z.Entries) n += e.Length; return n; } }

    public static void Install(string folder, bool shortcuts, Action<double, string> tell)
    {
        folder = Path.GetFullPath(folder); if (Running(folder)) throw new IOException("The game is open. Close it and try again."); long total = Size();
        var drive = new DriveInfo(Path.GetPathRoot(folder)); if (drive.AvailableFreeSpace < total + 200L * 1048576) throw new IOException("Not enough space on drive " + drive.Name + ". You need " + (total / 1048576 + 200) + " MB free.");
        Directory.CreateDirectory(folder); string root = folder.TrimEnd('\\') + "\\"; var old = new List<string>(); if (File.Exists(root + List)) old.AddRange(File.ReadAllLines(root + List)); var files = new List<string>(); long done = 0; var buffer = new byte[1 << 20];
        // written first, so that an interrupted installation can also be removed
        using (var z = new ZipArchive(Part("game.zip"), ZipArchiveMode.Read))
        {
            foreach (var e in z.Entries) if (!e.FullName.EndsWith("/")) files.Add(e.FullName.Replace('/', '\\')); files.Add(Remover); File.WriteAllLines(root + List, files);
            foreach (var e in z.Entries)
            {
                if (e.FullName.EndsWith("/")) continue; string to = Path.GetFullPath(root + e.FullName); if (!to.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new IOException("The setup file is damaged."); Directory.CreateDirectory(Path.GetDirectoryName(to));
                using (var a = e.Open()) using (var b = new FileStream(to, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16)) { int n; while ((n = a.Read(buffer, 0, buffer.Length)) > 0) { b.Write(buffer, 0, n); done += n; if (tell != null) tell(done / (double)total, e.Name); } }
                if (new FileInfo(to).Length != e.Length) throw new IOException("The file " + e.Name + " was not written completely.");
            }
        }
        using (var a = Part("remover")) using (var b = File.Create(root + Remover)) a.CopyTo(b);
        var keep = new HashSet<string>(files, StringComparer.OrdinalIgnoreCase); foreach (var f in old) if (!keep.Contains(f)) Drop(root, f);
        if (shortcuts) { Link(Desktop, root + Exe, folder); }
        Link(StartMenu, root + Exe, folder);
        using (var k = Registry.CurrentUser.CreateSubKey(Key))
        {
            k.SetValue("DisplayName", Name); k.SetValue("DisplayVersion", Version); k.SetValue("Publisher", "Padel"); k.SetValue("DisplayIcon", root + Exe); k.SetValue("InstallLocation", folder); k.SetValue("UninstallString", "\"" + root + Remover + "\""); k.SetValue("QuietUninstallString", "\"" + root + Remover + "\" /S"); k.SetValue("EstimatedSize", (int)(total / 1024), RegistryValueKind.DWord); k.SetValue("NoModify", 1, RegistryValueKind.DWord); k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }
    }

    static void Link(string path, string target, string folder)
    {
        var t = Type.GetTypeFromProgID("WScript.Shell"); var sh = Activator.CreateInstance(t); var l = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { path }); var lt = l.GetType();
        lt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, l, new object[] { target }); lt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, l, new object[] { folder }); lt.InvokeMember("Description", BindingFlags.SetProperty, null, l, new object[] { "Padel Pro" }); lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, l, null);
    }

    /// <summary>Deletes one file of our own list and the folders that become empty. Nothing else in the folder is touched.</summary>
    static void Drop(string root, string f)
    {
        string p = Path.GetFullPath(root + f); if (!p.StartsWith(root, StringComparison.OrdinalIgnoreCase)) return; if (File.Exists(p)) { File.SetAttributes(p, FileAttributes.Normal); File.Delete(p); }
        for (var d = Path.GetDirectoryName(p); d.Length > root.Length && Directory.Exists(d) && Directory.GetFileSystemEntries(d).Length == 0; d = Path.GetDirectoryName(d)) Directory.Delete(d);
    }
    public static void Remove(string folder, bool saves, Action<double, string> tell)
    {
        folder = Path.GetFullPath(folder); if (Running(folder)) throw new IOException("The game is open. Close it and try again."); string root = folder.TrimEnd('\\') + "\\"; var files = File.ReadAllLines(root + List); Thread.Sleep(400);
        for (int i = 0; i < files.Length; i++) { if (files[i].Trim().Length > 0) Drop(root, files[i]); if (tell != null) tell((i + 1.0) / files.Length, Path.GetFileName(files[i])); }
        File.Delete(root + List); foreach (var s in new[] { Desktop, StartMenu }) if (File.Exists(s)) File.Delete(s); if (Directory.GetFileSystemEntries(folder).Length == 0) Directory.Delete(folder);
        Registry.CurrentUser.DeleteSubKeyTree(Key, false); if (saves) Registry.CurrentUser.DeleteSubKeyTree(Saves, false);
    }
}

class Window : Form
{
    static readonly Color Ink = Color.FromArgb(9, 14, 25), Panel_ = Color.FromArgb(24, 34, 52), Lime = Color.FromArgb(214, 242, 46), Soft = Color.FromArgb(178, 196, 219);
    public bool Done; bool busy; readonly Label title, text; readonly TextBox path; readonly Button browse, go, quit; readonly CheckBox tick; readonly Bar bar; string folder;

    public Window(string at)
    {
        folder = at; AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi; ClientSize = new Size(860, 500); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; BackColor = Ink; ForeColor = Color.White; Font = new Font("Segoe UI", 11); Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        var pic = new PictureBox { Bounds = new Rectangle(0, 0, 360, 500), SizeMode = PictureBoxSizeMode.Zoom, Image = App.Picture("side.jpg"), BackColor = Panel_ }; Controls.Add(pic);
        title = Say("", 24, FontStyle.Bold, Color.White, 44, 52); text = Say("", 11, FontStyle.Regular, Soft, 104, 92); path = new TextBox { Bounds = new Rectangle(404, 232, 316, 30), BackColor = Panel_, ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Text = at, AccessibleName = "Installation folder" }; Controls.Add(path);
        browse = Push("Change", 730, 231, 86, 31, Panel_, Color.White); browse.Click += (s, e) => { using (var d = new FolderBrowserDialog { Description = "Where should the game be installed?" }) if (d.ShowDialog(this) == DialogResult.OK) path.Text = d.SelectedPath.TrimEnd('\\').EndsWith(App.Name, StringComparison.OrdinalIgnoreCase) ? d.SelectedPath : Path.Combine(d.SelectedPath, App.Name); };
        tick = new CheckBox { Bounds = new Rectangle(404, 276, 412, 32), ForeColor = Color.White, FlatStyle = FlatStyle.Flat }; Controls.Add(tick);
        bar = new Bar { Bounds = new Rectangle(404, 330, 412, 10), Visible = false }; Controls.Add(bar);
        go = Push("", 610, 412, 206, 48, Lime, Ink); go.Font = new Font("Segoe UI", 13, FontStyle.Bold); quit = Push("Cancel", 484, 412, 112, 48, Panel_, Color.White); quit.Click += (s, e) => Close(); AcceptButton = go; CancelButton = quit; FormClosing += (s, e) => { if (busy) e.Cancel = true; };
#if UNINSTALL
        Text = "Remove Padel Pro"; title.Text = "Remove the game"; text.Text = "The game will be removed from this folder. Other files in it will not be deleted."; path.ReadOnly = true; browse.Visible = false; path.Bounds = new Rectangle(404, 232, 412, 30); tick.Text = "Also delete names, settings and records"; go.Text = "Remove"; go.Click += (s, e) => Work("Removing…", tell => App.Remove(folder, saves, tell), "The game was removed", "Thank you for playing.");
#else
        bool again = App.Existing() != null; Text = "Install Padel Pro"; title.Text = again ? "Update Padel Pro" : "Install Padel Pro"; text.Text = (again ? "The game is already installed. Setup will update it and keep your records and settings." : "A doubles padel game: quick match, tournament, practice and three venues.") + "\nVersion " + App.Version + ", about " + App.Size() / 1048576 + " MB. No administrator rights needed."; tick.Text = "Desktop shortcut"; tick.Checked = true; go.Text = again ? "Update" : "Install"; go.Click += (s, e) => { if (Done) { Process.Start(new ProcessStartInfo(Path.Combine(folder, App.Exe)) { WorkingDirectory = folder }); Close(); } else Work("Installing…", tell => App.Install(folder, saves, tell), "The game is installed", "You can start playing. There is also a shortcut in the Start menu."); };
#endif
    }
    bool saves;
    Label Say(string s, float size, FontStyle f, Color c, int y, int h) { var l = new Label { Text = s, Font = new Font("Segoe UI", size, f), ForeColor = c, Bounds = new Rectangle(394, y, 426, h), UseMnemonic = false }; Controls.Add(l); return l; }
    Button Push(string s, int x, int y, int w, int h, Color back, Color ink) { var b = new Button { Text = s, Bounds = new Rectangle(x, y, w, h), BackColor = back, ForeColor = ink, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, UseVisualStyleBackColor = false }; b.FlatAppearance.BorderSize = 0; Controls.Add(b); return b; }

    void Work(string head, Action<Action<double, string>> job, string end, string after)
    {
        if (busy) return; if (Done) { Close(); return; } try { folder = Path.GetFullPath(path.Text.Trim()); } catch { MessageBox.Show(this, "The path is not valid.", App.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button1); return; }
        busy = true; saves = tick.Checked; string t0 = title.Text, x0 = text.Text, g0 = go.Text; title.Text = head; go.Enabled = quit.Enabled = browse.Enabled = path.Enabled = tick.Enabled = false; bar.Visible = true; bar.Value = 0; int last = -1;
        var th = new Thread(() =>
        {
            Exception bad = null; try { job((v, n) => { int k = (int)(v * 400); if (k == last) return; last = k; BeginInvoke((Action)(() => { bar.Value = v; text.Text = (int)(v * 100) + "%"; })); }); } catch (Exception e) { bad = e; }
            BeginInvoke((Action)(() =>
            {
                busy = false; quit.Enabled = go.Enabled = true;
                if (bad != null) { title.Text = t0; text.Text = x0; go.Text = g0; bar.Visible = false; browse.Enabled = path.Enabled = tick.Enabled = true; MessageBox.Show(this, bad is UnauthorizedAccessException ? "No permission to write to this folder. Choose another folder." : bad.Message, App.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button1); return; }
                Done = true; bar.Value = 1; title.Text = end; text.Text = after; path.Visible = browse.Visible = tick.Visible = false;
#if UNINSTALL
                go.Text = "Finish"; quit.Visible = false;
#else
                go.Text = "Play now"; quit.Text = "Close";
#endif
            }));
        }) { IsBackground = true }; th.Start();
    }

    class Bar : Control
    {
        double v; public double Value { set { v = Math.Max(0, Math.Min(1, value)); Invalidate(); } } public Bar() { DoubleBuffered = true; }
        protected override void OnPaint(PaintEventArgs e) { e.Graphics.Clear(Panel_); int w = (int)(Width * v); using (var b = new SolidBrush(Lime)) e.Graphics.FillRectangle(b, Width - w, 0, w, Height); }
    }
}
