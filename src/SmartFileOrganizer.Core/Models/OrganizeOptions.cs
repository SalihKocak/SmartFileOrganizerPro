namespace SmartFileOrganizer.Core.Models;

public sealed record OrganizeOptions
{
    public bool DryRun { get; init; }
    public bool Recursive { get; init; } = true;
    public bool SkipHiddenOrSystem { get; init; } = true;

    /// <summary>
    /// If true, preserves the relative folder structure (under the target folder) inside each category folder.
    /// </summary>
    public bool PreserveSubfolderStructure { get; init; }

    public OrganizeMode Mode { get; init; } = OrganizeMode.Move;

    /// <summary>
    /// If a move fails (e.g., cross-volume), try Copy + Delete original as a fallback.
    /// </summary>
    public bool FallbackToCopyDeleteOnMoveFailure { get; init; } = true;

    /// <summary>
    /// If true, copy operations are recorded so Undo can delete copied files.
    /// </summary>
    public bool RecordCopyOperationsForUndo { get; init; } = true;
}


