using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Amnesia: A Machine for Pigs — التعريب العربي")]
[assembly: AssemblyDescription("مثبت ومشغل تعريب لعبة Amnesia: A Machine for Pigs بواسطة ABUZAHRA")]
[assembly: AssemblyCompany("ABUZAHRA")]
[assembly: AssemblyProduct("Amnesia: A Machine for Pigs Arabic Launcher")]
[assembly: AssemblyVersion("1.1.0.0")]

namespace AmnesiaArabicLauncher
{
    public class FileEntry
    {
        public string orig_sha256 { get; set; }
        public string patched_sha256 { get; set; }
        public long size { get; set; }
    }

    public class PatchManifest
    {
        public string game { get; set; }
        public string steam_appid { get; set; }
        public string buildid { get; set; }
        public string game_version { get; set; }
        public string language_slot { get; set; }
        public string translator { get; set; }
        public string font { get; set; }
        public string system { get; set; }
        public Dictionary<string, FileEntry> files { get; set; }
    }

    public class DarkButton : Button
    {
        public Color EnabledBg { get; set; }
        public Color EnabledFg { get; set; }
        public Color DisabledBg { get; set; }
        public Color DisabledFg { get; set; }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Color bg = Enabled ? EnabledBg : DisabledBg;
            Color fg = Enabled ? EnabledFg : DisabledFg;
            Color border = Enabled ? FlatAppearance.BorderColor : Color.FromArgb(72, 62, 50);

            using (var br = new SolidBrush(bg))
                g.FillRectangle(br, ClientRectangle);
            using (var pen = new Pen(border, 1))
                g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);

            TextRenderer.DrawText(
                g,
                Text,
                Font,
                ClientRectangle,
                fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
            );
        }
    }

    public class MainForm : Form
    {
        // Dark Victorian Horror / Antique Bronze Palette
        private static readonly Color BgDark = Color.FromArgb(18, 16, 14);
        private static readonly Color CardBg = Color.FromArgb(29, 25, 21);
        private static readonly Color InputBg = Color.FromArgb(14, 12, 10);
        private static readonly Color Bronze = Color.FromArgb(186, 145, 78);
        private static readonly Color BronzeDark = Color.FromArgb(128, 96, 48);
        private static readonly Color Parchment = Color.FromArgb(242, 232, 210);
        private static readonly Color Muted = Color.FromArgb(168, 155, 134);
        private static readonly Color GreenOk = Color.FromArgb(110, 200, 128);
        private static readonly Color AmberWarn = Color.FromArgb(232, 178, 84);
        private static readonly Color RedErr = Color.FromArgb(228, 106, 98);

        private PatchManifest _manifest;
        private TextBox _txtPath;
        private DarkButton _btnBrowse;
        private DarkButton _btnInstall;
        private DarkButton _btnUninstall;
        private DarkButton _btnLaunch;
        private Label _lblState;
        private Label _lblMessage;
        private Panel _progTrack;
        private Panel _progFill;
        private bool _busy = false;

        public MainForm()
        {
            Text = "\u200Fتعريب Amnesia: A Machine for Pigs — ABUZAHRA";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(640, 500);
            BackColor = BgDark;
            ForeColor = Parchment;
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;

            try
            {
                var asm = Assembly.GetExecutingAssembly();
                using (Stream iconStream = asm.GetManifestResourceStream("launcher_icon.ico"))
                {
                    if (iconStream != null) Icon = new Icon(iconStream);
                }
            }
            catch { }

            BuildUI();
            LoadEmbeddedManifest();
            string autoPath = FindGameDir();
            if (!string.IsNullOrEmpty(autoPath))
                _txtPath.Text = autoPath;
            RefreshState();

            Shown += (s, e) =>
            {
                _txtPath.SelectionStart = _txtPath.Text.Length;
                _txtPath.SelectionLength = 0;
                ActiveControl = _btnInstall.Enabled ? (Control)_btnInstall : _btnBrowse;
            };
        }

        private void SetProgress(int pct)
        {
            if (pct < 0) pct = 0;
            if (pct > 100) pct = 100;
            _progFill.Width = (int)(_progTrack.Width * (pct / 100.0));
        }

        private void BuildUI()
        {
            var topBar = new Panel { Dock = DockStyle.Top, Height = 3, BackColor = Bronze };
            Controls.Add(topBar);

            var picLogo = new PictureBox
            {
                Size = new Size(256, 134),
                Location = new Point((ClientSize.Width - 256) / 2, 14),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent
            };
            try
            {
                var asm = Assembly.GetExecutingAssembly();
                using (Stream s = asm.GetManifestResourceStream("launcher_logo.png"))
                {
                    if (s != null) picLogo.Image = Image.FromStream(s);
                }
            }
            catch { }
            Controls.Add(picLogo);

            var lblTitle = new Label
            {
                Text = "\u200Fتعريب لعبة Amnesia: A Machine for Pigs",
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                ForeColor = Parchment,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(20, 152),
                Size = new Size(600, 30)
            };
            Controls.Add(lblTitle);

            var lblAuthor = new Label
            {
                Text = "\u200Fتعريب وإعداد: ABUZAHRA",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = Bronze,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(20, 182),
                Size = new Size(600, 24)
            };
            Controls.Add(lblAuthor);

            var card = new Panel
            {
                Location = new Point(28, 218),
                Size = new Size(584, 158),
                BackColor = CardBg
            };
            card.Paint += (s, e) =>
            {
                using (var pen = new Pen(BronzeDark, 1))
                    e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
            };
            Controls.Add(card);

            var lblDirHint = new Label
            {
                Text = "\u200Fمسار مجلد اللعبة (يحتوي على ملف aamfp.exe):",
                ForeColor = Muted,
                Font = new Font("Segoe UI", 9.2f, FontStyle.Regular),
                Location = new Point(16, 14),
                Size = new Size(552, 22),
                TextAlign = ContentAlignment.MiddleLeft
            };
            card.Controls.Add(lblDirHint);

            _txtPath = new TextBox
            {
                Location = new Point(16, 40),
                Size = new Size(432, 28),
                BackColor = InputBg,
                ForeColor = Parchment,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9.5f),
                RightToLeft = RightToLeft.No
            };
            _txtPath.TextChanged += (s, e) => { if (!_busy) RefreshState(); };
            card.Controls.Add(_txtPath);

            _btnBrowse = new DarkButton
            {
                Text = "استعراض...",
                Location = new Point(458, 39),
                Size = new Size(110, 28),
                EnabledBg = Color.FromArgb(46, 40, 33),
                EnabledFg = Parchment,
                DisabledBg = Color.FromArgb(30, 26, 22),
                DisabledFg = Color.FromArgb(110, 100, 86),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f),
                Cursor = Cursors.Hand
            };
            _btnBrowse.FlatAppearance.BorderColor = BronzeDark;
            _btnBrowse.Click += OnBrowse;
            card.Controls.Add(_btnBrowse);

            _lblState = new Label
            {
                Text = "جارٍ فحص المسار...",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = AmberWarn,
                Location = new Point(16, 80),
                Size = new Size(552, 24),
                TextAlign = ContentAlignment.MiddleLeft
            };
            card.Controls.Add(_lblState);

            // Custom dark-bronze progress bar (no harsh white bar!)
            _progTrack = new Panel
            {
                Location = new Point(16, 111),
                Size = new Size(552, 10),
                BackColor = Color.FromArgb(14, 12, 10)
            };
            _progTrack.Paint += (s, e) =>
            {
                using (var pen = new Pen(Color.FromArgb(72, 58, 36), 1))
                    e.Graphics.DrawRectangle(pen, 0, 0, _progTrack.Width - 1, _progTrack.Height - 1);
            };
            _progFill = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(0, 10),
                BackColor = Bronze
            };
            _progTrack.Controls.Add(_progFill);
            card.Controls.Add(_progTrack);

            _lblMessage = new Label
            {
                Text = "\u200Fنسخة مستقلة (ملف واحد) — ملفات الحفظ داخل Documents\\Amnesia\\Pig لا تُمس أبدًا.",
                ForeColor = Muted,
                Font = new Font("Segoe UI", 8.5f),
                Location = new Point(16, 129),
                Size = new Size(552, 20),
                TextAlign = ContentAlignment.MiddleLeft
            };
            card.Controls.Add(_lblMessage);

            _btnInstall = MakeButton("تثبيت التعريب", new Point(28, 392), new Size(210, 44), Bronze, Color.FromArgb(18, 14, 10), Color.FromArgb(62, 52, 38), Color.FromArgb(128, 114, 92), true);
            _btnInstall.Click += OnInstall;
            Controls.Add(_btnInstall);

            _btnUninstall = MakeButton("إزالة التعريب", new Point(250, 392), new Size(176, 44), Color.FromArgb(52, 38, 30), Parchment, Color.FromArgb(30, 26, 22), Color.FromArgb(118, 106, 90), false);
            _btnUninstall.Click += OnUninstall;
            Controls.Add(_btnUninstall);

            _btnLaunch = MakeButton("تشغيل اللعبة", new Point(438, 392), new Size(174, 44), Color.FromArgb(48, 72, 46), Parchment, Color.FromArgb(28, 34, 28), Color.FromArgb(112, 118, 110), false);
            _btnLaunch.Click += OnLaunch;
            Controls.Add(_btnLaunch);

            var lblFooter = new Label
            {
                Text = "Build 1648011 / v1.30  •  الخطوط: Tajawal / Marhey (OFL 1.1)  •  النظام: V7dt / axxx503",
                ForeColor = Color.FromArgb(136, 125, 110),
                Font = new Font("Segoe UI", 8.2f),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(16, 454),
                Size = new Size(608, 28)
            };
            Controls.Add(lblFooter);
        }

        private DarkButton MakeButton(string text, Point loc, Size size, Color bg, Color fg, Color dBg, Color dFg, bool bold)
        {
            var btn = new DarkButton
            {
                Text = text,
                Location = loc,
                Size = size,
                EnabledBg = bg,
                EnabledFg = fg,
                DisabledBg = dBg,
                DisabledFg = dFg,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10.5f, bold ? FontStyle.Bold : FontStyle.Regular),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = bold ? Bronze : BronzeDark;
            btn.FlatAppearance.BorderSize = 1;
            return btn;
        }

        private void LoadEmbeddedManifest()
        {
            var asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream("manifest.json"))
            {
                if (s == null)
                {
                    _lblState.Text = "خطأ داخلي: تعذّر قراءة بيانات التعريب المدمجة.";
                    _lblState.ForeColor = RedErr;
                    return;
                }
                using (var sr = new StreamReader(s, Encoding.UTF8))
                {
                    string json = sr.ReadToEnd();
                    var ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                    _manifest = ser.Deserialize<PatchManifest>(json);
                }
            }
        }

        private string FindGameDir()
        {
            var candidates = new List<string>();
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                {
                    string steamPath = key != null ? key.GetValue("SteamPath") as string : null;
                    if (!string.IsNullOrEmpty(steamPath))
                    {
                        steamPath = steamPath.Replace('/', '\\');
                        candidates.Add(Path.Combine(steamPath, @"steamapps\common\Machine for Pigs"));
                        string vdf = Path.Combine(steamPath, @"steamapps\libraryfolders.vdf");
                        if (File.Exists(vdf))
                        {
                            string txt = File.ReadAllText(vdf, Encoding.UTF8);
                            foreach (Match m in Regex.Matches(txt, "\"path\"\\s+\"([^\"]+)\""))
                            {
                                string lib = m.Groups[1].Value.Replace("\\\\", "\\");
                                candidates.Add(Path.Combine(lib, @"steamapps\common\Machine for Pigs"));
                            }
                        }
                    }
                }
            }
            catch { }

            foreach (char d in new[] { 'C', 'D', 'E', 'F', 'G' })
            {
                candidates.Add(d + @":\SteamLibrary\steamapps\common\Machine for Pigs");
                candidates.Add(d + @":\Games\Machine for Pigs");
            }
            candidates.Add(@"C:\Program Files (x86)\Steam\steamapps\common\Machine for Pigs");

            foreach (var c in candidates)
            {
                if (File.Exists(Path.Combine(c, "aamfp.exe")))
                    return c;
            }
            return "";
        }

        private static string Sha256File(string path)
        {
            using (var sha = SHA256.Create())
            using (var fs = File.OpenRead(path))
            {
                byte[] hash = sha.ComputeHash(fs);
                var sb = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash) sb.Append(b.ToString("X2"));
                return sb.ToString();
            }
        }

        private void Log(string gameDir, string msg)
        {
            try
            {
                string line = "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + msg + Environment.NewLine;
                File.AppendAllText(Path.Combine(gameDir, "arabic_patch.log"), line, Encoding.UTF8);
            }
            catch { }
        }

        private bool HasCompleteBackup(string backupDir)
        {
            if (_manifest == null || !Directory.Exists(backupDir)) return false;
            foreach (var kv in _manifest.files)
            {
                string bak = Path.Combine(backupDir, kv.Key.Replace('/', '\\'));
                if (!File.Exists(bak)) return false;
            }
            return true;
        }

        private void RefreshState()
        {
            if (_manifest == null) return;
            string dir = _txtPath.Text.Trim();
            if (string.IsNullOrEmpty(dir) || !File.Exists(Path.Combine(dir, "aamfp.exe")))
            {
                _lblState.Text = "الرجاء اختيار مجلد اللعبة الصحيح (الذي يحتوي على aamfp.exe).";
                _lblState.ForeColor = AmberWarn;
                _btnInstall.Enabled = false;
                _btnUninstall.Enabled = false;
                _btnLaunch.Enabled = false;
                return;
            }

            _btnLaunch.Enabled = true;
            string backupDir = Path.Combine(dir, "_ArabicPatchBackup");
            bool fullBackup = HasCompleteBackup(backupDir);
            int origMatch = 0, patchedMatch = 0, unknown = 0, total = _manifest.files.Count;
            foreach (var kv in _manifest.files)
            {
                string target = Path.Combine(dir, kv.Key.Replace('/', '\\'));
                if (!File.Exists(target)) { unknown++; continue; }
                string h = Sha256File(target);
                if (h == kv.Value.patched_sha256) patchedMatch++;
                else if (h == kv.Value.orig_sha256) origMatch++;
                else unknown++;
            }

            if (patchedMatch == total)
            {
                _lblState.Text = fullBackup
                    ? "الحالة: التعريب مثبّت وجاهز للعب! (اختر English داخل اللعبة)"
                    : "الحالة: التعريب مثبّت يدويًا (بدون نسخة احتياطية — للإزالة استخدم Steam Verify).";
                _lblState.ForeColor = GreenOk;
                _btnInstall.Text = "إعادة التثبيت";
                _btnInstall.Enabled = true;
                _btnUninstall.Enabled = fullBackup;
            }
            else if (origMatch == total)
            {
                _lblState.Text = "الحالة: اللعبة أصلية ومطابقة — جاهز للتثبيت الآن.";
                _lblState.ForeColor = GreenOk;
                _btnInstall.Text = "تثبيت التعريب";
                _btnInstall.Enabled = true;
                _btnUninstall.Enabled = false;
            }
            else if (unknown == 0 && (origMatch + patchedMatch) == total)
            {
                _lblState.Text = "الحالة: يوجد إصدار أقدم من التعريب — اضغط للتحديث.";
                _lblState.ForeColor = AmberWarn;
                _btnInstall.Text = "تحديث التعريب";
                _btnInstall.Enabled = true;
                _btnUninstall.Enabled = fullBackup;
            }
            else
            {
                _lblState.Text = "تحذير: ملفات غير مطابقة للإصدار 1.30 (" + unknown + " ملف). جرّب التحقق من Steam.";
                _lblState.ForeColor = RedErr;
                _btnInstall.Enabled = false;
                _btnUninstall.Enabled = fullBackup;
            }
            Invalidate(true);
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            _btnBrowse.Enabled = !busy;
            _txtPath.Enabled = !busy;
            _btnInstall.Enabled = !busy;
            _btnUninstall.Enabled = !busy;
            _btnLaunch.Enabled = !busy;
            Invalidate(true);
        }

        private void OnBrowse(object sender, EventArgs e)
        {
            string initial = (!string.IsNullOrEmpty(_txtPath.Text) && Directory.Exists(_txtPath.Text)) ? _txtPath.Text : "";
            string chosen = ModernFolderPicker.Show(this.Handle, "اختر مجلد لعبة Amnesia: A Machine for Pigs", initial);
            if (!string.IsNullOrEmpty(chosen))
                _txtPath.Text = chosen;
        }

        private async void OnInstall(object sender, EventArgs e)
        {
            string dir = _txtPath.Text.Trim();
            if (_manifest == null || !File.Exists(Path.Combine(dir, "aamfp.exe"))) return;

            SetBusy(true);
            SetProgress(0);
            _lblMessage.Text = "جارٍ التحقق من الملفات وأخذ نسخة احتياطية...";
            string backupDir = Path.Combine(dir, "_ArabicPatchBackup");

            string err = await Task.Run(() =>
            {
                var applied = new List<string>();
                try
                {
                    int total = _manifest.files.Count;
                    int idx = 0;

                    // 1. Pre-validate every file BEFORE creating _ArabicPatchBackup
                    var needBackup = new List<string>();
                    foreach (var kv in _manifest.files)
                    {
                        string rel = kv.Key.Replace('/', '\\');
                        string target = Path.Combine(dir, rel);
                        string bak = Path.Combine(backupDir, rel);
                        if (!File.Exists(target))
                            return "الملف مفقود: " + kv.Key;
                        string th = Sha256File(target);
                        if (th != kv.Value.orig_sha256 && th != kv.Value.patched_sha256)
                            return "إصدار ملف غير مدعوم: " + kv.Key;
                        if (!File.Exists(bak))
                        {
                            if (th != kv.Value.orig_sha256)
                                return "لا يمكن أخذ نسخة احتياطية نظيفة لأن التعريب مثبّت يدويًا بالفعل.\nللاستعادة استخدم Verify Integrity من Steam.";
                            needBackup.Add(rel);
                        }
                    }

                    // 2. Create clean backup ONLY when verified originals exist
                    if (needBackup.Count > 0)
                    {
                        Directory.CreateDirectory(backupDir);
                        foreach (var rel in needBackup)
                        {
                            string target = Path.Combine(dir, rel);
                            string bak = Path.Combine(backupDir, rel);
                            Directory.CreateDirectory(Path.GetDirectoryName(bak));
                            File.Copy(target, bak, true);
                            idx++;
                            Invoke((Action)(() => SetProgress((int)(idx * 40.0 / Math.Max(1, needBackup.Count)))));
                        }
                    }
                    else
                    {
                        Invoke((Action)(() => SetProgress(40)));
                    }

                    // 2. Extract embedded payload directly to game folder atomically
                    var asm = Assembly.GetExecutingAssembly();
                    using (Stream zs = asm.GetManifestResourceStream("embedded_payload.zip"))
                    {
                        if (zs == null) return "حزمة التعريب المدمجة غير موجودة!";
                        using (var archive = new ZipArchive(zs, ZipArchiveMode.Read))
                        {
                            var map = new Dictionary<string, ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
                            foreach (var entry in archive.Entries)
                            {
                                string norm = entry.FullName.Replace('\\', '/').TrimStart('/');
                                if (!string.IsNullOrEmpty(entry.Name))
                                    map[norm] = entry;
                            }

                            idx = 0;
                            foreach (var kv in _manifest.files)
                            {
                                ZipArchiveEntry ze;
                                if (!map.TryGetValue(kv.Key, out ze))
                                    return "ملف مفقود داخل الحزمة المدمجة: " + kv.Key;
                                string rel = kv.Key.Replace('/', '\\');
                                string target = Path.Combine(dir, rel);
                                string tmp = target + ".tmp_ar";
                                Directory.CreateDirectory(Path.GetDirectoryName(target));
                                using (Stream es = ze.Open())
                                using (FileStream fs = File.Create(tmp))
                                    es.CopyTo(fs);
                                if (File.Exists(target)) File.Delete(target);
                                File.Move(tmp, target);
                                applied.Add(rel);
                                string vh = Sha256File(target);
                                if (vh != kv.Value.patched_sha256)
                                    throw new Exception("فشل التحقق من بصمة الملف بعد التثبيت: " + kv.Key);
                                idx++;
                                Invoke((Action)(() => SetProgress(40 + (int)(idx * 60.0 / total))));
                            }
                        }
                    }

                    Log(dir, "تم تثبيت تعريب ABUZAHRA بنجاح (" + total + " ملفًا).");
                    return null;
                }
                catch (Exception ex)
                {
                    foreach (var rel in applied)
                    {
                        try
                        {
                            string bak = Path.Combine(backupDir, rel);
                            string target = Path.Combine(dir, rel);
                            if (File.Exists(bak)) File.Copy(bak, target, true);
                        }
                        catch { }
                    }
                    Log(dir, "خطأ أثناء التثبيت وتم التراجع: " + ex.Message);
                    return ex.Message;
                }
            });

            SetBusy(false);
            if (err == null)
            {
                SetProgress(100);
                _lblMessage.Text = "تم التثبيت بنجاح! يمكنك الآن الضغط على «تشغيل اللعبة».";
                RefreshState();
                MessageBox.Show(this,
                    "تم تثبيت تعريب Amnesia: A Machine for Pigs بنجاح!\n\nتعريب وإعداد: ABUZAHRA\n\nملاحظة: تأكد أن لغة اللعبة هي خانة English (العربية).",
                    "اكتمل التثبيت", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                SetProgress(0);
                _lblMessage.Text = "فشل التثبيت: " + err;
                RefreshState();
                MessageBox.Show(this, "حدث خطأ أثناء التثبيت:\n" + err, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void OnUninstall(object sender, EventArgs e)
        {
            string dir = _txtPath.Text.Trim();
            string backupDir = Path.Combine(dir, "_ArabicPatchBackup");
            if (!Directory.Exists(backupDir)) return;

            var confirm = MessageBox.Show(this,
                "هل تريد إزالة التعريب واستعادة جميع الملفات الأصلية؟\n(لن تُمس ملفات الحفظ أبدًا)",
                "تأكيد الإزالة", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            SetBusy(true);
            SetProgress(0);
            _lblMessage.Text = "جارٍ استعادة الملفات الأصلية والتحقق من SHA-256...";

            string err = await Task.Run(() =>
            {
                try
                {
                    int total = _manifest.files.Count;
                    int idx = 0;
                    foreach (var kv in _manifest.files)
                    {
                        string rel = kv.Key.Replace('/', '\\');
                        string bak = Path.Combine(backupDir, rel);
                        string target = Path.Combine(dir, rel);
                        if (!File.Exists(bak))
                            return "ملف النسخة الاحتياطية مفقود: " + kv.Key;
                        File.Copy(bak, target, true);
                        if (Sha256File(target) != kv.Value.orig_sha256)
                            return "فشلت مطابقة SHA-256 للملف المستعاد: " + kv.Key;
                        idx++;
                        Invoke((Action)(() => SetProgress((int)(idx * 100.0 / total))));
                    }
                    Directory.Delete(backupDir, true);
                    Log(dir, "تمت إزالة التعريب واستعادة الأصل بنسبة 100%.");
                    return null;
                }
                catch (Exception ex)
                {
                    return ex.Message;
                }
            });

            SetBusy(false);
            if (err == null)
            {
                SetProgress(100);
                _lblMessage.Text = "تمت الإزالة واستعادة الملفات الأصلية 100%.";
                RefreshState();
                MessageBox.Show(this, "تمت إزالة التعريب واستعادة جميع الملفات الأصلية بنجاح!", "تمت الإزالة", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                SetProgress(0);
                _lblMessage.Text = "فشلت الإزالة: " + err;
                RefreshState();
                MessageBox.Show(this, "خطأ أثناء الإزالة:\n" + err, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnLaunch(object sender, EventArgs e)
        {
            string dir = _txtPath.Text.Trim();
            string exe = Path.Combine(dir, "aamfp.exe");
            if (!File.Exists(exe)) return;
            try
            {
                Process.Start(new ProcessStartInfo { FileName = exe, WorkingDirectory = dir, UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "تعذّر تشغيل اللعبة:\n" + ex.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    // Modern Windows File Explorer folder picker (IFileOpenDialog + FOS_PICKFOLDERS)
    internal static class ModernFolderPicker
    {
        private const uint FOS_PICKFOLDERS = 0x00000020;
        private const uint FOS_FORCEFILESYSTEM = 0x00000040;
        private const uint FOS_NOCHANGEDIR = 0x00000008;
        private const uint SIGDN_FILESYSPATH = 0x80058000;

        public static string Show(IntPtr owner, string title, string initialFolder)
        {
            try
            {
                var dlg = (IFileOpenDialog)new FileOpenDialogRCW();
                uint opts;
                dlg.GetOptions(out opts);
                dlg.SetOptions(opts | FOS_PICKFOLDERS | FOS_FORCEFILESYSTEM | FOS_NOCHANGEDIR);
                if (!string.IsNullOrEmpty(title)) dlg.SetTitle(title);
                if (!string.IsNullOrEmpty(initialFolder) && Directory.Exists(initialFolder))
                {
                    Guid riid = typeof(IShellItem).GUID;
                    object obj;
                    if (SHCreateItemFromParsingName(initialFolder, IntPtr.Zero, ref riid, out obj) == 0 && obj is IShellItem)
                        dlg.SetFolder((IShellItem)obj);
                }
                if (dlg.Show(owner) == 0)
                {
                    IShellItem item;
                    dlg.GetResult(out item);
                    if (item != null)
                    {
                        string path;
                        item.GetDisplayName(SIGDN_FILESYSPATH, out path);
                        return path;
                    }
                }
                return null;
            }
            catch
            {
                // Fallback to SaveFileDialog trick (still modern File Explorer)
                using (var fb = new FolderBrowserDialog { Description = title, SelectedPath = initialFolder })
                {
                    return fb.ShowDialog() == DialogResult.OK ? fb.SelectedPath : null;
                }
            }
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHCreateItemFromParsingName(string pszPath, IntPtr pbc, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out object ppv);

        [ComImport, Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7")]
        private class FileOpenDialogRCW { }

        [ComImport, Guid("d57c7288-d4ad-4768-be02-9d969532d960"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IFileOpenDialog
        {
            [PreserveSig] int Show(IntPtr parent);
            void SetFileTypes();
            void SetFileTypeIndex();
            void GetFileTypeIndex();
            void Advise();
            void Unadvise();
            void SetOptions(uint fos);
            void GetOptions(out uint fos);
            void SetDefaultFolder(IShellItem psi);
            void SetFolder(IShellItem psi);
            void GetFolder(out IShellItem ppsi);
            void GetCurrentSelection(out IShellItem ppsi);
            void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string pszName);
            void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string pszName);
            void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string pszTitle);
            void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string pszText);
            void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string pszLabel);
            void GetResult(out IShellItem ppsi);
        }

        [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItem
        {
            void BindToHandler();
            void GetParent();
            void GetDisplayName(uint sigdnName, [MarshalAs(UnmanagedType.LPWStr)] out string ppszName);
            void GetAttributes();
            void Compare();
        }
    }
}
