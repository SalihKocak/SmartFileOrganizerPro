namespace SmartFileOrganizer.Core.Models;

public sealed record UndoResult
{
    public int RevertedMoves { get; init; }
    public int DeletedCopies { get; init; }
    public int Errors { get; init; }
    public TimeSpan Elapsed { get; init; }
}


