using System.Diagnostics;
using System.Management;

namespace RX580GtaLauncher;

public sealed class MainForm : Form
{
    private readonly Label gpu = new(), cpu = new(), ram = new(), os = new(), pathLabel = new(), status = new();
    private readonly Button browse = new(), launch = new();
    private readonly System.Windows.Forms.Timer refresh = new();
    private static readonly Color bg = Color.FromArgb(13, 15, 21);
    private static readonly Color card = Color.FromArgb(25, 28, 37);
    private static readonly Color red = Color.FromArgb(239, 35, 50);
    private static readonly Color muted = Color.FromArgb(160, 166, 180);

    public MainForm()
    {
        Text = "RX580 GAME CENTER";
        Size = new Size(1200, 780);
        MinimumSize = new Size(980, 650);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = bg; ForeColor = Color.White;
        Font = new Font("Segoe UI", 10F);
        BuildUi();
        Shown += (_, _) => RefreshInfo();
        refresh.Interval = 5000;
        refresh.Tick += (_, _) => RefreshInfo();
        refresh.Start();
        FormClosed += (_, _) => refresh.Dispose();
    }

    private void BuildUi()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, BackColor = bg };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 185));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(root);

        var side = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(17, 19, 26), Padding = new Padding(14) };
        root.Controls.Add(side, 0, 0);
        side.Controls.Add(new Label { Text = "◢ RX580\nGAME CENTER", Dock = DockStyle.Top, Height = 90, ForeColor = red, Font = new Font("Segoe UI", 17, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft });
        var nav = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 330, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        side.Controls.Add(nav);
        foreach (var item in new[] { "⌂   Ana Sayfa", "▣   Oyunlar", "⚙   Ayarlar", "▥   Performans", "ⓘ   Hakkında" })
        {
            var b = new Button { Text = item, Width = 150, Height = 48, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10, 0, 0, 0), FlatStyle = FlatStyle.Flat, BackColor = item.StartsWith("⌂") ? Color.FromArgb(75, 25, 32) : Color.FromArgb(17, 19, 26), ForeColor = Color.White, Margin = new Padding(0, 4, 0, 4) };
            b.FlatAppearance.BorderColor = red; b.FlatAppearance.BorderSize = item.StartsWith("⌂") ? 1 : 0;
            nav.Controls.Add(b);
        }
        side.Controls.Add(new Label { Text = "Kendi oyun dosyaların ve runtime araçların için başlatıcı.", Dock = DockStyle.Bottom, Height = 70, ForeColor = muted });

        var main = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(22, 16, 22, 12), RowCount = 4, ColumnCount = 1, BackColor = bg };
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 132));
        main.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 55));
        root.Controls.Add(main, 1, 0);

        var head = new Panel { Dock = DockStyle.Fill };
        head.Controls.Add(new Label { Text = "RX580 GAME CENTER", Location = new Point(0, 0), AutoSize = true, Font = new Font("Segoe UI", 25, FontStyle.Bold) });
        head.Controls.Add(new Label { Text = "Oyunlarını tek yerden yönet ve başlat", Location = new Point(2, 48), AutoSize = true, ForeColor = muted });
        head.Controls.Add(new Label { Text = "WINDOWS  •  x64", Dock = DockStyle.Right, Width = 140, ForeColor = red, TextAlign = ContentAlignment.MiddleRight });
        main.Controls.Add(head, 0, 0);

        var stats = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, BackColor = bg };
        for (int i = 0; i < 4; i++) stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        AddStat(stats, 0, "GPU / EKRAN KARTI", gpu);
        AddStat(stats, 1, "CPU / İŞLEMCİ", cpu);
        AddStat(stats, 2, "RAM KULLANIMI", ram);
        AddStat(stats, 3, "WINDOWS", os);
        main.Controls.Add(stats, 0, 1);

        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, BackColor = bg, Padding = new Padding(0, 12, 0, 8) };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        main.Controls.Add(body, 0, 2);

        var intro = CardPanel();
        intro.Padding = new Padding(22);
        intro.Controls.Add(new Label { Text = "Not: Bu uygulama oyun veya oyun lisansı içermez.", Dock = DockStyle.Bottom, Height = 52, ForeColor = Color.FromArgb(255, 190, 90), Font = new Font("Segoe UI", 9, FontStyle.Bold) });
        intro.Controls.Add(new Label { Text = "Donanımını tanı.\nOyuna hazır ol.", Dock = DockStyle.Top, Height = 125, ForeColor = Color.White, Font = new Font("Segoe UI", 23, FontStyle.Bold) });
        intro.Controls.Add(new Label { Text = "OYUN MERKEZİN", Dock = DockStyle.Top, Height = 42, ForeColor = red, Font = new Font("Segoe UI", 13, FontStyle.Bold) });
        intro.Controls.Add(new Label { Text = "Sistem bilgilerin otomatik okunur. Bilgisayarındaki uyumlu runtime dosyasını seçerek çalıştırabilirsin.", Dock = DockStyle.Top, Height = 100, ForeColor = muted });
        body.Controls.Add(intro, 0, 0);

        var run = CardPanel(); run.Padding = new Padding(22);
        run.Controls.Add(new Label { Text = "RUNTIME BAŞLATMA", Dock = DockStyle.Top, Height = 45, Font = new Font("Segoe UI", 15, FontStyle.Bold) });
        run.Controls.Add(new Label { Text = ".exe, .cmd, .bat veya .ps1 dosyasını seç.", Dock = DockStyle.Top, Height = 40, ForeColor = muted });
        var row = new Panel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(0, 5, 0, 5) };
        pathLabel.Text = "Henüz runtime dosyası seçilmedi"; pathLabel.Dock = DockStyle.Fill; pathLabel.AutoEllipsis = true; pathLabel.TextAlign = ContentAlignment.MiddleLeft; pathLabel.BackColor = Color.FromArgb(32, 35, 46); pathLabel.ForeColor = muted; pathLabel.Padding = new Padding(10, 0, 10, 0);
        browse.Text = "DOSYA SEÇ"; browse.Dock = DockStyle.Right; browse.Width = 120; Style(browse, Color.FromArgb(40, 43, 54));
        browse.Click += (_, _) => Browse();
        row.Controls.Add(pathLabel); row.Controls.Add(browse); run.Controls.Add(row);
        launch.Text = "▶   SEÇİLEN RUNTIME'I BAŞLAT"; launch.Dock = DockStyle.Top; launch.Height = 58; launch.Font = new Font("Segoe UI", 12, FontStyle.Bold); Style(launch, red); launch.Click += (_, _) => Launch();
        run.Controls.Add(launch);
        status.Text = "●  Hazır — başlatmak için runtime seç."; status.Dock = DockStyle.Bottom; status.Height = 42; status.ForeColor = Color.FromArgb(100, 220, 130);
        run.Controls.Add(status);
        body.Controls.Add(run, 1, 0);

        var foot = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, BackColor = bg };
        for (int i = 0; i < 3; i++) foot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        AddFoot(foot, 0, "Sistem bilgileri • 5 sn'de yenilenir");
        AddFoot(foot, 1, "FPS / sıcaklık ölçümü henüz eklenmedi");
        AddFoot(foot, 2, "RX580 GAME CENTER  |  Parseliq");
        main.Controls.Add(foot, 0, 3);
    }

    private void RefreshInfo()
    {
        gpu.Text = ReadWmi("Win32_VideoController", "Name");
        cpu.Text = ReadWmi("Win32_Processor", "Name");
        os.Text = ReadWmi("Win32_OperatingSystem", "Caption");
        try
        {
            using var q = new ManagementObjectSearcher("SELECT TotalVisibleMemorySize, FreePhysicalMemory FROM Win32_OperatingSystem");
            foreach (ManagementObject m in q.Get())
            {
                double total = Convert.ToDouble(m["TotalVisibleMemorySize"]) / 1048576d;
                double free = Convert.ToDouble(m["FreePhysicalMemory"]) / 1048576d;
                ram.Text = $"{total - free:0.0} / {total:0.0} GB";
                break;
            }
        }
        catch { ram.Text = "Okunamadı"; }
    }

    private static string ReadWmi(string cls, string prop)
    {
        try
        {
            using var q = new ManagementObjectSearcher($"SELECT {prop} FROM {cls}");
            foreach (ManagementObject m in q.Get())
                if (m[prop] is object v && !string.IsNullOrWhiteSpace(v.ToString())) return v.ToString()!;
        }
        catch { }
        return "Algılanamadı";
    }

    private void Browse()
    {
        using var d = new OpenFileDialog { Title = "Runtime dosyasını seç", Filter = "Desteklenen dosyalar|*.exe;*.cmd;*.bat;*.ps1|Tüm dosyalar|*.*", CheckFileExists = true };
        if (d.ShowDialog(this) == DialogResult.OK)
        {
            pathLabel.Text = d.FileName; pathLabel.ForeColor = Color.White;
            status.Text = "●  Dosya seçildi. Başlatmaya hazır.";
        }
    }

    private void Launch()
    {
        string file = pathLabel.Text;
        if (!File.Exists(file))
        {
            MessageBox.Show(this, "Önce geçerli bir runtime dosyası seç.", "Dosya gerekli", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        try
        {
            string ext = Path.GetExtension(file).ToLowerInvariant();
            var info = ext == ".ps1"
                ? new ProcessStartInfo("powershell.exe", $"-NoProfile -ExecutionPolicy Bypass -File \"{file}\"") { WorkingDirectory = Path.GetDirectoryName(file)!, UseShellExecute = false }
                : new ProcessStartInfo(file) { WorkingDirectory = Path.GetDirectoryName(file)!, UseShellExecute = true };
            Process.Start(info);
            status.Text = "●  Runtime başlatma komutu gönderildi.";
        }
        catch (Exception ex) { status.Text = "●  Başlatma başarısız."; MessageBox.Show(this, ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private static Panel CardPanel() => new() { Dock = DockStyle.Fill, BackColor = card, Margin = new Padding(6), BorderStyle = BorderStyle.FixedSingle };
    private static void AddStat(TableLayoutPanel p, int col, string title, Label value)
    {
        var c = CardPanel(); c.Margin = new Padding(5, 2, 5, 2);
        c.Controls.Add(new Label { Text = title, Dock = DockStyle.Top, Height = 30, ForeColor = muted, Font = new Font("Segoe UI", 8, FontStyle.Bold) });
        value.Dock = DockStyle.Fill; value.ForeColor = Color.White; value.Font = new Font("Segoe UI", 10, FontStyle.Bold); value.AutoEllipsis = true;
        c.Controls.Add(value); p.Controls.Add(c, col, 0);
    }
    private static void AddFoot(TableLayoutPanel p, int col, string text) =>
        p.Controls.Add(new Label { Text = text, Dock = DockStyle.Fill, ForeColor = muted, Font = new Font("Segoe UI", 8), TextAlign = col == 2 ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft }, col, 0);
    private static void Style(Button b, Color color)
    {
        b.BackColor = color; b.ForeColor = Color.White; b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderColor = Color.FromArgb(80, 82, 95); b.FlatAppearance.BorderSize = 1; b.Cursor = Cursors.Hand;
    }
}