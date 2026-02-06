namespace SmartFileOrganizer.Core.Utils;

public static class DuplicateNameResolver
{
    public sealed record ResolutionResult(string FinalPath, bool WasRenamed);

    public static ResolutionResult Resolve(string desiredPath, Func<string, bool> exists, ISet<string> reservedPaths)
    {
        if (!exists(desiredPath) && !reservedPaths.Contains(desiredPath))
        {
            reservedPaths.Add(desiredPath);
            return new ResolutionResult(desiredPath, WasRenamed: false);
        }

        string directory = Path.GetDirectoryName(desiredPath) ?? string.Empty;
        string filename = Path.GetFileNameWithoutExtension(desiredPath);
        string ext = Path.GetExtension(desiredPath);

        for (int i = 1; i < int.MaxValue; i++)
        {
            string candidate = Path.Combine(directory, $"{filename} ({i}){ext}");
            if (exists(candidate) || reservedPaths.Contains(candidate))
            {
                continue;
            }

            reservedPaths.Add(candidate);
            return new ResolutionResult(candidate, WasRenamed: true);
        }

        // Practically unreachable.
        throw new InvalidOperationException("Could not resolve duplicate name.");
    }
}


