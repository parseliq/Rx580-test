using System.Diagnostics;
using System.Management;

namespace RX580GtaLauncher;

public sealed class MainForm : Form
{
    private readonly Label _systemInfo = new();
    private readonly TextBox _runtimePath = new();
    private readonly Button _browseButton = new();
    private readonly Button _launchButton = new();

    public MainForm()
    {
        Text = "RX580 GAME CENTER";
        Width = 760;
        Height = 520;
        MinimumSize = new Size(680, 460);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(22, 25, 32);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 10F);

        var title = new Label
        {
            Text = "RX580 GAME CENTER",
            Font = new Font("Segoe UI", 21F, FontStyle.Bold),
            ForeColor = Color.FromArgb(255, 145, 50),
            AutoSize = true,
            Location = new Point(26, 22)
        };
        Controls.Add(title);

        _systemInfo.Location = new Point(30, 85);
        _systemInfo.Size = new Size(680, 175);
        _systemInfo.ForeColor = Color.Gainsboro;
        _systemInfo.Text = "Sistem bilgileri yükleniyor...";
        Controls.Add(_systemInfo);

        var runtimeLabel = new Label
        {
            Text = "Çalıştırılacak yerel runtime dosyası (.exe / .cmd / .bat / .ps1):",
            AutoSize = true,
            Location = new Point(30, 285)
        };
        Controls.Add(runtimeLabel);

        _runtimePath.Location = new Point(30, 320);
        _runtimePath.Size = new Size(540, 30);
        _runtimePath.ReadOnly = true;
        Controls.Add(_runtimePath);

        _browseButton.Text = "Dosya Seç";
        _browseButton.Location = new Point(585, 318);
        _browseButton.Size = new Size(125, 34);
        _browseButton.Click += (_, _) => BrowseRuntime();
        Controls.Add(_browseButton);

        _launchButton.Text = "RUNTIME'I BAŞLAT";
        _launchButton.Location = new Point(30, 375);
        _launchButton.Size = new Size(680, 48);
        _launchButton.BackColor = Color.FromArgb(190, 82, 28);
        _launchButton.ForeColor = Color.White;
        _launchButton.FlatStyle = FlatStyle.Flat;
        _launchButton.Click += (_, _) => LaunchRuntime();
        Controls.Add(_launchButton);

        var note = new Label
        {
            Text = "Not: Bu uygulama oyun veya uyumluluk dosyası içermez. Yalnızca seçtiğiniz yerel aracı başlatır.",
            Location = new Point(30, 445),
            Size = new Size(680, 35),
            ForeColor = Color.Silver
        };
        Controls.Add(note);

        Shown += (_, _) => LoadSystemInfo();
    }

    private void LoadSystemInfo()
    {
        var gpu = QueryWmi("Win32_VideoController", "Name");
        var cpu = QueryWmi("Win32_Processor", "Name");
        var os = QueryWmi("Win32_OperatingSystem", "Caption");
        var memory = QueryTotalMemoryGb();

        _systemInfo.Text =
            $"Ekran kartı: {gpu}\n" +
            $"İşlemci: {cpu}\n" +
            $"RAM: {memory:0.#} GB\n" +
            $"İşletim sistemi: {os}\n\n" +
            (memory < 32
                ? "Uyarı: Bazı deneysel GTA VI topluluk kurulumları 32 GB RAM önermektedir. Sayfalama dosyası ihtiyacı artırabilir."
                : "Sistem bilgileri algılandı.");
    }

    private static string QueryWmi(string className, string propertyName)
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                $"SELECT {propertyName} FROM {className}");
            foreach (ManagementObject item in searcher.Get())
            {
                var value = item[propertyName]?.ToString();
                if (!string.IsNullOrWhiteSpace(value))
                    return value;
            }
        }
        catch { }
        return "Algılanamadı";
    }

    private static double QueryTotalMemoryGb()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT TotalPhysicalMemory FROM Win32_ComputerSystem");
            foreach (ManagementObject item in searcher.Get())
            {
                if (ulong.TryParse(item["TotalPhysicalMemory"]?.ToString(), out var bytes))
                    return bytes / 1024d / 1024d / 1024d;
            }
        }
        catch { }
        return 0;
    }

    private void BrowseRuntime()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Runtime dosyasını seç",
            Filter = "Çalıştırılabilir dosyalar|*.exe;*.cmd;*.bat;*.ps1|Tüm dosyalar|*.*",
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
            _runtimePath.Text = dialog.FileName;
    }

    private void LaunchRuntime()
    {
        var path = _runtimePath.Text.Trim();
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            MessageBox.Show(this, "Önce geçerli bir runtime dosyası seç.", "Dosya gerekli",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            var extension = Path.GetExtension(path).ToLowerInvariant();
            ProcessStartInfo startInfo;

            if (extension == ".ps1")
            {
                startInfo = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = $"-NoProfile -ExecutionPolicy Bypass -File \"{path}\"",
                    WorkingDirectory = Path.GetDirectoryName(path) ?? Environment.CurrentDirectory,
                    UseShellExecute = false
                };
            }
            else
            {
                startInfo = new ProcessStartInfo
                {
                    FileName = path,
                    WorkingDirectory = Path.GetDirectoryName(path) ?? Environment.CurrentDirectory,
                    UseShellExecute = true
                };
            }

            Process.Start(startInfo);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Başlatma hatası: {ex.Message}", "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
