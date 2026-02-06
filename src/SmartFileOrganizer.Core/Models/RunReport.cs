namespace SmartFileOrganizer.Core.Models;

public sealed record RunReport
{
    public required string TargetFolder { get; init; }
    public required string ConfigPath { get; init; }
    public required OrganizeOptions Options { get; init; }

    public required DateTimeOffset StartedUtc { get; init; }
    public required DateTimeOffset EndedUtc { get; init; }
    public required RunStatus Status { get; init; }

    public required OrganizeSummary Summary { get; init; }
    public required IReadOnlyList<OrganizeItemResult> ItemResults { get; init; }

    public string? TransactionLogPath { get; init; }
}


