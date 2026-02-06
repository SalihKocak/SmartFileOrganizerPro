namespace SmartFileOrganizer.Core.Models;

public sealed record TransactionLogEntry
{
    public required DateTimeOffset TimestampUtc { get; init; }
    public required OrganizeMode Mode { get; init; }
    public required string SourcePath { get; init; }
    public required string DestinationPath { get; init; }
}


