namespace SmartFileOrganizer.Core.Models;

public sealed record PlannerCallbacks
{
    public Action<OrganizePlanItem>? OnPlanned { get; init; }
    public Action<LogEntry>? OnLog { get; init; }
    public Action<int, int>? OnProgress { get; init; }
}


