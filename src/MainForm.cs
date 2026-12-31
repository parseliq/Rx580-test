using System.Diagnostics;
using System.Management;
using System.Text.Json;
using LibreHardwareMonitor.Hardware;

namespace RX580GtaLauncher;

public sealed class MainForm : Form
{
    private static readonly Color Bg = Color.FromArgb(13, 15, 21);
    private static readonly Color Side = Color.FromArgb(17, 19, 26);
    private static readonly Color Card = Color.FromArgb(25, 28, 37);
    private static readonly Color Red = Color.FromArgb(255, 55, 72);
    private static readonly Color AccentDark = Color.FromArgb(62, 24, 32);
    private static readonly Color Border = Color.FromArgb(45, 49, 62);
    private static readonly Color Muted = Color.FromArgb(160, 166, 180);
    private readonly string dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Parseliq", "Rx580GameCenter");
    private readonly string gamesFile;
    private readonly List<GameEntry> games = new();
    private readonly ListView gameList = new();
    private readonly Label gpuValue = ValueLabel(), cpuValue = ValueLabel(), ramValue = ValueLabel(), windowsValue = ValueLabel();
    private readonly Label performanceText = new() { Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Segoe UI", 12), Padding = new Padding(18) };
    private readonly Label homeStatus = new() { Dock = DockStyle.Fill, ForeColor = Color.LightGreen, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Label selectedPath = new() { Dock = DockStyle.Fill, ForeColor = Muted, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly TabControl pages = new() { Dock = DockStyle.Fill, Appearance = TabAppearance.FlatButtons, ItemSize = new Size(0, 1), SizeMode = TabSizeMode.Fixed };
    private readonly System.Windows.Forms.Timer refreshTimer = new();
    private string? pendingPath;
    private bool autoRefresh = true;
    private Computer? sensorComputer;
    private string sensorReadout = "Sensörler başlatılıyor...";

    public MainForm()
    {
        gamesFile = Path.Combine(dataDir, "games.json");
        Directory.CreateDirectory(dataDir);
        LoadGames();
        Text = "PARSELIQ | RX580 GAME CENTER";
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96F, 96F);
        Size = new Size(1440, 900);
        MinimumSize = new Size(1100, 760);
        WindowState = FormWindowState.Maximized;
        BackColor = Bg;
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);
        BuildShell();
        refreshTimer.Interval = 5000;
        refreshTimer.Tick += (_, _) => { if (autoRefresh) RefreshSystemInfo(); };
        Shown += (_, _) => RefreshSystemInfo();
        refreshTimer.Start();
        FormClosed += (_, _) => { refreshTimer.Dispose(); try { sensorComputer?.Close(); } catch { } sensorComputer = null; };
    }

    private void BuildShell()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Bg };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 248));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(root);

        var sidebar = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Side, Padding = new Padding(18, 20, 14, 16), RowCount = 3 };
        sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, 112));
        sidebar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        root.Controls.Add(sidebar, 0, 0);
        sidebar.Controls.Add(new Label { Text = "◢ PARSELIQ\nGAME CENTER", Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Segoe UI", 18, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);

        var nav = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        sidebar.Controls.Add(nav, 0, 1);
        string[] names = { "⌂   Ana Sayfa", "▣   Oyun Kütüphanesi", "◈   GTA 6 MODS", "▥   Performans", "⚙   Ayarlar", "ⓘ   Hakkında" };
        for (int i = 0; i < names.Length; i++)
        {
            int index = i;
            var button = new Button { Text = names[i], Width = 208, Height = 50, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(14, 0, 0, 0), Margin = new Padding(0, 5, 0, 5), FlatStyle = FlatStyle.Flat, BackColor = i == 0 ? AccentDark : Side, ForeColor = i == 0 ? Red : Color.FromArgb(215, 218, 226), Cursor = Cursors.Hand, Font = new Font("Segoe UI Semibold", 9.5F) };
            button.FlatAppearance.BorderColor = Red;
            button.FlatAppearance.BorderSize = i == 0 ? 1 : 0;
            button.Click += (_, _) => { pages.SelectedIndex = index; MarkNav(nav, index); };
            nav.Controls.Add(button);
        }
        sidebar.Controls.Add(new Label { Text = "Windows x64  •  v1.0", Dock = DockStyle.Fill, ForeColor = Muted, TextAlign = ContentAlignment.MiddleLeft }, 0, 2);

        var content = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(28, 22, 28, 22), RowCount = 2, BackColor = Bg };
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.Controls.Add(content, 1, 0);
        var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        header.Controls.Add(new Label { Text = "RX580 GAME CENTER", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 25, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        header.Controls.Add(new Label { Text = "PARSELIQ", Dock = DockStyle.Fill, ForeColor = Red, Font = new Font("Segoe UI", 12, FontStyle.Bold), TextAlign = ContentAlignment.MiddleRight }, 1, 0);
        content.Controls.Add(header, 0, 0);

        pages.TabPages.Add(BuildHomePage());
        pages.TabPages.Add(BuildGamesPage());
        pages.TabPages.Add(BuildModsPage());
        pages.TabPages.Add(BuildPerformancePage());
        pages.TabPages.Add(BuildSettingsPage());
        pages.TabPages.Add(BuildAboutPage());
        content.Controls.Add(pages, 0, 1);
    }

    private static void MarkNav(FlowLayoutPanel nav, int selected)
    {
        for (int i = 0; i < nav.Controls.Count; i++)
        {
            var b = (Button)nav.Controls[i];
            b.BackColor = i == selected ? AccentDark : Side;
            b.ForeColor = i == selected ? Red : Color.FromArgb(215, 218, 226);
            b.FlatAppearance.BorderSize = i == selected ? 1 : 0;
        }
    }

    private TabPage NewPage(string title)
    {
        var page = new TabPage(title) { BackColor = Bg, Padding = new Padding(2) };
        return page;
    }

    private TabPage BuildHomePage()
    {
        var page = NewPage("Ana Sayfa");
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1 };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 132));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        var stats = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4 };
        for (int i = 0; i < 4; i++) stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        AddStat(stats, 0, "EKRAN KARTI", gpuValue);
        AddStat(stats, 1, "İŞLEMCİ", cpuValue);
        AddStat(stats, 2, "RAM KULLANIMI", ramValue);
        AddStat(stats, 3, "İŞLETİM SİSTEMİ", windowsValue);
        layout.Controls.Add(stats, 0, 0);

        var middle = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
        middle.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
        middle.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));
        var welcome = MakeCard();
        welcome.Controls.Add(new Label { Text = "OYUN MERKEZİN\n\nOyunlarını tek yerden yönet.\nDonanımını takip et ve hızlıca başlat.", Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Segoe UI", 18, FontStyle.Bold), Padding = new Padding(18) });
        middle.Controls.Add(welcome, 0, 0);
        var quick = MakeCard();
        var q = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(18), RowCount = 4 };
        q.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        q.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        q.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        q.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        q.Controls.Add(new Label { Text = "HIZLI BAŞLAT", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 14, FontStyle.Bold) }, 0, 0);
        q.Controls.Add(selectedPath, 0, 1);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill };
        var choose = MakeButton("OYUN DOSYASI EKLE", Red);
        choose.Click += (_, _) => AddGame();
        var run = MakeButton("SEÇİLİ DOSYAYI ÇALIŞTIR", Color.FromArgb(48, 52, 65));
        run.Click += (_, _) => LaunchPending();
        actions.Controls.Add(choose); actions.Controls.Add(run);
        q.Controls.Add(actions, 0, 2);
        q.Controls.Add(homeStatus, 0, 3);
        quick.Controls.Add(q); middle.Controls.Add(quick, 1, 0);
        layout.Controls.Add(middle, 0, 1);
        layout.Controls.Add(new Label { Text = "Sistem bilgileri 5 saniyede bir yenilenir  •  FPS ve sıcaklık ölçümü bu sürümde sunulmaz.", Dock = DockStyle.Fill, ForeColor = Muted, TextAlign = ContentAlignment.MiddleLeft }, 0, 2);
        page.Controls.Add(layout);
        return page;
    }

    private TabPage BuildGamesPage()
    {
        var page = NewPage("Oyunlar");
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3 };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        var top = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 190));
        top.Controls.Add(new Label { Text = "OYUN KÜTÜPHANESİ", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 17, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        var add = MakeButton("+ OYUN EKLE", Red); add.Dock = DockStyle.Fill; add.Click += (_, _) => AddGame();
        top.Controls.Add(add, 1, 0); layout.Controls.Add(top, 0, 0);

        gameList.Dock = DockStyle.Fill;
        gameList.View = View.Details;
        gameList.FullRowSelect = true;
        gameList.MultiSelect = false;
        gameList.HideSelection = false;
        gameList.BackColor = Card;
        gameList.ForeColor = Color.White;
        gameList.BorderStyle = BorderStyle.None;
        gameList.Columns.Add("Oyun adı", 230);
        gameList.Columns.Add("Dosya yolu", 560);
        gameList.Columns.Add("Durum", 100);
        gameList.SelectedIndexChanged += (_, _) => { if (gameList.SelectedItems.Count > 0) selectedPath.Text = gameList.SelectedItems[0].SubItems[1].Text; };
        gameList.DoubleClick += (_, _) => LaunchSelectedGame();
        layout.Controls.Add(gameList, 0, 1);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 8, 0, 0) };
        var start = MakeButton("▶  BAŞLAT", Red); start.Click += (_, _) => LaunchSelectedGame();
        var remove = MakeButton("KÜTÜPHANEDEN KALDIR", Color.FromArgb(48, 52, 65)); remove.Click += (_, _) => RemoveSelectedGame();
        var refresh = MakeButton("LİSTEYİ YENİLE", Color.FromArgb(48, 52, 65)); refresh.Click += (_, _) => RefreshGameList();
        buttons.Controls.Add(start); buttons.Controls.Add(remove); buttons.Controls.Add(refresh);
        layout.Controls.Add(buttons, 0, 2);
        page.Controls.Add(layout);
        RefreshGameList();
        return page;
    }

    private TabPage BuildModsPage()
    {
        var page = NewPage("GTA 6 Mods");
        page.Controls.Add(new Gta6ModsPage());
        return page;
    }

    private TabPage BuildPerformancePage()
    {
        var page = NewPage("Performans");
        var card = MakeCard();
        card.Dock = DockStyle.Fill;
        performanceText.Text = "Donanım verileri yükleniyor...";
        card.Controls.Add(performanceText);
        page.Controls.Add(card);
        return page;
    }

    private TabPage BuildSettingsPage()
    {
        var page = NewPage("Ayarlar");
        var card = MakeCard(); card.Dock = DockStyle.Top; card.Height = 260; card.Padding = new Padding(22);
        var layout = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        layout.Controls.Add(new Label { Text = "UYGULAMA AYARLARI", Font = new Font("Segoe UI", 17, FontStyle.Bold), ForeColor = Color.White, AutoSize = true, Margin = new Padding(0, 0, 0, 18) });
        var auto = new CheckBox { Text = "Sistem bilgilerini 5 saniyede bir otomatik yenile", Checked = true, ForeColor = Color.White, AutoSize = true };
        auto.CheckedChanged += (_, _) => autoRefresh = auto.Checked;
        layout.Controls.Add(auto);
        layout.Controls.Add(new Label { Text = "Oyun listen kullanıcı profilinde saklanır:\n" + gamesFile, ForeColor = Muted, AutoSize = true, Margin = new Padding(0, 18, 0, 0) });
        var rescan = MakeButton("OYUN LİSTESİNİ YENİDEN YÜKLE", Color.FromArgb(48, 52, 65));
        rescan.Margin = new Padding(0, 18, 0, 0); rescan.Click += (_, _) => { LoadGames(); RefreshGameList(); };
        layout.Controls.Add(rescan);
        card.Controls.Add(layout); page.Controls.Add(card);
        return page;
    }

    private TabPage BuildAboutPage()
    {
        var page = NewPage("Hakkında");
        var card = MakeCard(); card.Dock = DockStyle.Fill; card.Padding = new Padding(24);
        card.Controls.Add(new Label { Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Segoe UI", 12), Text = "PARSELIQ RX580 GAME CENTER\n\nWindows için yerel oyun kütüphanesi ve başlatıcı.\n\n• Oyun dosyalarını kendi bilgisayarından eklersin.\n• Oyunlar ve lisanslar bu uygulamayla birlikte gelmez.\n• Uygulama oyun uyumluluğu veya FPS garantisi vermez.\n• Sıcaklık ve FPS ölçümü henüz etkin değildir.\n\nSürüm: 1.0" });
        page.Controls.Add(card);
        return page;
    }

    private void RefreshSystemInfo()
    {
        RefreshHardwareSensors();
        gpuValue.Text = ReadGpuNames();
        cpuValue.Text = ReadWmi("Win32_Processor", "Name");
        windowsValue.Text = ReadWmi("Win32_OperatingSystem", "Caption");
        try
        {
            using var q = new ManagementObjectSearcher("SELECT TotalVisibleMemorySize, FreePhysicalMemory FROM Win32_OperatingSystem");
            foreach (ManagementObject m in q.Get())
            {
                double total = Convert.ToDouble(m["TotalVisibleMemorySize"]) / 1048576d;
                double free = Convert.ToDouble(m["FreePhysicalMemory"]) / 1048576d;
                ramValue.Text = $"{total - free:0.0} / {total:0.0} GB";
                break;
            }
        }
        catch { ramValue.Text = "Okunamadı"; }

        performanceText.Text = $"EKRAN KARTI\n{gpuValue.Text}\n\nİŞLEMCİ\n{cpuValue.Text}\n\nRAM\n{ramValue.Text}\n\nİŞLETİM SİSTEMİ\n{windowsValue.Text}\n\nÇALIŞAN İŞLEMLER\n{Process.GetProcesses().Length}\n\nSensör durumu\n{sensorReadout}\n\nNot: FPS sayacı oyun bazında ayrıca entegrasyon gerektirir; burada sahte FPS gösterilmez.";
    }

    private void RefreshHardwareSensors()
    {
        try
        {
            if (sensorComputer == null)
            {
                sensorComputer = new Computer { IsCpuEnabled = true, IsGpuEnabled = true };
                sensorComputer.Open();
            }

            var readings = new List<string>();
            foreach (var hardware in sensorComputer.Hardware)
                CollectSensorReadings(hardware, readings);

            sensorReadout = readings.Count == 0
                ? "Bu bilgisayarda sıcaklık sensörü sürücü tarafından sunulmadı."
                : string.Join("\n", readings);
        }
        catch (Exception ex)
        {
            sensorReadout = "Sensör erişimi yok: " + ex.Message;
            try { sensorComputer?.Close(); } catch { }
            sensorComputer = null;
        }
    }

    private static void CollectSensorReadings(IHardware hardware, List<string> readings)
    {
        try
        {
            hardware.Update();
            foreach (var sensor in hardware.Sensors)
            {
                if (sensor.Value is not float value) continue;
                if (sensor.SensorType == SensorType.Temperature)
                    readings.Add($"{hardware.Name} • {sensor.Name}: {value:0.0} °C");
                else if (sensor.SensorType == SensorType.Load &&
                         (hardware.HardwareType == HardwareType.GpuAmd ||
                          hardware.HardwareType == HardwareType.GpuNvidia ||
                          hardware.HardwareType == HardwareType.Cpu) &&
                         (sensor.Name.Contains("Core", StringComparison.OrdinalIgnoreCase) ||
                          sensor.Name.Contains("GPU", StringComparison.OrdinalIgnoreCase) ||
                          sensor.Name.Contains("CPU", StringComparison.OrdinalIgnoreCase) ||
                          sensor.Name.Contains("Total", StringComparison.OrdinalIgnoreCase)))
                    readings.Add($"{hardware.Name} • {sensor.Name}: {value:0}%");
            }
            foreach (var child in hardware.SubHardware) CollectSensorReadings(child, readings);
        }
        catch { }
    }

    private static string ReadGpuNames()
    {
        try
        {
            using var q = new ManagementObjectSearcher(
                "SELECT Name, Status FROM Win32_VideoController");
            var names = new List<string>();
            foreach (ManagementObject m in q.Get())
            {
                var name = m["Name"]?.ToString();
                if (!string.IsNullOrWhiteSpace(name) &&
                    !names.Contains(name, StringComparer.OrdinalIgnoreCase))
                    names.Add(name.Trim());
            }

            return names.Count == 0
                ? "Ekran kartı algılanamadı"
                : string.Join(" / ", names);
        }
        catch (Exception ex)
        {
            return "Ekran kartı okunamadı: " + ex.Message;
        }
    }

    private static string ReadWmi(string cls, string prop)
    {
        try
        {
            using var q = new ManagementObjectSearcher($"SELECT {prop} FROM {cls}");
            foreach (ManagementObject m in q.Get())
                if (m[prop] is object value && !string.IsNullOrWhiteSpace(value.ToString())) return value.ToString()!;
        }
        catch { }
        return "Algılanamadı";
    }

    private void AddGame()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Oyun veya başlatıcı dosyasını seç",
            Filter = "Çalıştırılabilir dosyalar|*.exe;*.cmd;*.bat;*.ps1|Tüm dosyalar|*.*",
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        if (games.Any(g => string.Equals(g.Path, dialog.FileName, StringComparison.OrdinalIgnoreCase)))
        {
            MessageBox.Show(this, "Bu dosya kütüphanede zaten kayıtlı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        games.Add(new GameEntry { Name = Path.GetFileNameWithoutExtension(dialog.FileName), Path = dialog.FileName });
        SaveGames();
        RefreshGameList();
        pendingPath = dialog.FileName;
        selectedPath.Text = pendingPath;
        homeStatus.Text = "Oyun kütüphaneye eklendi.";
    }

    private void RemoveSelectedGame()
    {
        if (gameList.SelectedItems.Count == 0) return;
        int index = (int)gameList.SelectedItems[0].Tag!;
        if (index < 0 || index >= games.Count) return;
        games.RemoveAt(index);
        SaveGames();
        RefreshGameList();
    }

    private void RefreshGameList()
    {
        gameList.BeginUpdate();
        gameList.Items.Clear();
        for (int i = 0; i < games.Count; i++)
        {
            var g = games[i];
            var item = new ListViewItem(g.Name) { Tag = i };
            item.SubItems.Add(g.Path);
            item.SubItems.Add(File.Exists(g.Path) ? "Hazır" : "Dosya yok");
            gameList.Items.Add(item);
        }
        gameList.EndUpdate();
    }

    private void LaunchSelectedGame()
    {
        if (gameList.SelectedItems.Count == 0)
        {
            MessageBox.Show(this, "Önce kütüphaneden bir oyun seç.", "Oyun seçilmedi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        int index = (int)gameList.SelectedItems[0].Tag!;
        if (index >= 0 && index < games.Count) LaunchFile(games[index].Path);
    }

    private void LaunchPending()
    {
        if (string.IsNullOrWhiteSpace(pendingPath))
        {
            MessageBox.Show(this, "Önce bir oyun dosyası ekle.", "Dosya seçilmedi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        LaunchFile(pendingPath);
    }

    private void LaunchFile(string file)
    {
        if (!File.Exists(file))
        {
            MessageBox.Show(this, "Dosya bulunamadı. Oyunu kütüphaneden kaldırıp doğru dosyayı yeniden ekleyebilirsin.", "Dosya bulunamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        try
        {
            string ext = Path.GetExtension(file).ToLowerInvariant();
            var info = ext switch
            {
                ".ps1" => new ProcessStartInfo("powershell.exe", $"-NoProfile -ExecutionPolicy Bypass -File \"{file}\"") { WorkingDirectory = Path.GetDirectoryName(file)!, UseShellExecute = true },
                ".cmd" or ".bat" => new ProcessStartInfo("cmd.exe", $"/c \"\"{file}\"\"") { WorkingDirectory = Path.GetDirectoryName(file)!, UseShellExecute = true },
                _ => new ProcessStartInfo(file) { WorkingDirectory = Path.GetDirectoryName(file)!, UseShellExecute = true }
            };
            Process.Start(info);
            homeStatus.Text = "Başlatma isteği Windows'a gönderildi.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Dosya başlatılamadı:\n" + ex.Message, "Başlatma hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void LoadGames()
    {
        try
        {
            if (!File.Exists(gamesFile)) return;
            var loaded = JsonSerializer.Deserialize<List<GameEntry>>(File.ReadAllText(gamesFile));
            if (loaded != null) { games.Clear(); games.AddRange(loaded.Where(g => !string.IsNullOrWhiteSpace(g.Name) && !string.IsNullOrWhiteSpace(g.Path))); }
        }
        catch
        {
            MessageBox.Show(this, "Oyun listesi okunamadı. Yeni liste oluşturulacak.", "Veri uyarısı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void SaveGames()
    {
        try
        {
            Directory.CreateDirectory(dataDir);
            File.WriteAllText(gamesFile, JsonSerializer.Serialize(games, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Oyun listesi kaydedilemedi:\n" + ex.Message, "Kayıt hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static Panel MakeCard() => new() { Dock = DockStyle.Fill, BackColor = Card, Margin = new Padding(8), Padding = new Padding(2), BorderStyle = BorderStyle.FixedSingle };
    private static Label ValueLabel() => new()
    {
        Dock = DockStyle.Fill,
        ForeColor = Color.White,
        Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
        AutoEllipsis = true,
        UseCompatibleTextRendering = true,
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(0, 4, 0, 4)
    };
    private static void AddStat(TableLayoutPanel parent, int column, string title, Label value)
    {
        var panel = MakeCard(); panel.Padding = new Padding(10, 7, 10, 7);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, BackColor = Card };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(new Label { Text = title, Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Segoe UI", 8, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        layout.Controls.Add(value, 0, 1);
        panel.Controls.Add(layout);
        parent.Controls.Add(panel, column, 0);
    }
    private static Button MakeButton(string text, Color color)
    {
        var button = new Button { Text = text, Height = 42, AutoSize = true, MinimumSize = new Size(150, 42), BackColor = color, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Font = new Font("Segoe UI", 9, FontStyle.Bold), Margin = new Padding(4) };
        button.FlatAppearance.BorderColor = Color.FromArgb(75, 78, 92);
        button.FlatAppearance.BorderSize = 1;
        return button;
    }

    private sealed class GameEntry
    {
        public string Name { get; set; } = "";
        public string Path { get; set; } = "";
    }
}
