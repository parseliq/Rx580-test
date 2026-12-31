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
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 190));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(root);

        var side = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(17,19,26), Padding = new Padding(14), RowCount = 4 };
        side.RowStyles.Add(new RowStyle(SizeType.Absolute, 90));
        side.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        side.RowStyles.Add(new RowStyle(SizeType.Absolute, 90));
        side.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        root.Controls.Add(side, 0, 0);
        side.Controls.Add(new Label { Text = "◢ RX580\\nGAME CENTER", Dock = DockStyle.Fill, ForeColor = red, Font = new Font("Segoe UI", 17, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft },0,0);
        var nav = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        side.Controls.Add(nav,0,1);
        foreach (var item in new[] { "⌂   Ana Sayfa", "▣   Oyunlar", "⚙   Ayarlar", "▥   Performans", "ⓘ   Hakkında" })
        {
            var b = new Button { Text = item, Width = 155, Height = 48, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10,0,0,0), FlatStyle = FlatStyle.Flat, BackColor = item.StartsWith("⌂") ? Color.FromArgb(75,25,32) : Color.FromArgb(17,19,26), ForeColor = Color.White, Margin = new Padding(0,4,0,4) };
            b.FlatAppearance.BorderColor = red; b.FlatAppearance.BorderSize = item.StartsWith("⌂") ? 1 : 0; nav.Controls.Add(b);
        }
        side.Controls.Add(new Label { Text = "RX580 GAME CENTER", Dock = DockStyle.Fill, ForeColor = red, Font = new Font("Segoe UI", 15, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft },0,2);
        side.Controls.Add(new Label { Text = "Kendi oyun dosyaların ve runtime araçların için başlatıcı.", Dock = DockStyle.Fill, ForeColor = muted, TextAlign = ContentAlignment.MiddleLeft },0,3);

        var main = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24,18,24,14), RowCount = 4, ColumnCount = 1, BackColor = bg };
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 112));
        main.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        root.Controls.Add(main,1,0);

        var head = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
        head.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        head.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,150));
        head.RowStyles.Add(new RowStyle(SizeType.Absolute,52));
        head.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        var heading = new Label { Text = "RX580 GAME CENTER", Dock = DockStyle.Fill, Font = new Font("Segoe UI",25,FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };
        head.Controls.Add(heading,0,0); head.SetColumnSpan(heading,2);
        head.Controls.Add(new Label { Text = "Oyunlarını tek yerden yönet ve başlat", Dock = DockStyle.Fill, ForeColor = muted, TextAlign = ContentAlignment.MiddleLeft },0,1);
        head.Controls.Add(new Label { Text = "WINDOWS  •  x64", Dock = DockStyle.Fill, ForeColor = red, TextAlign = ContentAlignment.MiddleRight },1,1);
        main.Controls.Add(head,0,0);

        var stats = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, BackColor = bg };
        for (int i=0;i<4;i++) stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,25));
        AddStat(stats,0,"GPU / EKRAN KARTI",gpu);
        AddStat(stats,1,"CPU / İŞLEMCİ",cpu);
        AddStat(stats,2,"RAM KULLANIMI",ram);
        AddStat(stats,3,"WINDOWS",os);
        main.Controls.Add(stats,0,1);

        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, BackColor = bg, Padding = new Padding(0,12,0,8) };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,40));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,60));
        main.Controls.Add(body,0,2);

        var intro = CardPanel(); intro.Padding = new Padding(20);
        var introLayout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 4, ColumnCount = 1, BackColor = card };
        introLayout.RowStyles.Add(new RowStyle(SizeType.Absolute,38));
        introLayout.RowStyles.Add(new RowStyle(SizeType.Absolute,112));
        introLayout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        introLayout.RowStyles.Add(new RowStyle(SizeType.Absolute,52));
        introLayout.Controls.Add(new Label { Text="OYUN MERKEZİN",Dock=DockStyle.Fill,ForeColor=red,Font=new Font("Segoe UI",13,FontStyle.Bold),TextAlign=ContentAlignment.MiddleLeft },0,0);
        introLayout.Controls.Add(new Label { Text="Donanımını tanı.\\nOyuna hazır ol.",Dock=DockStyle.Fill,ForeColor=Color.White,Font=new Font("Segoe UI",22,FontStyle.Bold),TextAlign=ContentAlignment.MiddleLeft },0,1);
        introLayout.Controls.Add(new Label { Text="Sistem bilgilerin otomatik okunur. Bilgisayarındaki uyumlu runtime dosyasını seçerek çalıştırabilirsin.",Dock=DockStyle.Fill,ForeColor=muted,TextAlign=ContentAlignment.TopLeft },0,2);
        introLayout.Controls.Add(new Label { Text="Not: Bu uygulama oyun veya oyun lisansı içermez.",Dock=DockStyle.Fill,ForeColor=Color.FromArgb(255,190,90),Font=new Font("Segoe UI",9,FontStyle.Bold),TextAlign=ContentAlignment.MiddleLeft },0,3);
        intro.Controls.Add(introLayout); body.Controls.Add(intro,0,0);

        var run = CardPanel(); run.Padding = new Padding(20);
        var runLayout = new TableLayoutPanel { Dock=DockStyle.Fill, RowCount=5, ColumnCount=1, BackColor=card };
        runLayout.RowStyles.Add(new RowStyle(SizeType.Absolute,42));
        runLayout.RowStyles.Add(new RowStyle(SizeType.Absolute,38));
        runLayout.RowStyles.Add(new RowStyle(SizeType.Absolute,54));
        runLayout.RowStyles.Add(new RowStyle(SizeType.Absolute,66));
        runLayout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        runLayout.Controls.Add(new Label { Text="OYUN / RUNTIME BAŞLAT",Dock=DockStyle.Fill,Font=new Font("Segoe UI",15,FontStyle.Bold),TextAlign=ContentAlignment.MiddleLeft },0,0);
        runLayout.Controls.Add(new Label { Text="Bilgisayarındaki .exe, .cmd, .bat veya .ps1 dosyasını seç.",Dock=DockStyle.Fill,ForeColor=muted,TextAlign=ContentAlignment.MiddleLeft },0,1);
        var row = new TableLayoutPanel { Dock=DockStyle.Fill, ColumnCount=2, BackColor=Color.FromArgb(32,35,46), Margin=new Padding(0,3,0,5) };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100)); row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,120));
        pathLabel.Text="Henüz oyun veya runtime seçilmedi"; pathLabel.Dock=DockStyle.Fill; pathLabel.AutoEllipsis=true; pathLabel.TextAlign=ContentAlignment.MiddleLeft; pathLabel.ForeColor=muted; pathLabel.Padding=new Padding(10,0,10,0);
        browse.Text="DOSYA SEÇ"; browse.Dock=DockStyle.Fill; Style(browse,Color.FromArgb(40,43,54)); browse.Click+=(_,_)=>Browse();
        row.Controls.Add(pathLabel,0,0); row.Controls.Add(browse,1,0); runLayout.Controls.Add(row,0,2);
        launch.Text="▶   SEÇİLEN OYUNU / RUNTIME'I BAŞLAT"; launch.Dock=DockStyle.Fill; launch.Font=new Font("Segoe UI",11,FontStyle.Bold); Style(launch,red); launch.Click+=(_,_)=>Launch(); runLayout.Controls.Add(launch,0,3);
        status.Text="●  Hazır — başlatmak için dosya seç."; status.Dock=DockStyle.Fill; status.ForeColor=Color.FromArgb(100,220,130); status.TextAlign=ContentAlignment.MiddleLeft; runLayout.Controls.Add(status,0,4);
        run.Controls.Add(runLayout); body.Controls.Add(run,1,0);

        var foot = new TableLayoutPanel { Dock=DockStyle.Fill, ColumnCount=3, BackColor=bg };
        for(int i=0;i<3;i++) foot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,33.33F));
        AddFoot(foot,0,"Sistem bilgileri • 5 sn'de yenilenir");
        AddFoot(foot,1,"FPS / sıcaklık ölçümü henüz eklenmedi");
        AddFoot(foot,2,"RX580 GAME CENTER  |  Parseliq");
        main.Controls.Add(foot,0,3);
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
        var c = CardPanel(); c.Margin = new Padding(5,2,5,2); c.Padding = new Padding(10,7,10,7);
        var layout = new TableLayoutPanel { Dock=DockStyle.Fill, RowCount=2, ColumnCount=1, BackColor=card };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute,27));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        layout.Controls.Add(new Label { Text=title, Dock=DockStyle.Fill, ForeColor=muted, Font=new Font("Segoe UI",8,FontStyle.Bold), TextAlign=ContentAlignment.MiddleLeft },0,0);
        value.Dock=DockStyle.Fill; value.ForeColor=Color.White; value.Font=new Font("Segoe UI",10,FontStyle.Bold); value.AutoEllipsis=true; value.TextAlign=ContentAlignment.MiddleLeft;
        layout.Controls.Add(value,0,1); c.Controls.Add(layout); p.Controls.Add(c,col,0);
    }
    private static void AddFoot(TableLayoutPanel p, int col, string text) =>
        p.Controls.Add(new Label { Text = text, Dock = DockStyle.Fill, ForeColor = muted, Font = new Font("Segoe UI", 8), TextAlign = col == 2 ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft }, col, 0);
    private static void Style(Button b, Color color)
    {
        b.BackColor = color; b.ForeColor = Color.White; b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderColor = Color.FromArgb(80, 82, 95); b.FlatAppearance.BorderSize = 1; b.Cursor = Cursors.Hand;
    }
}