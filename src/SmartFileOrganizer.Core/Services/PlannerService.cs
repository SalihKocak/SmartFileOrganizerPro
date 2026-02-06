using SmartFileOrganizer.Core.Models;
using SmartFileOrganizer.Core.Utils;

namespace SmartFileOrganizer.Core.Services;

public sealed class PlannerService
{
    public const string OthersCategory = "Others";

    public async Task<IReadOnlyList<OrganizePlanItem>> BuildPlanAsync(
        string targetFolder,
        IReadOnlyDictionary<string, IReadOnlyList<string>> categories,
        OrganizeOptions options,
        PlannerCallbacks? callbacks,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(targetFolder))
        {
            throw new ArgumentException("Target folder is required.", nameof(targetFolder));
        }

        if (!Directory.Exists(targetFolder))
        {
            throw new DirectoryNotFoundException($"Target folder not found: {targetFolder}");
        }

        callbacks?.OnLog?.Invoke(new LogEntry
        {
            Timestamp = DateTimeOffset.UtcNow,
            Level = LogLevel.Info,
            Message = $"Planning scan started. Target='{targetFolder}', Recursive={options.Recursive}, SkipHidden/System={options.SkipHiddenOrSystem}",
        });

        // Build extension -> category lookup.
        var extMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (cat, exts) in categories)
        {
            foreach (var ext in exts)
            {
                string n = ExtensionUtils.Normalize(ext);
                if (n.Length == 0)
                {
                    continue;
                }
                extMap.TryAdd(n, cat);
            }
        }

        var plan = new List<OrganizePlanItem>();
        var reservedDestinations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var enumOptions = new EnumerationOptions
        {
            RecurseSubdirectories = options.Recursive,
            IgnoreInaccessible = true,
            ReturnSpecialDirectories = false,
            AttributesToSkip = FileAttributes.ReparsePoint |
                               (options.SkipHiddenOrSystem ? (FileAttributes.Hidden | FileAttributes.System) : 0),
        };

        int scanned = 0;

        // EnumerateFiles is sync; wrap in Task.Run to avoid UI thread blocking when called from WPF.
        var files = await Task.Run(
            () => Directory.EnumerateFiles(targetFolder, "*", enumOptions).ToList(),
            cancellationToken).ConfigureAwait(false);

        foreach (string sourcePath in files)
        {
            cancellationToken.ThrowIfCancellationRequested();

            scanned++;
            if (scanned % 50 == 0)
            {
                callbacks?.OnProgress?.Invoke(scanned, files.Count);
            }

            if (FileSystemGuards.IsSymlinkOrReparsePoint(sourcePath))
            {
                continue;
            }

            if (options.SkipHiddenOrSystem && FileSystemGuards.IsHiddenOrSystem(sourcePath))
            {
                continue;
            }

            string ext = ExtensionUtils.Normalize(Path.GetExtension(sourcePath));
            string category = ext.Length > 0 && extMap.TryGetValue(ext, out var mapped) ? mapped : OthersCategory;

            string fileName = Path.GetFileName(sourcePath);

            string relativeDir = string.Empty;
            if (options.PreserveSubfolderStructure)
            {
                string sourceDir = Path.GetDirectoryName(sourcePath) ?? targetFolder;
                relativeDir = Path.GetRelativePath(targetFolder, sourceDir);
                if (relativeDir == "." || relativeDir == Path.DirectorySeparatorChar.ToString())
                {
                    relativeDir = string.Empty;
                }
            }

            string desiredDest = options.PreserveSubfolderStructure && relativeDir.Length > 0
                ? Path.Combine(targetFolder, category, relativeDir, fileName)
                : Path.Combine(targetFolder, category, fileName);

            if (string.Equals(Path.GetFullPath(sourcePath), Path.GetFullPath(desiredDest), StringComparison.OrdinalIgnoreCase))
            {
                var skipped = new OrganizePlanItem
                {
                    SourcePath = sourcePath,
                    Extension = ext,
                    Category = category,
                    DestinationPath = desiredDest,
                    Status = PlanItemStatus.Skipped,
                    Message = "Already in destination path.",
                };
                plan.Add(skipped);
                callbacks?.OnPlanned?.Invoke(skipped);
                continue;
            }

            var resolution = DuplicateNameResolver.Resolve(desiredDest, File.Exists, reservedDestinations);

            var item = new OrganizePlanItem
            {
                SourcePath = sourcePath,
                Extension = ext,
                Category = category,
                DestinationPath = resolution.FinalPath,
                Status = resolution.WasRenamed ? PlanItemStatus.DuplicateRenamed : PlanItemStatus.Planned,
                DesiredDestinationPath = resolution.WasRenamed ? desiredDest : null,
                Message = resolution.WasRenamed ? "Duplicate detected; renamed." : null,
            };

            plan.Add(item);
            callbacks?.OnPlanned?.Invoke(item);
        }

        callbacks?.OnProgress?.Invoke(scanned, files.Count);
        callbacks?.OnLog?.Invoke(new LogEntry
        {
            Timestamp = DateTimeOffset.UtcNow,
            Level = LogLevel.Info,
            Message = $"Planning completed. Scanned={files.Count}, Planned={plan.Count}",
        });

        return plan;
    }
}


