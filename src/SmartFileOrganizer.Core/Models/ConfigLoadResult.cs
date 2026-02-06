namespace SmartFileOrganizer.Core.Models;

public sealed record ConfigLoadResult
{
    public required bool Success { get; init; }
    public required IReadOnlyDictionary<string, IReadOnlyList<string>> Categories { get; init; }
    public required IReadOnlyList<string> Errors { get; init; }
}


