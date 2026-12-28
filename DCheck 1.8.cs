using System.Reflection;

[assembly: AssemblyTitle("DCheck")]
[assembly: AssemblyProduct("DCheck")]
[assembly: AssemblyCompany("TRoyan_Z")]
[assembly: AssemblyCopyright("Copyright © TRoyan_Z 2026")]
[assembly: AssemblyVersion("1.8.0.0")]
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

class DriveTarget
{
    public string DisplayName { get; set; }
    public string TargetPath { get; set; }
    public long FreeBytes { get; set; }
    public long TotalBytes { get; set; }
    public string DetectedOS { get; set; }
    public bool IsVirtualImage { get; set; }
    public override string ToString() { return DisplayName; }
}

class DCheckForm : Form
{
    const string Chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-=!@#$%^&*()_+";
    const int BlockSize = 1024 * 1024;

    ComboBox cmbDrives = new ComboBox { Location = new Point(22, 56), Width = 285, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Color.FromArgb(245, 247, 250), ForeColor = Color.Black };
    Label lblOsInfo = new Label { Text = "ОС: сканирование...", Location = new Point(22, 87), Width = 375, Height = 20, ForeColor = Color.FromArgb(145, 225, 255), BackColor = Color.Transparent, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
    TextBox txtSize = new TextBox { Text = "130", Location = new Point(22, 115), Width = 95, BackColor = Color.FromArgb(245, 247, 250), ForeColor = Color.Black, BorderStyle = BorderStyle.FixedSingle };
    CheckBox chkSpeed = new CheckBox { Text = "Контроль скорости SSD (<15 МБ/с = фейк)", Checked = true, Location = new Point(22, 150), Width = 375, ForeColor = Color.FromArgb(225, 232, 240), BackColor = Color.Transparent };
    SkeuoProgress bar = new SkeuoProgress { Location = new Point(22, 180), Size = new Size(375, 26) };
    Label lbl = new Label { Text = "Готов к проверке.", Location = new Point(22, 214), Width = 375, ForeColor = Color.FromArgb(215, 225, 235), BackColor = Color.Transparent };

    SkeuoButton btnVm, btnStart, btnStop;
    volatile bool stop = false;

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new DCheckForm());
    }

    public DCheckForm()
    {
        Text = "DCheck v1.8";
        Size = new Size(432, 288);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        DoubleBuffered = true;
        Font = new Font("Segoe UI", 9.5f);
        Icon = CreateAppIcon();

        Beep(600, 60); Beep(900, 80);

        btnVm = new SkeuoButton("Образ ВМ...", new Point(315, 55), new Size(82, 26), Color.FromArgb(85, 105, 135));
        btnStart = new SkeuoButton("▶ Старт", new Point(128, 112), new Size(130, 30), Color.FromArgb(46, 158, 86));
        btnStop = new SkeuoButton("■ Стоп", new Point(268, 112), new Size(129, 30), Color.FromArgb(196, 58, 58)) { Enabled = false };

        cmbDrives.SelectedIndexChanged += (s, e) => OnTargetChanged();
        btnVm.Click += BtnVm_Click;
        txtSize.KeyPress += (s, e) => Beep(750, 15);
        btnStop.Click += (s, e) => { Beep(400, 80); stop = true; };
        btnStart.Click += StartClick;

        Controls.AddRange(new Control[] { cmbDrives, btnVm, lblOsInfo, txtSize, btnStart, btnStop, chkSpeed, bar, lbl });
        LoadDrives();
    }

    void LoadDrives()
    {
        cmbDrives.Items.Clear();
        foreach (DriveInfo d in DriveInfo.GetDrives())
        {
            if (!d.IsReady) continue;
            long totalGb = d.TotalSize / (1024L * 1024L * 1024L);
            long freeGb = d.AvailableFreeSpace / (1024L * 1024L * 1024L);
            string vol = string.IsNullOrEmpty(d.VolumeLabel) ? "Локальный диск" : d.VolumeLabel;
            string os = DetectOSByRootFolders(d.RootDirectory.FullName);

            cmbDrives.Items.Add(new DriveTarget
            {
                DisplayName = string.Format("{0} [{1}] — Свободно {2} / {3} ГБ ({4})", d.Name, vol, freeGb, totalGb, d.DriveFormat),
                TargetPath = Path.Combine(d.Name, "dcheck_test.txt"),
                FreeBytes = d.AvailableFreeSpace,
                TotalBytes = d.TotalSize,
                DetectedOS = os,
                IsVirtualImage = false
            });
        }
        if (cmbDrives.Items.Count > 0)
            cmbDrives.SelectedIndex = cmbDrives.Items.Count - 1;
    }

    static string DetectOSByRootFolders(string rootPath)
    {
        try
        {
            string[] dirs = Directory.GetDirectories(rootPath);
            List<string> found = new List<string>();

            foreach (string fullDir in dirs)
            {
                string name = Path.GetFileName(fullDir);
                string up = name.ToUpperInvariant();

                if (up == "WINDOWS") found.Add("Windows");
                else if (up == "MINT" || up == "LINUXMINT") found.Add("Linux Mint");
                else if (up == "VMNBOOST") found.Add("VMNBoost");
                else if (up == "MACLIN" || up == "N5OS") found.Add(name);
                else if (up == "UBUNTU" || up == "DEBIAN" || up == "ARCH" || up == "LINUX") found.Add(name);
                else if (up == "ETC" && File.Exists(Path.Combine(fullDir, "os-release")))
                {
                    string text = File.ReadAllText(Path.Combine(fullDir, "os-release"));
                    Match m = Regex.Match(text, "PRETTY_NAME=\"([^\"]+)\"");
                    found.Add(m.Success ? m.Groups[1].Value : "Linux (RootFS)");
                }
            }

            if (found.Count > 0) return "Обнаружена ОС: " + string.Join(" + ", found.ToArray());
            return "ОС не обнаружена (Том данных / Накопитель)";
        }
        catch
        {
            return "ОС: нет доступа к корневым папкам";
        }
    }

    void BtnVm_Click(object sender, EventArgs e)
    {
        Beep(850, 25);
        using (OpenFileDialog ofd = new OpenFileDialog())
        {
            ofd.Title = "Выберите образ виртуального диска (.vmdk, .vdi, .vbox)";
            ofd.Filter = "Виртуальные диски (*.vmdk;*.vdi;*.vbox)|*.vmdk;*.vdi;*.vbox|Все файлы (*.*)|*.*";
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                DriveTarget vmTarget = ParseVirtualImage(ofd.FileName);
                cmbDrives.Items.Add(vmTarget);
                cmbDrives.SelectedIndex = cmbDrives.Items.Count - 1;
            }
        }
    }

    static DriveTarget ParseVirtualImage(string filePath)
    {
        string ext = Path.GetExtension(filePath).ToLowerInvariant();
        string name = Path.GetFileName(filePath);
        FileInfo fi = new FileInfo(filePath);
        string folder = fi.DirectoryName;
        DriveInfo hostDrive = new DriveInfo(Path.GetPathRoot(filePath));
        string info = "Виртуальный образ (" + ext.ToUpperInvariant() + ")";

        try
        {
            if (ext == ".vbox")
            {
                string xml = File.ReadAllText(filePath);
                Match osMatch = Regex.Match(xml, "OSType=\"([^\"]+)\"");
                Match diskMatch = Regex.Match(xml, "location=\"([^\"]+\\.(vdi|vmdk))\"", RegexOptions.IgnoreCase);
                string osType = osMatch.Success ? osMatch.Groups[1].Value : "Неизвестно";
                string diskRef = diskMatch.Success ? Path.GetFileName(diskMatch.Groups[1].Value) : "не привязан";
                info = string.Format("Конфиг ВМ (.vbox) | Тип ОС: {0} | Диск: {1}", osType, diskRef);
            }
            else if (ext == ".vmdk")
            {
                byte[] head = new byte[Math.Min(2048, (int)fi.Length)];
                using (var fs = fi.OpenRead()) fs.Read(head, 0, head.Length);
                string headerText = System.Text.Encoding.ASCII.GetString(head);
                if (headerText.Contains("PhysicalDrive"))
                {
                    Match m = Regex.Match(headerText, @"\\\\\.\\PhysicalDrive\d+");
                    info = "RawDisk VMDK-мостик -> " + (m.Success ? m.Value : "Физический диск");
                }
                else
                {
                    info = string.Format("Образ VMDK (Размер файла: {0} МБ)", fi.Length / (1024 * 1024));
                }
            }
            else if (ext == ".vdi")
            {
                info = string.Format("Образ VirtualBox VDI (Размер файла: {0} МБ)", fi.Length / (1024 * 1024));
            }
        }
        catch { }

        return new DriveTarget
        {
            DisplayName = string.Format("[ВМ] {0} (На диске {1} свободно {2} ГБ)", name, hostDrive.Name, hostDrive.AvailableFreeSpace / (1024L * 1024L * 1024L)),
            TargetPath = Path.Combine(folder, "dcheck_vm_test.txt"),
            FreeBytes = hostDrive.AvailableFreeSpace,
            TotalBytes = hostDrive.TotalSize,
            DetectedOS = info,
            IsVirtualImage = true
        };
    }

    void OnTargetChanged()
    {
        DriveTarget dt = cmbDrives.SelectedItem as DriveTarget;
        if (dt == null) return;
        lblOsInfo.Text = dt.DetectedOS;
        long freeGb = Math.Max(1, (dt.FreeBytes / (1024L * 1024L * 1024L)) - 2);
        txtSize.Text = Math.Min(130, freeGb).ToString();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        using (var bg = new LinearGradientBrush(ClientRectangle, Color.FromArgb(62, 70, 82), Color.FromArgb(34, 39, 46), 90f))
            g.FillRectangle(bg, ClientRectangle);

        Rectangle header = new Rectangle(0, 0, ClientSize.Width, 42);
        using (var hb = new LinearGradientBrush(header, Color.FromArgb(88, 99, 115), Color.FromArgb(48, 54, 64), 90f))
            g.FillRectangle(hb, header);
        using (var line = new Pen(Color.FromArgb(24, 28, 34)))
            g.DrawLine(line, 0, 42, ClientSize.Width, 42);

        g.DrawIcon(this.Icon, new Rectangle(14, 9, 24, 24));
using (var f = new Font("Segoe UI", 11f, FontStyle.Bold))
g.DrawString("DCheck v1.8 — Проверка Дисков И Многое Другое", f, Brushes.White, 45, 11);
}
void StartClick(object s, EventArgs e)
{
string sz = txtSize.Text.Trim();
if (DCheckEffects.CheckEasterEgg(this, sz)) return;
DriveTarget dt = cmbDrives.SelectedItem as DriveTarget;
long gb;
if (dt == null || !long.TryParse(sz, out gb) || gb <= 0)
{
Beep(300, 200);
MessageBox.Show(this, "Выберите диск/образ и укажите корректный объём в ГБ!", "DCheck v1.8", MessageBoxButtons.OK, MessageBoxIcon.Warning);
return;
}
long maxFreeGb = dt.FreeBytes / (1024L * 1024L * 1024L);
if (gb > maxFreeGb)
{
Beep(300, 200);
MessageBox.Show(this, string.Format("Недостаточно свободного места!\nЗапрошено: {0} ГБ, доступно на томе: {1} ГБ.", gb, maxFreeGb), "DCheck v1.8", MessageBoxButtons.OK, MessageBoxIcon.Warning);
return;
}
if (!DCheckEffects.ShowBorderlessWarning(this)) return;
btnStart.Enabled = false;
btnStop.Enabled = true;
cmbDrives.Enabled = false;
btnVm.Enabled = false;
stop = false;
bar.SetProgress(0);
bool checkSpeed = chkSpeed.Checked;
new Thread(() => RunTest(dt, gb, checkSpeed)) { IsBackground = true }.Start();
}
void RunTest(DriveTarget dt, long gb, bool checkSpeed)
{
string path = dt.TargetPath;
long blocks = gb * 1024L, ok = 0;
long driveTotalGb = dt.TotalBytes / (1024L * 1024L * 1024L);
byte[] buf = new byte[BlockSize], rBuf = new byte[BlockSize];
var sw = Stopwatch.StartNew();
try
{
using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, BlockSize))
for (long i = 0; i < blocks; i++)
{
if (stop) { Del(path); UI(0, "Остановлено пользователем."); End(); return; }
Fill(buf, (int)i);
fs.Write(buf, 0, BlockSize);
ok = i + 1;
int pct = (int)Math.Max(1, (ok * 50L) / blocks);
double speed = ok / Math.Max(sw.Elapsed.TotalSeconds, 0.1);
UI(pct, string.Format("Запись: {0} / {1} МБ ({2:F1} МБ/с)", ok, blocks, speed));
if (checkSpeed && ok >= 250 && driveTotalGb >= 500 && speed < 15.0)
{
fs.Close(); Del(path); Beep(300, 180); Beep(200, 300);
string speedMsg = string.Format("Диск или флешка не прошёл проверку на скорость передачи данных!\nК сожалению, этот диск или флешка является подделкой.\n\nФактическая скорость: {0:F1} МБ/с.", speed);
UI(100, string.Format("ПОДДЕЛКА ПО СКОРОСТИ! ({0:F1} МБ/с)", speed));
Invoke((Action)(() => MessageBox.Show(this, speedMsg, "DCheck v1.8 — Подделка!", MessageBoxButtons.OK, MessageBoxIcon.Error)));
End(); return;
}
}
using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None, BlockSize))
for (long i = 0; i < blocks; i++)
{
if (stop) { Del(path); UI(0, "Остановлено пользователем."); End(); return; }
int n = fs.Read(rBuf, 0, BlockSize);
Fill(buf, (int)i);
if (n < BlockSize || !Eq(rBuf, buf))
{
Del(path); Beep(300, 180); Beep(200, 300);
string msg = string.Format("Не удалось записать указанный размер: скорее всего, ваша флешка или диск имеют меньший ресурс записи или у вас стоит китайский чип-обманка.\n\nРеальный объём: {0} МБ (~{1:F2} ГБ).", i, i / 1024.0);
UI(100, string.Format("ПОДДЕЛКА! Реально ~{0:F2} ГБ", i / 1024.0));
Invoke((Action)(() => MessageBox.Show(this, msg, "DCheck v1.8 — Подделка!", MessageBoxButtons.OK, MessageBoxIcon.Error)));
End(); return;
}
int pct = 50 + (int)(((i + 1) * 50L) / blocks);
UI(pct, string.Format("Проверка: {0} / {1} МБ", i + 1, blocks));
}
Del(path); Beep(784, 90); Beep(1046, 160);
UI(100, "УСПЕХ! Все " + gb + " ГБ исправны.");
Invoke((Action)(() => MessageBox.Show(this, "Все " + gb + " ГБ прошли проверку без ошибок!", "DCheck v1.8", MessageBoxButtons.OK, MessageBoxIcon.Information)));
}
catch (Exception ex)
{
Beep(300, 180); Beep(200, 300);
string msg = string.Format("Ошибка: {0}\n\nНе удалось записать указанный размер: скорее всего, ваша флешка или диск имеют меньший ресурс записи или у вас стоит китайский чип-обманка.\n\nРеальный объём: {1} МБ (~{2:F2} ГБ).", ex.Message, ok, ok / 1024.0);
UI(bar.Value, string.Format("Сбой! Реально ~{0:F2} ГБ", ok / 1024.0));
Invoke((Action)(() => MessageBox.Show(this, msg, "DCheck v1.8 — Сбой", MessageBoxButtons.OK, MessageBoxIcon.Error)));
}
End();
}
    void UI(int v, string t) { if (!IsDisposed) Invoke((Action)(() => { bar.SetProgress(v); lbl.Text = t; })); }
    void End() { if (!IsDisposed) Invoke((Action)(() => { btnStart.Enabled = true; btnStop.Enabled = false; cmbDrives.Enabled = true; btnVm.Enabled = true; })); }
    static void Fill(byte[] b, int idx) { var r = new Random(idx ^ 0x5F3759DF); for (int i = 0; i < b.Length; i++) b[i] = (byte)Chars[r.Next(Chars.Length)]; }
    static bool Eq(byte[] a, byte[] b) { for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false; return true; }
    public static void Beep(int f, int d) { try { Console.Beep(f, d); } catch { } }
    static void Del(string p) { try { if (File.Exists(p)) File.Delete(p); } catch { } }

    static Icon CreateAppIcon()
    {
        Bitmap bmp = new Bitmap(32, 32);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var br = new LinearGradientBrush(new Rectangle(2, 2, 28, 28), Color.FromArgb(70, 160, 235), Color.FromArgb(25, 75, 130), 45f))
                g.FillEllipse(br, 2, 2, 28, 28);
            g.DrawEllipse(new Pen(Color.White, 2f), 2, 2, 28, 28);
            g.DrawLines(new Pen(Color.FromArgb(110, 255, 130), 3.2f), new Point[] { new Point(9, 16), new Point(14, 21), new Point(23, 11) });
        }
        return Icon.FromHandle(bmp.GetHicon());
    }
}
