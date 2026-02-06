# SmartFileOrganizerPro

Windows desktop app (WPF, .NET 9) that **previews** and then **organizes** files into category folders based on extension mapping, with **async progress**, **live logs**, **cancel**, **undo via transaction log**, **CSV/JSON reporting**, and **TR/EN UI**.

---

## Türkçe

SmartFileOrganizerPro, dosyaları uzantılarına göre kategorilere ayıran bir **Windows WPF** uygulamasıdır. Önce **Önizleme** ile planı görürsünüz (dosya sistemi değişmez), ardından **Başlat** ile taşıma/kopyalama işlemini yaparsınız. İşlem sırasında progress + canlı log izlenebilir, iptal edilebilir ve istenirse Undo ile geri alınabilir.

### Özellikler

- **Hedef klasör + config seçimi**
- **Önizleme modu** (dosya sisteminde değişiklik yapmaz)
- **Çalıştırma modu**:
  - progress bar
  - her dosya için sonuç (OK / Skipped / Error)
  - güvenli iptal (Cancel)
  - mümkün olduğunca hata olsa bile devam
  - Move başarısız olursa opsiyonel Copy+Delete fallback
- **Undo (Geri Al)**: transaction log ile son çalıştırmayı geri al
- **Rapor dışa aktar**: JSON + CSV
- **Config Editor**: kategori/uzantı düzenleme + doğrulama
- **TR/EN dil seçimi**: uygulama içinden anlık değişir

### Kullanım (kısa)

1) **Hedef klasör** seçin  
2) Dosyalar alt klasörlerdeyse **Recursive**’ı açın  
3) İsterseniz **Önizleme** yapın  
4) **Başlat** ile Move/Copy işlemini çalıştırın  
5) Gerekirse **Undo** ile geri alın  
6) **Rapor Dışa Aktar** ile JSON+CSV alın

### Standalone EXE (son kullanıcı için)

Son kullanıcının .NET kurmadan çalıştırması için self-contained tek dosya publish:

```powershell
.\publish.ps1
```

Çıktı:
- `dist/win-x64/SmartFileOrganizer.App.exe` (çift tıkla çalıştır)
- `dist/win-x64/config/config.json` (varsayılan config)

Dağıtım: `dist/win-x64/` klasörünü zipleyip paylaşın.

#### Masaüstü / Başlat Menüsü kısayolu (opsiyonel)

```powershell
.\publish.ps1 -CreateDesktopShortcut -CreateStartMenuShortcut
```

### Varsayılan Config

`config/config.json` formatı: **kategori => uzantılar**

```json
{
  "Images": [".png", ".jpg", ".jpeg", ".webp"],
  "Documents": [".pdf", ".txt", ".docx"],
  "Videos": [".mp4", ".mkv"],
  "Archives": [".zip", ".rar"]
}
```

Normalizasyon:
- küçük harfe çevrilir
- trim yapılır
- başında `.` yoksa eklenir

Bilinmeyen uzantılar: **`Others`** kategorisine gider.

### Build / Run (geliştirici)

Gereksinimler:
- Windows 10/11
- .NET SDK 9 (repo’daki `global.json` ile uyumlu)

```powershell
dotnet restore
dotnet build -c Release
dotnet test
dotnet run --project .\src\SmartFileOrganizer.App\SmartFileOrganizer.App.csproj
```

---

## English

SmartFileOrganizerPro is a Windows **WPF** app that organizes files into category folders based on extension mapping. You can **Preview** the plan first (no changes), then **Start** to execute. During execution you get progress + live logs, can cancel safely, undo the last run (transaction log), and export reports.

### Features

- **Target folder + config picker**
- **Preview mode** (no filesystem changes)
- **Run mode** with:
  - progress bar
  - per-item results
  - cooperative cancel
  - robust error handling (continues where possible)
  - optional move fallback to copy+delete
- **Undo last run** (transaction-log based)
- **Export report** (JSON + CSV)
- **In-app config editor** (categories & extensions with validation)
- **TR/EN UI** language selector (instant)

### Quick usage

1) Pick a **Target folder**  
2) Turn on **Recursive** if your files are inside subfolders  
3) Optionally click **Preview**  
4) Click **Start** to move/copy files  
5) Use **Undo** if needed  
6) **Export Report** (JSON + CSV)

### Run as a standalone EXE (for end users)

To share the app so users can run it **without installing .NET**:

```powershell
.\publish.ps1
```

Output:
- `dist/win-x64/SmartFileOrganizer.App.exe`
- `dist/win-x64/config/config.json`

To distribute, zip the `dist/win-x64/` folder and share it.

#### Desktop / Start Menu shortcuts (optional)

```powershell
.\publish.ps1 -CreateDesktopShortcut -CreateStartMenuShortcut
```

### Default Config

```json
{
  "Images": [".png", ".jpg", ".jpeg", ".webp"],
  "Documents": [".pdf", ".txt", ".docx"],
  "Videos": [".mp4", ".mkv"],
  "Archives": [".zip", ".rar"]
}
```

Normalization rules:
- lowercased
- trimmed
- always leading dot

Unknown extensions go to **`Others`**.

### Build & Run (dev)

Requirements:
- Windows 10/11
- .NET SDK 9 (aligned with `global.json`)

```powershell
dotnet restore
dotnet build -c Release
dotnet test
dotnet run --project .\src\SmartFileOrganizer.App\SmartFileOrganizer.App.csproj
```

---

## Screenshots

1) Initial screen (start / no target selected yet)  
TR: Uygulamanın ilk açılış ekranı • EN: App initial screen

![01 - Initial](docs/screenshots/01-main-initial.png)

2) Folder selection dialog  
TR: Hedef klasör seçimi • EN: Target folder selection

![02 - Folder selection](docs/screenshots/02-folder-selection.png)

3) Target selected + Preview plan created  
TR: Hedef seçildi ve Önizleme planı oluştu • EN: Target selected and preview plan created

![03 - Preview](docs/screenshots/03-target-selected-preview.png)

4) After Start (files organized into category folders)  
TR: Başlat sonrası dosyalar kategorilere ayrıldı • EN: After Start, files organized into categories

![04 - Organized](docs/screenshots/04-after-start-organized.png)

## Architecture (Clean + MVVM)

```
SmartFileOrganizerPro.sln
└─ src/
   ├─ SmartFileOrganizer.Core/        (no WPF refs)
   │  ├─ Models/
   │  ├─ Services/                    (Config, Planner, Executor, Undo, Report)
   │  └─ Utils/
   ├─ SmartFileOrganizer.App/         (WPF MVVM)
   │  ├─ ViewModels/
   │  ├─ Mvvm/                        (ObservableObject + commands)
   │  └─ Infrastructure/
   └─ SmartFileOrganizer.Tests/       (xUnit: Core only)
```

Core events/callbacks:
- `PlannerCallbacks.OnPlanned(item)`
- `ExecutorCallbacks.OnItemCompleted(result)`
- `...OnProgress(current, total)`
- `...OnLog(LogEntry)`

## Notes on Logs / Undo

- Runtime logs and transaction logs are written under:
  - `%LocalAppData%\SmartFileOrganizerPro\logs`
- Undo uses the transaction log created by the last run.

## Packaging (optional)

```powershell
dotnet publish .\src\SmartFileOrganizer.App\SmartFileOrganizer.App.csproj -c Release -r win-x64 --self-contained true
```
