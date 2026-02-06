namespace SmartFileOrganizer.Core.Models;

public sealed record OrganizeSummary
{
    public int Scanned { get; init; }
    public int Planned { get; init; }
    public int Completed { get; init; }
    public int Skipped { get; init; }
    public int DuplicatesRenamed { get; init; }
    public int Errors { get; init; }
    public TimeSpan Elapsed { get; init; }
}


