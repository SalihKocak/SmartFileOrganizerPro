using SmartFileOrganizer.Core.Models;
using SmartFileOrganizer.Core.Services;
using SmartFileOrganizer.Tests.TestHelpers;

namespace SmartFileOrganizer.Tests;

public sealed class UndoTransactionTests
{
    [Fact]
    public async Task MoveExecution_WritesTransactionLog_AndUndoReverts()
    {
        using var ws = new TempWorkspace();
        string file = ws.WriteFile("a.txt", "hello");

        var config = new Dictionary<string, IReadOnlyList<string>>
        {
            ["Documents"] = [".txt"]
        };

        var planner = new PlannerService();
        var plan = await planner.BuildPlanAsync(
            ws.Root,
            config,
            new OrganizeOptions { Recursive = true, SkipHiddenOrSystem = false, PreserveSubfolderStructure = false },
            callbacks: null,
            cancellationToken: CancellationToken.None);

        Assert.Single(plan);
        string dest = plan[0].DestinationPath;
        Assert.NotEqual(Path.GetFullPath(file), Path.GetFullPath(dest));

        string tx = Path.Combine(ws.Root, "tx.jsonl");

        var executor = new ExecutorService();
        var report = await executor.ExecuteAsync(
            targetFolder: ws.Root,
            configPath: "config.json",
            options: new OrganizeOptions { Mode = OrganizeMode.Move, DryRun = false, SkipHiddenOrSystem = false },
            plan: plan,
            transactionLogPath: tx,
            callbacks: null,
            cancellationToken: CancellationToken.None);

        Assert.Equal(RunStatus.Completed, report.Status);
        Assert.True(File.Exists(dest));
        Assert.False(File.Exists(file));
        Assert.True(File.Exists(tx));

        var undo = new UndoService();
        var undoResult = await undo.UndoAsync(tx, onLog: null, cancellationToken: CancellationToken.None);

        Assert.True(undoResult.RevertedMoves >= 1);
        Assert.True(File.Exists(file));
        Assert.False(File.Exists(dest));
    }
}


