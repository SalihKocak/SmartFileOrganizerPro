using SmartFileOrganizer.Core.Models;
using SmartFileOrganizer.Core.Services;
using SmartFileOrganizer.Tests.TestHelpers;

namespace SmartFileOrganizer.Tests;

public sealed class PlannerOptionsTests
{
    [Fact]
    public async Task Planner_RespectsRecursive()
    {
        using var ws = new TempWorkspace();
        ws.WriteFile("root.txt", "a");
        ws.WriteFile(Path.Combine("sub", "child.txt"), "b");

        var config = new Dictionary<string, IReadOnlyList<string>>
        {
            ["Documents"] = [".txt"]
        };

        var planner = new PlannerService();

        var nonRecursive = await planner.BuildPlanAsync(
            ws.Root,
            config,
            new OrganizeOptions { Recursive = false, SkipHiddenOrSystem = false },
            callbacks: null,
            cancellationToken: CancellationToken.None);

        Assert.Single(nonRecursive);
        Assert.EndsWith("root.txt", nonRecursive[0].SourcePath, StringComparison.OrdinalIgnoreCase);

        var recursive = await planner.BuildPlanAsync(
            ws.Root,
            config,
            new OrganizeOptions { Recursive = true, SkipHiddenOrSystem = false },
            callbacks: null,
            cancellationToken: CancellationToken.None);

        Assert.Equal(2, recursive.Count);
    }

    [Fact]
    public async Task Planner_SkipsHiddenWhenEnabled()
    {
        using var ws = new TempWorkspace();
        var visible = ws.WriteFile("visible.txt", "a");
        var hidden = ws.WriteFile("hidden.txt", "b");
        File.SetAttributes(hidden, File.GetAttributes(hidden) | FileAttributes.Hidden);

        var config = new Dictionary<string, IReadOnlyList<string>>
        {
            ["Documents"] = [".txt"]
        };

        var planner = new PlannerService();

        var skipHidden = await planner.BuildPlanAsync(
            ws.Root,
            config,
            new OrganizeOptions { Recursive = true, SkipHiddenOrSystem = true },
            callbacks: null,
            cancellationToken: CancellationToken.None);

        Assert.Single(skipHidden);
        Assert.Equal(Path.GetFullPath(visible), Path.GetFullPath(skipHidden[0].SourcePath));
    }
}


