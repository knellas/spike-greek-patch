using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("SPIKE Greek Installer")]
[assembly: System.Reflection.AssemblyDescription("Unofficial Greek language patch for LEGO Education SPIKE 3.6.1.22676")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]

namespace SpikeGreek {
    public sealed class Installer : Form {
        readonly TextBox folder = new TextBox();
        readonly Button browse = new Button();
        readonly Button install = new Button();
        readonly Button restore = new Button();
        readonly Label status = new Label();
        readonly ProgressBar bar = new ProgressBar();
        bool busy;

        public Installer() {
            Text = "SPIKE · Ελληνικά";
            Font = new Font("Segoe UI", 10);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(640, 430);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.White;
            var title = new Label { Text = "Ελληνικά στο LEGO® Education SPIKE™", Font = new Font("Segoe UI", 17, FontStyle.Bold), Location = new Point(24, 22), Size = new Size(590, 40) };
            var note = new Label { Text = "Ανεπίσημη μετάφραση για Windows · Έκδοση 3.6.1.22676\n\nΜεταφράζει το περιβάλλον και τα blocks. Τα μαθήματα παραμένουν στα αγγλικά.\nΤα ελληνικά αντικαθιστούν την επιλογή ρωσικών.\n\nΑποθηκεύστε τα έργα σας και κλείστε το SPIKE πριν συνεχίσετε.\nΔιατηρείται αντίγραφο ασφαλείας για επαναφορά. Απαιτούνται περίπου 3 GB ελεύθερα.", Location = new Point(26, 74), Size = new Size(586, 152) };
            var label = new Label { Text = "Φάκελος εγκατάστασης SPIKE", Location = new Point(26, 232), Size = new Size(500, 24) };
            folder.SetBounds(26, 260, 468, 28);
            folder.Text = FindInstallation();
            browse.Text = "Επιλογή…"; browse.SetBounds(506, 258, 108, 32);
            browse.Click += delegate {
                using (var dialog = new FolderBrowserDialog { Description = "Επιλέξτε τον φάκελο που περιέχει το LEGO Education SPIKE.dll", SelectedPath = folder.Text, ShowNewFolderButton = false })
                    if (dialog.ShowDialog(this) == DialogResult.OK) folder.Text = dialog.SelectedPath;
            };
            install.Text = "Εγκατάσταση ελληνικών"; install.SetBounds(26, 310, 270, 42);
            install.BackColor = Color.FromArgb(245, 204, 45); install.FlatStyle = FlatStyle.Flat;
            restore.Text = "Επαναφορά αρχικής έκδοσης"; restore.SetBounds(310, 310, 304, 42);
            install.Click += delegate { Start(false); };
            restore.Click += delegate { Start(true); };
            status.Text = "Έτοιμο. Θα ελεγχθεί η συμβατότητα πριν από οποιαδήποτε αλλαγή.";
            status.SetBounds(26, 368, 588, 28);
            bar.SetBounds(26, 402, 588, 8); bar.Visible = false;
            Controls.AddRange(new Control[] {title, note, label, folder, browse, install, restore, status, bar});
            FormClosing += delegate(object sender, FormClosingEventArgs e) { if (busy) e.Cancel = true; };
        }

        static string FindInstallation() {
            foreach (string root in new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86) }) {
                string path = Path.Combine(root, "SPIKE");
                if (File.Exists(Path.Combine(path, PatchCore.DllName))) return path;
            }
            foreach (RegistryView view in new[] { RegistryView.Registry64, RegistryView.Registry32 }) {
                try {
                    using (var machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
                    using (var uninstall = machine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall")) {
                        if (uninstall == null) continue;
                        foreach (string name in uninstall.GetSubKeyNames())
                            using (var key = uninstall.OpenSubKey(name)) {
                                string display = Convert.ToString(key.GetValue("DisplayName"));
                                string path = Convert.ToString(key.GetValue("InstallLocation"));
                                if (display.IndexOf("SPIKE", StringComparison.OrdinalIgnoreCase) >= 0 && File.Exists(Path.Combine(path, PatchCore.DllName))) return path;
                            }
                    }
                } catch (System.Security.SecurityException) { }
            }
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "SPIKE");
        }

        void Start(bool undo) {
            string path = folder.Text.Trim();
            if (String.IsNullOrWhiteSpace(path)) { MessageBox.Show(this, "Επιλέξτε τον φάκελο του SPIKE."); return; }
            if (MessageBox.Show(this, undo ? "Να επαναφερθεί η αρχική έκδοση από το αντίγραφο ασφαλείας;" : "Να εγκατασταθούν τα ελληνικά;\n\nΒεβαιωθείτε ότι αποθηκεύσατε τα έργα σας και κλείσατε το SPIKE.", Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
            busy = true;
            install.Enabled = restore.Enabled = browse.Enabled = folder.Enabled = false;
            bar.Visible = true; bar.Style = ProgressBarStyle.Marquee;
            var worker = new BackgroundWorker { WorkerReportsProgress = true };
            worker.DoWork += delegate(object sender, DoWorkEventArgs e) { e.Result = PatchCore.Run(path, undo, message => worker.ReportProgress(0, message)); };
            worker.ProgressChanged += delegate(object sender, ProgressChangedEventArgs e) { status.Text = (string)e.UserState; };
            worker.RunWorkerCompleted += delegate(object sender, RunWorkerCompletedEventArgs e) {
                busy = false; install.Enabled = restore.Enabled = browse.Enabled = folder.Enabled = true;
                bar.Visible = false;
                if (e.Error != null) {
                    status.Text = "Δεν ολοκληρώθηκε. Διαβάστε το μήνυμα σφάλματος.";
                    MessageBox.Show(this, e.Error.Message, "SPIKE · Σφάλμα", MessageBoxButtons.OK, MessageBoxIcon.Error);
                } else {
                    status.Text = "Ολοκληρώθηκε.";
                    MessageBox.Show(this, (string)e.Result, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                worker.Dispose();
            };
            worker.RunWorkerAsync();
        }

        [STAThread]
        static void Main() {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Installer());
        }
    }
}
