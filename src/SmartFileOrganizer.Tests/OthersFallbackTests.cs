using SmartFileOrganizer.Core.Models;
using SmartFileOrganizer.Core.Services;
using SmartFileOrganizer.Tests.TestHelpers;

namespace SmartFileOrganizer.Tests;

public sealed class OthersFallbackTests
{
    [Fact]
    public async Task Planner_MapsUnknownExtensionsToOthers()
    {
        using var ws = new TempWorkspace();
        ws.WriteFile("foo.unknownext", "x");

        var config = new Dictionary<string, IReadOnlyList<string>>
        {
            ["Images"] = [".png"],
        };

        var planner = new PlannerService();
        var plan = await planner.BuildPlanAsync(
            targetFolder: ws.Root,
            categories: config,
            options: new OrganizeOptions { Recursive = true, SkipHiddenOrSystem = false },
            callbacks: null,
            cancellationToken: CancellationToken.None);

        Assert.Single(plan);
        Assert.Equal(PlannerService.OthersCategory, plan[0].Category);
    }
}


