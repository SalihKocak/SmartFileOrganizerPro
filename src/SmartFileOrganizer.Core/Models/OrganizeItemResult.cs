namespace SmartFileOrganizer.Core.Models;

public sealed record OrganizeItemResult
{
    public required OrganizePlanItem PlanItem { get; init; }
    public required ItemResultStatus Status { get; init; }
    public string? Message { get; init; }

    public DateTimeOffset StartedUtc { get; init; }
    public DateTimeOffset EndedUtc { get; init; }

    public long? Bytes { get; init; }
    public bool Simulated { get; init; }
    public string? ErrorType { get; init; }
}


