using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Data;
using SmartFileOrganizer.App.Localization;
using SmartFileOrganizer.App.Infrastructure;
using SmartFileOrganizer.App.Models;
using SmartFileOrganizer.App.Mvvm;
using SmartFileOrganizer.Core.Models;
using SmartFileOrganizer.Core.Services;

namespace SmartFileOrganizer.App.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly ConfigService _configService = new();
    private readonly PlannerService _plannerService = new();
    private readonly ExecutorService _executorService = new();
    private readonly UndoService _undoService = new();
    private readonly ReportService _reportService = new();

    private readonly JsonSerializerOptions _stateJson = new() { WriteIndented = true };

    private CancellationTokenSource? _cts;
    private RunReport? _lastReport;
    private string? _lastTransactionLogPath;

    public MainViewModel()
    {
        AppPaths.EnsureCreated();

        AvailableModes = [OrganizeMode.Move, OrganizeMode.Copy];
        AvailableLogFilters = [LogFilter.All, LogFilter.Debug, LogFilter.Info, LogFilter.Warn, LogFilter.Error];
        AvailableLanguageCodes = ["TR", "EN"];
        _selectedLanguageCode = AppLocalization.Current.LanguageCode;

        Logs = new ObservableCollection<LogEntry>();
        FilteredLogs = CollectionViewSource.GetDefaultView(Logs);
        FilteredLogs.Filter = FilterLog;

        PlanRows = new ObservableCollection<PlanRow>();

        BrowseTargetFolderCommand = new RelayCommand(BrowseTargetFolder);
        BrowseConfigCommand = new RelayCommand(BrowseConfig);
        OpenConfigEditorCommand = new RelayCommand(OpenConfigEditor);

        PreviewCommand = new AsyncRelayCommand(PreviewAsync, () => !IsBusy);
        // UX: allow Start even if user skipped Preview; we'll auto-build a plan inside StartAsync.
        StartCommand = new AsyncRelayCommand(StartAsync, () => !IsBusy && IsTargetValid);
        CancelCommand = new RelayCommand(Cancel, () => IsBusy);
        UndoCommand = new AsyncRelayCommand(UndoAsync, () => !IsBusy && CanUndo);
        ExportReportCommand = new AsyncRelayCommand(ExportReportAsync, () => !IsBusy && _lastReport is not null);
        ShowHelpCommand = new RelayCommand(() => IsHelpOpen = true, () => !IsHelpOpen);
        HideHelpCommand = new RelayCommand(() => IsHelpOpen = false, () => IsHelpOpen);

        // Defaults
        TargetFolder = string.Empty;
        string defaultConfig = Path.Combine(AppContext.BaseDirectory, "config", "config.json");
        ConfigPath = File.Exists(defaultConfig) ? defaultConfig : Path.Combine(Environment.CurrentDirectory, "config", "config.json");

        LoadLastRunState();
    }

    public IReadOnlyList<OrganizeMode> AvailableModes { get; }
    public IReadOnlyList<LogFilter> AvailableLogFilters { get; }
    public IReadOnlyList<string> AvailableLanguageCodes { get; }

    public ObservableCollection<PlanRow> PlanRows { get; }
    public ObservableCollection<LogEntry> Logs { get; }
    public ICollectionView FilteredLogs { get; }

    public RelayCommand BrowseTargetFolderCommand { get; }
    public RelayCommand BrowseConfigCommand { get; }
    public RelayCommand OpenConfigEditorCommand { get; }
    public AsyncRelayCommand PreviewCommand { get; }
    public AsyncRelayCommand StartCommand { get; }
    public RelayCommand CancelCommand { get; }
    public AsyncRelayCommand UndoCommand { get; }
    public AsyncRelayCommand ExportReportCommand { get; }
    public RelayCommand ShowHelpCommand { get; }
    public RelayCommand HideHelpCommand { get; }

    private bool _isHelpOpen;
    public bool IsHelpOpen
    {
        get => _isHelpOpen;
        set
        {
            if (SetProperty(ref _isHelpOpen, value))
            {
                ShowHelpCommand.RaiseCanExecuteChanged();
                HideHelpCommand.RaiseCanExecuteChanged();
            }
        }
    }

    private string _selectedLanguageCode;
    public string SelectedLanguageCode
    {
        get => _selectedLanguageCode;
        set
        {
            if (SetProperty(ref _selectedLanguageCode, value))
            {
                AppLocalization.Current.LanguageCode = value;
            }
        }
    }

    private string _targetFolder = string.Empty;
    public string TargetFolder
    {
        get => _targetFolder;
        set
        {
            if (SetProperty(ref _targetFolder, value))
            {
                RaisePropertyChanged(nameof(IsTargetValid));
                StartCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool IsTargetValid => !string.IsNullOrWhiteSpace(TargetFolder) && Directory.Exists(TargetFolder);

    private string _configPath = string.Empty;
    public string ConfigPath
    {
        get => _configPath;
        set => SetProperty(ref _configPath, value);
    }

    private bool _dryRun;
    public bool DryRun
    {
        get => _dryRun;
        set => SetProperty(ref _dryRun, value);
    }

    private bool _recursive = true;
    public bool Recursive
    {
        get => _recursive;
        set => SetProperty(ref _recursive, value);
    }

    private bool _skipHiddenOrSystem = true;
    public bool SkipHiddenOrSystem
    {
        get => _skipHiddenOrSystem;
        set => SetProperty(ref _skipHiddenOrSystem, value);
    }

    private bool _preserveSubfolderStructure;
    public bool PreserveSubfolderStructure
    {
        get => _preserveSubfolderStructure;
        set => SetProperty(ref _preserveSubfolderStructure, value);
    }

    private OrganizeMode _mode = OrganizeMode.Move;
    public OrganizeMode Mode
    {
        get => _mode;
        set => SetProperty(ref _mode, value);
    }

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                PreviewCommand.RaiseCanExecuteChanged();
                StartCommand.RaiseCanExecuteChanged();
                CancelCommand.RaiseCanExecuteChanged();
                UndoCommand.RaiseCanExecuteChanged();
                ExportReportCommand.RaiseCanExecuteChanged();
            }
        }
    }

    private bool _hasPlan;
    public bool HasPlan
    {
        get => _hasPlan;
        private set
        {
            if (SetProperty(ref _hasPlan, value))
            {
                StartCommand.RaiseCanExecuteChanged();
            }
        }
    }

    private bool _canUndo;
    public bool CanUndo
    {
        get => _canUndo;
        private set
        {
            if (SetProperty(ref _canUndo, value))
            {
                UndoCommand.RaiseCanExecuteChanged();
            }
        }
    }

    private int _progressCurrent;
    public int ProgressCurrent
    {
        get => _progressCurrent;
        private set
        {
            if (SetProperty(ref _progressCurrent, value))
            {
                RaisePropertyChanged(nameof(ProgressText));
            }
        }
    }

    private int _progressTotal;
    public int ProgressTotal
    {
        get => _progressTotal;
        private set
        {
            if (SetProperty(ref _progressTotal, value))
            {
                RaisePropertyChanged(nameof(ProgressText));
            }
        }
    }

    public string ProgressText => ProgressTotal > 0 ? $"{ProgressCurrent}/{ProgressTotal}" : string.Empty;

    private LogFilter _selectedLogFilter = LogFilter.All;
    public LogFilter SelectedLogFilter
    {
        get => _selectedLogFilter;
        set
        {
            if (SetProperty(ref _selectedLogFilter, value))
            {
                FilteredLogs.Refresh();
                RaisePropertyChanged(nameof(LogCountText));
            }
        }
    }

    public string LogCountText => $"Logs: {FilteredLogs.Cast<object>().Count()} / {Logs.Count}";

    private int _summaryScanned;
    public int SummaryScanned { get => _summaryScanned; private set => SetProperty(ref _summaryScanned, value); }

    private int _summaryPlanned;
    public int SummaryPlanned { get => _summaryPlanned; private set => SetProperty(ref _summaryPlanned, value); }

    private int _summaryCompleted;
    public int SummaryCompleted { get => _summaryCompleted; private set => SetProperty(ref _summaryCompleted, value); }

    private int _summarySkipped;
    public int SummarySkipped { get => _summarySkipped; private set => SetProperty(ref _summarySkipped, value); }

    private int _summaryDuplicates;
    public int SummaryDuplicates { get => _summaryDuplicates; private set => SetProperty(ref _summaryDuplicates, value); }

    private int _summaryErrors;
    public int SummaryErrors { get => _summaryErrors; private set => SetProperty(ref _summaryErrors, value); }

    private string _summaryElapsed = "00:00:00";
    public string SummaryElapsed { get => _summaryElapsed; private set => SetProperty(ref _summaryElapsed, value); }

    private string _summaryRunStatus = "-";
    public string SummaryRunStatus { get => _summaryRunStatus; private set => SetProperty(ref _summaryRunStatus, value); }

    private void BrowseTargetFolder()
    {
        using var dlg = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "Choose a target folder to organize",
            UseDescriptionForTitle = true,
            ShowNewFolderButton = false,
        };

        var result = dlg.ShowDialog();
        if (result == System.Windows.Forms.DialogResult.OK)
        {
            TargetFolder = dlg.SelectedPath;
        }
    }

    private void BrowseConfig()
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Select config JSON",
            Filter = "JSON (*.json)|*.json|All files (*.*)|*.*",
            CheckFileExists = true,
        };

        if (dlg.ShowDialog() == true)
        {
            ConfigPath = dlg.FileName;
        }
    }

    private void OpenConfigEditor()
    {
        try
        {
            var win = new ConfigEditorWindow(ConfigPath);
            win.Owner = System.Windows.Application.Current.MainWindow;
            bool? ok = win.ShowDialog();
            if (ok == true)
            {
                AddLog(LogLevel.Info, "Config saved.");
            }
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                IsTurkishFallback($"Config Editor açılamadı: {ex.Message}", $"Failed to open config editor: {ex.Message}"),
                AppLocalization.Current["Dlg.ConfigEditor.Title"],
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private async Task PreviewAsync()
    {
        if (!IsTargetValid)
        {
            System.Windows.MessageBox.Show(
                AppLocalization.Current["Dlg.InvalidTarget"],
                AppLocalization.Current["Dlg.Preview.Title"],
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        IsBusy = true;
        ResetRunState(clearLogs: false);

        try
        {
            var plan = await BuildPlanForUiAsync(showConfigDialogs: true).ConfigureAwait(true);
            if (plan is null)
            {
                return;
            }

            if (plan.Count == 0)
            {
                System.Windows.MessageBox.Show(
                    AppLocalization.Current["Dlg.NoFilesPlanned"],
                    AppLocalization.Current["Dlg.Preview.Title"],
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
        }
        catch (Exception ex)
        {
            AddLog(LogLevel.Error, ex.Message);
            System.Windows.MessageBox.Show(ex.Message, AppLocalization.Current["Dlg.Preview.Title"], MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsBusy = false;
            StartCommand.RaiseCanExecuteChanged();
        }
    }

    private async Task StartAsync()
    {
        if (!IsTargetValid)
        {
            System.Windows.MessageBox.Show(
                AppLocalization.Current["Dlg.InvalidTarget"],
                AppLocalization.Current["Dlg.Start.Title"],
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        IsBusy = true;
        _cts = new CancellationTokenSource();

        try
        {
            // If user skipped Preview, build plan now.
            if (!HasPlan)
            {
                var built = await BuildPlanForUiAsync(showConfigDialogs: true).ConfigureAwait(true);
                if (built is null)
                {
                    return;
                }
            }

            if (!HasPlan)
            {
                System.Windows.MessageBox.Show(
                    AppLocalization.Current["Dlg.NoPlanStart"],
                    AppLocalization.Current["Dlg.Start.Title"],
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            var options = BuildOptions();
            var plan = PlanRows.Select(r => r.PlanItem).ToList();

            string txPath = Path.Combine(AppPaths.LogsDirectory, $"transaction-{DateTime.Now:yyyyMMdd-HHmmss}.jsonl");
            _lastTransactionLogPath = options.DryRun ? null : txPath;

            var callbacks = new ExecutorCallbacks
            {
                OnLog = entry => AddLog(entry),
                OnProgress = (cur, total) => System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    ProgressCurrent = cur;
                    ProgressTotal = total;
                }),
                OnItemCompleted = result => System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    var row = PlanRows.FirstOrDefault(r => string.Equals(r.SourcePath, result.PlanItem.SourcePath, StringComparison.OrdinalIgnoreCase)
                                                          && string.Equals(r.DestinationPath, result.PlanItem.DestinationPath, StringComparison.OrdinalIgnoreCase));
                    if (row is not null)
                    {
                        row.Status = result.Status.ToString();
                        row.Message = result.Status == ItemResultStatus.Error ? (result.Message ?? "Error") : (result.Message ?? string.Empty);
                    }

                    UpdateSummaryFromReportPartial();
                }),
            };

            _lastReport = await _executorService.ExecuteAsync(
                    targetFolder: TargetFolder,
                    configPath: ConfigPath,
                    options: options,
                    plan: plan,
                    transactionLogPath: _lastTransactionLogPath,
                    callbacks: callbacks,
                    cancellationToken: _cts.Token)
                .ConfigureAwait(true);

            UpdateSummaryFromReport(_lastReport);

            if (!options.DryRun && !string.IsNullOrWhiteSpace(_lastTransactionLogPath) && File.Exists(_lastTransactionLogPath))
            {
                CanUndo = true;
                SaveLastRunState(new LastRunState { TransactionLogPath = _lastTransactionLogPath });
            }
            else
            {
                CanUndo = false;
                SaveLastRunState(new LastRunState { TransactionLogPath = null });
            }

            ExportReportCommand.RaiseCanExecuteChanged();
        }
        catch (OperationCanceledException)
        {
            AddLog(LogLevel.Warn, "Canceled.");
        }
        catch (Exception ex)
        {
            AddLog(LogLevel.Error, ex.Message);
            System.Windows.MessageBox.Show(ex.Message, AppLocalization.Current["Dlg.Start.Title"], MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            _cts?.Dispose();
            _cts = null;
            IsBusy = false;
        }
    }

    private async Task<IReadOnlyList<OrganizePlanItem>?> BuildPlanForUiAsync(bool showConfigDialogs)
    {
        var config = await EnsureConfigAsync(showConfigDialogs).ConfigureAwait(true);
        if (config is null)
        {
            HasPlan = false;
            StartCommand.RaiseCanExecuteChanged();
            return null;
        }

        PlanRows.Clear();
        HasPlan = false;

        var options = BuildOptions();

        var plannerCallbacks = new PlannerCallbacks
        {
            OnPlanned = item => System.Windows.Application.Current.Dispatcher.Invoke(() => PlanRows.Add(new PlanRow(item))),
            OnLog = entry => AddLog(entry),
            OnProgress = (cur, total) => System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                ProgressCurrent = cur;
                ProgressTotal = total;
            }),
        };

        var plan = await _plannerService.BuildPlanAsync(TargetFolder, config, options, plannerCallbacks, CancellationToken.None)
            .ConfigureAwait(true);

        HasPlan = plan.Count > 0;
        UpdateSummaryFromPlan(plan);
        SummaryRunStatus = "Planned";
        StartCommand.RaiseCanExecuteChanged();
        return plan;
    }

    private void Cancel()
    {
        _cts?.Cancel();
    }

    private async Task UndoAsync()
    {
        if (string.IsNullOrWhiteSpace(_lastTransactionLogPath) || !File.Exists(_lastTransactionLogPath))
        {
            System.Windows.MessageBox.Show(
                IsTurkishFallback("Geri alınacak transaction log bulunamadı.", "No transaction log found to undo."),
                AppLocalization.Current["Dlg.Undo.Title"],
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            CanUndo = false;
            return;
        }

        string txPath = _lastTransactionLogPath;
        var confirm = System.Windows.MessageBox.Show(
            IsTurkishFallback("Undo, transaction log'a göre son çalıştırmayı geri alır. Devam edilsin mi?",
                "Undo will revert the last run based on the transaction log. Continue?"),
            AppLocalization.Current["Main.Undo"],
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        IsBusy = true;
        _cts = new CancellationTokenSource();

        try
        {
            var undo = await _undoService.UndoAsync(txPath, AddLog, _cts.Token).ConfigureAwait(true);
            System.Windows.MessageBox.Show($"Undo complete.\nReverted moves: {undo.RevertedMoves}\nDeleted copies: {undo.DeletedCopies}\nErrors: {undo.Errors}",
                AppLocalization.Current["Dlg.Undo.Title"], MessageBoxButton.OK, undo.Errors > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);

            CanUndo = false;
            _lastTransactionLogPath = null;
            SaveLastRunState(new LastRunState { TransactionLogPath = null });
        }
        catch (OperationCanceledException)
        {
            AddLog(LogLevel.Warn, "Undo canceled.");
        }
        catch (Exception ex)
        {
            AddLog(LogLevel.Error, ex.Message);
            System.Windows.MessageBox.Show(ex.Message, AppLocalization.Current["Dlg.Undo.Title"], MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            _cts?.Dispose();
            _cts = null;
            IsBusy = false;
        }
    }

    private async Task ExportReportAsync()
    {
        if (_lastReport is null)
        {
            System.Windows.MessageBox.Show(
                IsTurkishFallback("Henüz rapor yok. Önce 'Başlat' çalıştırın.", "No report available yet. Run Start first."),
                AppLocalization.Current["Main.Export"],
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Title = "Export report (JSON + CSV)",
            Filter = "JSON report (*.json)|*.json",
            FileName = $"report-{DateTime.Now:yyyyMMdd-HHmmss}.json",
            OverwritePrompt = true,
        };

        if (dlg.ShowDialog() != true)
        {
            return;
        }

        string jsonPath = dlg.FileName;
        string csvPath = Path.ChangeExtension(jsonPath, ".csv");

        try
        {
            await _reportService.ExportJsonAsync(_lastReport, jsonPath, CancellationToken.None).ConfigureAwait(true);
            await _reportService.ExportCsvAsync(_lastReport, csvPath, CancellationToken.None).ConfigureAwait(true);

            AddLog(LogLevel.Info, $"Report exported: '{jsonPath}' and '{csvPath}'");
            SaveLastRunState(new LastRunState
            {
                TransactionLogPath = _lastTransactionLogPath,
                LastReportJsonPath = jsonPath,
                LastReportCsvPath = csvPath,
            });

            System.Windows.MessageBox.Show(
                IsTurkishFallback("Rapor dışa aktarıldı (JSON + CSV).", "Report exported (JSON + CSV)."),
                AppLocalization.Current["Main.Export"],
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            AddLog(LogLevel.Error, ex.Message);
            System.Windows.MessageBox.Show(ex.Message, AppLocalization.Current["Dlg.ExportReport.Title"], MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private OrganizeOptions BuildOptions() => new()
    {
        DryRun = DryRun,
        Recursive = Recursive,
        SkipHiddenOrSystem = SkipHiddenOrSystem,
        PreserveSubfolderStructure = PreserveSubfolderStructure,
        Mode = Mode,
        FallbackToCopyDeleteOnMoveFailure = true,
        RecordCopyOperationsForUndo = true,
    };

    private async Task<IReadOnlyDictionary<string, IReadOnlyList<string>>?> EnsureConfigAsync(bool showDialogs)
    {
        var load = await _configService.TryLoadAsync(ConfigPath, CancellationToken.None).ConfigureAwait(true);
        if (load.Success)
        {
            return load.Categories;
        }

        if (showDialogs)
        {
            string errors = string.Join("\n- ", load.Errors);
            string msg = string.Format(AppLocalization.Current["Dlg.ConfigInvalidAskEdit"], errors);
            var res = System.Windows.MessageBox.Show(
                msg,
                AppLocalization.Current["Dlg.ConfigError.Title"],
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
            if (res == MessageBoxResult.Yes)
            {
                OpenConfigEditor();
            }
        }

        return null;
    }

    private bool FilterLog(object obj)
    {
        if (obj is not LogEntry e)
        {
            return false;
        }

        if (SelectedLogFilter == LogFilter.All)
        {
            return true;
        }

        // Minimum severity filter
        int min = SelectedLogFilter switch
        {
            LogFilter.Debug => (int)LogLevel.Debug,
            LogFilter.Info => (int)LogLevel.Info,
            LogFilter.Warn => (int)LogLevel.Warn,
            LogFilter.Error => (int)LogLevel.Error,
            _ => (int)LogLevel.Debug
        };

        return (int)e.Level >= min;
    }

    private void AddLog(LogEntry entry)
    {
        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            Logs.Add(entry);
            FilteredLogs.Refresh();
            RaisePropertyChanged(nameof(LogCountText));
        });

        // Persist logs to a session file under logs/
        try
        {
            string line = $"{entry.Timestamp:O}\t{entry.Level}\t{entry.Message}{Environment.NewLine}";
            File.AppendAllText(Path.Combine(AppPaths.LogsDirectory, $"app-{DateTime.Now:yyyyMMdd}.log"), line);
        }
        catch
        {
            // Best effort.
        }
    }

    private void AddLog(LogLevel level, string message)
        => AddLog(new LogEntry { Timestamp = DateTimeOffset.UtcNow, Level = level, Message = message });

    private void ResetRunState(bool clearLogs)
    {
        ProgressCurrent = 0;
        ProgressTotal = 0;

        SummaryScanned = 0;
        SummaryPlanned = 0;
        SummaryCompleted = 0;
        SummarySkipped = 0;
        SummaryDuplicates = 0;
        SummaryErrors = 0;
        SummaryElapsed = "00:00:00";
        SummaryRunStatus = "-";

        _lastReport = null;
        ExportReportCommand.RaiseCanExecuteChanged();

        if (clearLogs)
        {
            Logs.Clear();
            FilteredLogs.Refresh();
        }
    }

    private void UpdateSummaryFromPlan(IReadOnlyList<OrganizePlanItem> plan)
    {
        SummaryScanned = plan.Count;
        SummaryPlanned = plan.Count(p => p.Status is PlanItemStatus.Planned or PlanItemStatus.DuplicateRenamed);
        SummaryDuplicates = plan.Count(p => p.Status == PlanItemStatus.DuplicateRenamed);
        SummaryErrors = plan.Count(p => p.Status == PlanItemStatus.Error);
        SummarySkipped = plan.Count(p => p.Status == PlanItemStatus.Skipped);
        SummaryCompleted = 0;
        SummaryElapsed = "00:00:00";
    }

    private void UpdateSummaryFromReport(RunReport report)
    {
        SummaryScanned = report.Summary.Scanned;
        SummaryPlanned = report.Summary.Planned;
        SummaryCompleted = report.Summary.Completed;
        SummarySkipped = report.Summary.Skipped;
        SummaryDuplicates = report.Summary.DuplicatesRenamed;
        SummaryErrors = report.Summary.Errors;
        SummaryElapsed = report.Summary.Elapsed.ToString("c");
        SummaryRunStatus = report.Status.ToString();
    }

    private void UpdateSummaryFromReportPartial()
    {
        // Quick, incremental view based on PlanRows labels:
        SummaryCompleted = PlanRows.Count(r => r.Status == ItemResultStatus.Completed.ToString());
        SummarySkipped = PlanRows.Count(r => r.Status == ItemResultStatus.Skipped.ToString());
        SummaryErrors = PlanRows.Count(r => r.Status == ItemResultStatus.Error.ToString());
    }

    private void LoadLastRunState()
    {
        try
        {
            if (!File.Exists(AppPaths.StateFilePath))
            {
                return;
            }

            var json = File.ReadAllText(AppPaths.StateFilePath);
            var state = JsonSerializer.Deserialize<LastRunState>(json);
            if (state?.TransactionLogPath is { Length: > 0 } tx && File.Exists(tx))
            {
                _lastTransactionLogPath = tx;
                CanUndo = true;
            }
        }
        catch
        {
            // Ignore state load errors.
        }
    }

    private void SaveLastRunState(LastRunState state)
    {
        try
        {
            AppPaths.EnsureCreated();
            string json = JsonSerializer.Serialize(state, _stateJson);
            File.WriteAllText(AppPaths.StateFilePath, json);
        }
        catch
        {
            // Best effort.
        }
    }

    private static string IsTurkishFallback(string tr, string en)
        => string.Equals(AppLocalization.Current.LanguageCode, "TR", StringComparison.OrdinalIgnoreCase) ? tr : en;
}


