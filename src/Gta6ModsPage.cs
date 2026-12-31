using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace RX580GtaLauncher;

public sealed class Gta6ModsPage : UserControl
{
    private static readonly Color Bg = Color.FromArgb(13, 15, 21);
    private static readonly Color Card = Color.FromArgb(25, 28, 37);
    private static readonly Color Red = Color.FromArgb(255, 55, 72);
    private static readonly Color Muted = Color.FromArgb(160, 166, 180);
    private readonly string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Parseliq", "Rx580GameCenter", "GTA6");
    private readonly string archiveDir;
    private readonly string dataFile;
    private readonly List<ModRecord> mods = new();
    private readonly ListView list = new();
    private readonly Label summary = new() { Dock = DockStyle.Fill, ForeColor = Muted, TextAlign = ContentAlignment.MiddleLeft };
    private readonly ComboBox categoryFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
    private readonly TextBox search = new() { Width = 220, PlaceholderText = "Mod adı ara..." };

    public Gta6ModsPage()
    {
        archiveDir = Path.Combine(root, "ModArsivi");
        dataFile = Path.Combine(root, "mods.json");
        Directory.CreateDirectory(archiveDir);
        Dock = DockStyle.Fill;
        BackColor = Bg;
        BuildUi();
        LoadRecords();
        RefreshList();
    }

    private void BuildUi()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Bg, RowCount = 4, Padding = new Padding(8) };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 94));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        Controls.Add(layout);

        var intro = new Panel { Dock = DockStyle.Fill, BackColor = Card, Padding = new Padding(18), Margin = new Padding(4) };
        intro.Controls.Add(new Label { Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Segoe UI", 16, FontStyle.Bold), Text = "GTA 6  /  MOD YÖNETİMİ\nMod arşivini düzenle, sürümleri ve dosyaları takip et." });
        layout.Controls.Add(intro, 0, 0);

        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 7, 0, 0) };
        var add = MakeButton("+ MOD ARŞİVİ EKLE", Red);
        add.Click += (_, _) => AddArchives();
        var openFolder = MakeButton("ARŞİV KLASÖRÜ", Color.FromArgb(48, 52, 65));
        openFolder.Click += (_, _) => OpenFolder();
        var remove = MakeButton("KAYDI KALDIR", Color.FromArgb(48, 52, 65));
        remove.Click += (_, _) => RemoveSelected();
        toolbar.Controls.Add(add); toolbar.Controls.Add(openFolder); toolbar.Controls.Add(remove);
        categoryFilter.Items.AddRange(new object[] { "Tüm kategoriler", "Grafik", "Araç / Script", "Oynanış", "Araç / Taşıt", "Ses", "Arayüz", "Diğer" });
        categoryFilter.SelectedIndex = 0;
        categoryFilter.SelectedIndexChanged += (_, _) => RefreshList();
        search.TextChanged += (_, _) => RefreshList();
        toolbar.Controls.Add(categoryFilter); toolbar.Controls.Add(search);
        layout.Controls.Add(toolbar, 0, 1);

        list.Dock = DockStyle.Fill;
        list.View = View.Details;
        list.FullRowSelect = true;
        list.MultiSelect = false;
        list.HideSelection = false;
        list.BackColor = Card;
        list.ForeColor = Color.White;
        list.BorderStyle = BorderStyle.None;
        list.Columns.Add("Mod adı", 210);
        list.Columns.Add("Kategori", 130);
        list.Columns.Add("Arşiv", 100);
        list.Columns.Add("Boyut", 95);
        list.Columns.Add("Dosya kontrolü", 160);
        list.Columns.Add("Eklenme", 130);
        list.DoubleClick += (_, _) => OpenSelectedArchive();
        layout.Controls.Add(list, 0, 2);
        layout.Controls.Add(summary, 0, 3);

        var hint = new Label { Dock = DockStyle.Bottom, Height = 52, ForeColor = Color.FromArgb(255, 205, 120), TextAlign = ContentAlignment.MiddleLeft,
            Text = "ÖNEMLİ: GTA 6 PC sürümü ve doğrulanmış mod klasörü olmadan otomatik kurulum kapalıdır. Bu sürüm arşivleme ve kontrol yapar." };
        intro.Controls.Add(hint);
        hint.BringToFront();
    }

    private void AddArchives()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "GTA 6 mod arşivlerini seç",
            Filter = "Mod arşivleri|*.zip;*.7z;*.rar|Tüm dosyalar|*.*",
            Multiselect = true,
            CheckFileExists = true
        };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;

        int added = 0;
        foreach (var source in dialog.FileNames)
        {
            try
            {
                string hash = ComputeHash(source);
                if (mods.Any(m => m.Sha256 == hash)) continue;
                string destination = Path.Combine(archiveDir, Path.GetFileName(source));
                if (File.Exists(destination))
                    destination = Path.Combine(archiveDir, $"{Path.GetFileNameWithoutExtension(source)}_{DateTime.Now:yyyyMMdd_HHmmss}{Path.GetExtension(source)}");
                File.Copy(source, destination);
                var info = new FileInfo(destination);
                var record = new ModRecord
                {
                    Id = Guid.NewGuid().ToString("N"),
                    Name = Path.GetFileNameWithoutExtension(source),
                    Category = "Diğer",
                    ArchivePath = destination,
                    Size = info.Length,
                    Sha256 = hash,
                    AddedAt = DateTime.Now,
                    Format = info.Extension.TrimStart('.').ToUpperInvariant()
                };
                if (string.Equals(info.Extension, ".zip", StringComparison.OrdinalIgnoreCase))
                    InspectZip(destination, record);
                mods.Add(record);
                added++;
            }
            catch (Exception ex)
            {
                MessageBox.Show(FindForm(), $"Dosya eklenemedi:\n{source}\n\n{ex.Message}", "Mod arşivi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        SaveRecords();
        RefreshList();
        MessageBox.Show(FindForm(), $"{added} mod arşivi eklendi.", "Parseliq Mods", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private static void InspectZip(string path, ModRecord record)
    {
        using var zip = ZipFile.OpenRead(path);
        record.FileCount = zip.Entries.Count;
        record.UnsafeEntries = zip.Entries.Count(e =>
        {
            string normalized = e.FullName.Replace('\\\\', '/');
            return normalized.StartsWith("/", StringComparison.Ordinal) ||
                   normalized.Split('/').Any(part => part == "..") ||
                   (normalized.Length > 1 && normalized[1] == ':');
        });
        record.Inspection = record.UnsafeEntries > 0 ? "Şüpheli yol bulundu" : $"{record.FileCount} dosya tarandı";
    }

    private void RemoveSelected()
    {
        if (list.SelectedItems.Count == 0) return;
        var record = list.SelectedItems[0].Tag as ModRecord;
        if (record == null) return;
        if (MessageBox.Show(FindForm(), $"'{record.Name}' kaydı ve arşiv dosyası silinsin mi?", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        try { if (File.Exists(record.ArchivePath)) File.Delete(record.ArchivePath); } catch { }
        mods.RemoveAll(m => m.Id == record.Id);
        SaveRecords();
        RefreshList();
    }

    private void OpenSelectedArchive()
    {
        if (list.SelectedItems.Count == 0) return;
        if (list.SelectedItems[0].Tag is not ModRecord record || !File.Exists(record.ArchivePath)) return;
        Process.Start(new ProcessStartInfo(record.ArchivePath) { UseShellExecute = true });
    }

    private void OpenFolder()
    {
        Directory.CreateDirectory(archiveDir);
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{archiveDir}\"") { UseShellExecute = true });
    }

    private void RefreshList()
    {
        if (list.IsDisposed) return;
        list.BeginUpdate();
        list.Items.Clear();
        string selectedCategory = categoryFilter.SelectedItem?.ToString() ?? "Tüm kategoriler";
        string term = search.Text.Trim();
        foreach (var mod in mods.Where(m =>
            (selectedCategory == "Tüm kategoriler" || m.Category == selectedCategory) &&
            (term.Length == 0 || m.Name.Contains(term, StringComparison.OrdinalIgnoreCase))))
        {
            var item = new ListViewItem(mod.Name) { Tag = mod };
            item.SubItems.Add(mod.Category);
            item.SubItems.Add(mod.Format);
            item.SubItems.Add(FormatSize(mod.Size));
            item.SubItems.Add(mod.Inspection);
            item.SubItems.Add(mod.AddedAt.ToString("dd.MM.yyyy HH:mm"));
            list.Items.Add(item);
        }
        list.EndUpdate();
        summary.Text = $"Toplam {mods.Count} arşiv  •  {mods.Sum(m => m.FileCount)} ZIP girdisi incelendi  •  Arşiv konumu: {archiveDir}";
    }

    private void LoadRecords()
    {
        try
        {
            if (!File.Exists(dataFile)) return;
            var loaded = JsonSerializer.Deserialize<List<ModRecord>>(File.ReadAllText(dataFile));
            if (loaded != null) mods.AddRange(loaded.Where(m => !string.IsNullOrWhiteSpace(m.Id) && !string.IsNullOrWhiteSpace(m.ArchivePath)));
        }
        catch { MessageBox.Show(FindForm(), "Mod listesi okunamadı. Arşiv dosyaları korunuyor.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private void SaveRecords()
    {
        Directory.CreateDirectory(root);
        File.WriteAllText(dataFile, JsonSerializer.Serialize(mods, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static string ComputeHash(string file)
    {
        using var stream = File.OpenRead(file);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    private static string FormatSize(long bytes) => bytes switch
    {
        >= 1073741824 => $"{bytes / 1073741824d:0.00} GB",
        >= 1048576 => $"{bytes / 1048576d:0.0} MB",
        >= 1024 => $"{bytes / 1024d:0.0} KB",
        _ => $"{bytes} B"
    };

    private static Button MakeButton(string text, Color color) => new()
    {
        Text = text, Height = 42, AutoSize = true, MinimumSize = new Size(145, 42),
        BackColor = color, ForeColor = Color.White, FlatStyle = FlatStyle.Flat,
        Cursor = Cursors.Hand, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
        Margin = new Padding(4)
    };

    private sealed class ModRecord
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string Category { get; set; } = "Diğer";
        public string ArchivePath { get; set; } = "";
        public string Format { get; set; } = "";
        public long Size { get; set; }
        public string Sha256 { get; set; } = "";
        public DateTime AddedAt { get; set; }
        public int FileCount { get; set; }
        public int UnsafeEntries { get; set; }
        public string Inspection { get; set; } = "Henüz incelenmedi";
    }
}