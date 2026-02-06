namespace SmartFileOrganizer.Core.Models;

public sealed record ExecutorCallbacks
{
    public Action<OrganizePlanItem>? OnItemStarted { get; init; }
    public Action<OrganizeItemResult>? OnItemCompleted { get; init; }
    public Action<int, int>? OnProgress { get; init; }
    public Action<LogEntry>? OnLog { get; init; }
}


