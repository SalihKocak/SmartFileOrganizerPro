using SmartFileOrganizer.App.Mvvm;

namespace SmartFileOrganizer.App.Localization;

/// <summary>
/// Lightweight localization resource used from XAML via indexer binding:
/// Text="{Binding Source={StaticResource Loc}, Path=[Some.Key]}"
/// 
/// When LanguageCode changes, we raise PropertyChanged("Item[]") so all bindings refresh.
/// </summary>
public sealed class AppLocalization : ObservableObject
{
    private readonly Dictionary<string, (string Tr, string En)> _strings = new(StringComparer.OrdinalIgnoreCase)
    {
        // Main window
        ["Main.Title"] = ("SmartFileOrganizerPro", "SmartFileOrganizerPro"),
        ["Main.LangLabel"] = ("Dil:", "Lang:"),
        ["Main.HowItWorks"] = ("Nasıl Çalışır?", "How it works"),

        ["Main.InputsHeader"] = ("Girdiler", "Inputs"),
        ["Main.TargetFolder"] = ("Hedef klasör:", "Target folder:"),
        ["Main.ConfigFile"] = ("Config dosyası:", "Config file:"),
        ["Main.Browse"] = ("Gözat...", "Browse..."),
        ["Main.EditConfig"] = ("Config Düzenle", "Edit Config"),

        ["Main.DryRun"] = ("Dry Run", "Dry Run"),
        ["Main.Recursive"] = ("Recursive", "Recursive"),
        ["Main.SkipHidden"] = ("Gizli/Sistem dosyalarını atla", "Skip hidden/system"),
        ["Main.PreserveSubfolders"] = ("Alt klasör yapısını koru", "Preserve subfolder structure"),
        ["Main.Mode"] = ("Mod:", "Mode:"),

        ["Main.Preview"] = ("Önizleme", "Preview"),
        ["Main.Start"] = ("Başlat", "Start"),
        ["Main.Cancel"] = ("İptal", "Cancel"),
        ["Main.Undo"] = ("Son Çalıştırmayı Geri Al", "Undo Last Run"),
        ["Main.Export"] = ("Rapor Dışa Aktar", "Export Report"),

        ["Main.PreviewHeader"] = ("Önizleme", "Preview"),
        ["Main.LogsHeader"] = ("Canlı Loglar", "Live Logs"),
        ["Main.Level"] = ("Seviye:", "Level:"),
        ["Main.SummaryHeader"] = ("Özet", "Summary"),

        ["Logs.Col.Time"] = ("Zaman", "Time"),
        ["Logs.Col.Level"] = ("Seviye", "Level"),
        ["Logs.Col.Message"] = ("Mesaj", "Message"),

        ["Main.Col.Source"] = ("Kaynak", "Source"),
        ["Main.Col.Extension"] = ("Uzantı", "Extension"),
        ["Main.Col.Category"] = ("Kategori", "Category"),
        ["Main.Col.Destination"] = ("Hedef", "Destination"),
        ["Main.Col.Status"] = ("Durum", "Status"),
        ["Main.Col.Message"] = ("Mesaj", "Message"),

        ["Main.Sum.Scanned"] = ("Taranan", "Scanned"),
        ["Main.Sum.Planned"] = ("Planlanan", "Planned"),
        ["Main.Sum.Completed"] = ("Taşınan/Kopyalanan", "Moved/Copied"),
        ["Main.Sum.Skipped"] = ("Atlanan", "Skipped"),
        ["Main.Sum.Duplicates"] = ("Çakışmalar", "Duplicates"),
        ["Main.Sum.Errors"] = ("Hatalar", "Errors"),
        ["Main.Sum.Elapsed"] = ("Süre", "Elapsed"),
        ["Main.Sum.RunStatus"] = ("Durum", "Run Status"),

        // Help card
        ["Help.Title"] = ("SmartFileOrganizerPro – Nasıl Çalışır?", "SmartFileOrganizerPro – How it works"),
        ["Help.Close"] = ("Kapat", "Close"),
        ["Help.Body"] = (
            "1) Hedef klasörü seçin\n" +
            "- 'Gözat...' ile organize etmek istediğiniz klasörü seçin.\n\n" +
            "2) Config (kategori/uzantı) dosyasını seçin\n" +
            "- Varsayılan: config/config.json\n" +
            "- Kategori => uzantılar şeklinde çalışır (ör. Images: .png, .jpg).\n" +
            "- Bilinmeyen uzantılar 'Others' kategorisine gider.\n\n" +
            "3) Önizleme\n" +
            "- 'Önizleme' dosyaları tarar ve planı listeler.\n" +
            "- Bu adım dosya sisteminde hiçbir değişiklik yapmaz.\n\n" +
            "4) Başlat\n" +
            "- 'Başlat' planı uygular. Progress bar ve Canlı Loglar paneli güncellenir.\n" +
            "- Dry Run işaretliyse: hiçbir dosya değiştirilmez; sadece simülasyon yapılır.\n" +
            "- Mod: Move (taşı) / Copy (kopyala).\n\n" +
            "5) Çakışma (Duplicate)\n" +
            "- Hedefte aynı isim varsa: name (1).ext, name (2).ext ...\n\n" +
            "6) İptal\n" +
            "- Güvenli şekilde durdurur. Taşınanlar taşınmış kalır; run 'Canceled' olur.\n\n" +
            "7) Geri Al\n" +
            "- Başarılı işlemler transaction log'a yazılır ve tersine çevrilir.\n\n" +
            "8) Rapor\n" +
            "- Son run için JSON + CSV dışa aktarır.\n\n" +
            "İpucu: Config hatalıysa Config Editor ile düzeltebilirsiniz.",
            "1) Choose a target folder\n" +
            "- Click 'Browse...' and pick the folder you want to organize.\n\n" +
            "2) Choose a config (category/extension) file\n" +
            "- Default: config/config.json\n" +
            "- The file maps category => extensions.\n" +
            "- Unknown extensions go to 'Others'.\n\n" +
            "3) Preview\n" +
            "- 'Preview' scans files and generates a plan.\n" +
            "- This step does not modify the filesystem.\n\n" +
            "4) Start\n" +
            "- 'Start' executes the plan. Progress + Live Logs update in real time.\n" +
            "- If Dry Run is checked: nothing is changed (simulation).\n" +
            "- Mode: Move / Copy.\n\n" +
            "5) Duplicates\n" +
            "- If destination exists: name (1).ext, name (2).ext ...\n\n" +
            "6) Cancel\n" +
            "- Stops safely. Already moved files stay moved; run becomes 'Canceled'.\n\n" +
            "7) Undo\n" +
            "- Successful operations are written to a transaction log and reversed.\n\n" +
            "8) Report\n" +
            "- Export JSON + CSV for the last run.\n\n" +
            "Tip: If config is invalid, fix it using the Config Editor."
        ),

        // Dialogs (Main)
        ["Dlg.Preview.Title"] = ("Önizleme", "Preview"),
        ["Dlg.Start.Title"] = ("Başlat", "Start"),
        ["Dlg.Undo.Title"] = ("Geri Al", "Undo"),
        ["Dlg.ConfigError.Title"] = ("Config Hatası", "Config Error"),
        ["Dlg.Info.Title"] = ("Bilgi", "Info"),

        ["Dlg.InvalidTarget"] = ("Lütfen geçerli bir hedef klasör seçin.", "Please select a valid target folder."),
        ["Dlg.NoPlanStart"] = ("Planlanmış öğe bulunamadı. Ayarları kontrol edip tekrar deneyin.", "No planned items found. Please check your settings and try again."),
        ["Dlg.NoFilesPlanned"] =
            ("Planlanacak dosya bulunamadı.\n\nYaygın nedenler:\n- Klasörde sadece alt klasörler vardır; 'Recursive' açın.\n- Dosyalar zaten kategori klasörlerinin içindedir.\n- Config dosyası uzantıları içermiyordur.\n",
             "No files were planned.\n\nCommon reasons:\n- The folder contains only subfolders; enable 'Recursive'.\n- Files are already inside category folders.\n- Config does not include the extensions.\n"),
        ["Dlg.ConfigInvalidAskEdit"] =
            ("Config eksik veya hatalı:\n\n- {0}\n\nŞimdi Config Editor açılsın mı?",
             "Config is missing or invalid:\n\n- {0}\n\nOpen Config Editor now?"),

        ["Dlg.ConfigEditor.Title"] = ("Config Editor", "Config Editor"),
        ["Dlg.ExportReport.Title"] = ("Rapor Dışa Aktar", "Export Report"),

        // Config editor
        ["Cfg.Title"] = ("Config Editor", "Config Editor"),
        ["Cfg.Categories"] = ("Kategoriler", "Categories"),
        ["Cfg.Extensions"] = ("Uzantılar", "Extensions"),
        ["Cfg.Add"] = ("Ekle", "Add"),
        ["Cfg.Remove"] = ("Sil", "Remove"),
        ["Cfg.AddExtension"] = ("Uzantı ekle:", "Add extension:"),
        ["Cfg.Save"] = ("Kaydet", "Save"),
        ["Cfg.Cancel"] = ("İptal", "Cancel"),
        ["Cfg.Tip"] = ("İpucu: Uzantılar kategoriler arasında benzersiz olmalıdır.", "Tip: extensions must be unique across categories."),
        ["Cfg.ErrorTitle"] = ("Config Hatası", "Config Error"),
    };

    private string _languageCode = "TR";

    public string LanguageCode
    {
        get => _languageCode;
        set
        {
            if (SetProperty(ref _languageCode, value))
            {
                // Refresh all indexer bindings.
                RaisePropertyChanged("Item[]");
            }
        }
    }

    public string this[string key]
    {
        get
        {
            if (!_strings.TryGetValue(key, out var pair))
            {
                return key; // fail-safe: show key
            }

            return string.Equals(LanguageCode, "TR", StringComparison.OrdinalIgnoreCase) ? pair.Tr : pair.En;
        }
    }

    public static AppLocalization Current
    {
        get
        {
            var loc = System.Windows.Application.Current.Resources["Loc"] as AppLocalization;
            if (loc is null)
            {
                throw new InvalidOperationException("Localization resource 'Loc' is missing from App.xaml.");
            }
            return loc;
        }
    }
}


