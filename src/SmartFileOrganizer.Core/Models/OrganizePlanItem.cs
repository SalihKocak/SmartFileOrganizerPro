namespace SmartFileOrganizer.Core.Models;

public sealed record OrganizePlanItem
{
    public required string SourcePath { get; init; }
    public required string Extension { get; init; }
    public required string Category { get; init; }
    public required string DestinationPath { get; init; }

    public PlanItemStatus Status { get; init; } = PlanItemStatus.Planned;
    public string? Message { get; init; }

    /// <summary>
    /// If a duplicate rename was applied, this is the originally requested destination.
    /// </summary>
    public string? DesiredDestinationPath { get; init; }
}


