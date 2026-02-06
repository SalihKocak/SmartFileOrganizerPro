namespace SmartFileOrganizer.App.Models;

public sealed record LastRunState
{
    public string? TransactionLogPath { get; init; }
    public string? LastReportJsonPath { get; init; }
    public string? LastReportCsvPath { get; init; }
}


