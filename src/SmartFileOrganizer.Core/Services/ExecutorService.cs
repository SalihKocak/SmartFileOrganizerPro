using System.Text.Json;
using SmartFileOrganizer.Core.Models;

namespace SmartFileOrganizer.Core.Services;

public sealed class ExecutorService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false,
    };

    public async Task<RunReport> ExecuteAsync(
        string targetFolder,
        string configPath,
        OrganizeOptions options,
        IReadOnlyList<OrganizePlanItem> plan,
        string? transactionLogPath,
        ExecutorCallbacks? callbacks,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(targetFolder))
        {
            throw new ArgumentException("Target folder is required.", nameof(targetFolder));
        }

        if (plan is null)
        {
            throw new ArgumentNullException(nameof(plan));
        }

        DateTimeOffset started = DateTimeOffset.UtcNow;
        callbacks?.OnLog?.Invoke(new LogEntry
        {
            Timestamp = started,
            Level = LogLevel.Info,
            Message = $"Execution started. Items={plan.Count}, Mode={options.Mode}, DryRun={options.DryRun}",
        });

        var results = new List<OrganizeItemResult>(capacity: plan.Count);
        int completed = 0;
        int skipped = 0;
        int errors = 0;
        int duplicates = plan.Count(p => p.Status == PlanItemStatus.DuplicateRenamed);

        RunStatus runStatus = RunStatus.Completed;

        StreamWriter? txWriter = null;
        if (!options.DryRun && !string.IsNullOrWhiteSpace(transactionLogPath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(transactionLogPath) ?? ".");
            var fs = new FileStream(transactionLogPath, FileMode.Create, FileAccess.Write, FileShare.Read, bufferSize: 64 * 1024, useAsync: true);
            txWriter = new StreamWriter(fs);
        }

        try
        {
            for (int idx = 0; idx < plan.Count; idx++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var item = plan[idx];
                callbacks?.OnItemStarted?.Invoke(item);
                callbacks?.OnProgress?.Invoke(idx, plan.Count);

                if (item.Status is PlanItemStatus.Error or PlanItemStatus.Skipped)
                {
                    skipped++;
                    var skipResult = new OrganizeItemResult
                    {
                        PlanItem = item,
                        Status = ItemResultStatus.Skipped,
                        Message = item.Message ?? "Skipped.",
                        StartedUtc = DateTimeOffset.UtcNow,
                        EndedUtc = DateTimeOffset.UtcNow,
                        Simulated = options.DryRun,
                    };
                    results.Add(skipResult);
                    callbacks?.OnItemCompleted?.Invoke(skipResult);
                    continue;
                }

                if (options.DryRun)
                {
                    skipped++;
                    var dry = new OrganizeItemResult
                    {
                        PlanItem = item,
                        Status = ItemResultStatus.Skipped,
                        Message = "Dry run (no filesystem changes).",
                        StartedUtc = DateTimeOffset.UtcNow,
                        EndedUtc = DateTimeOffset.UtcNow,
                        Simulated = true,
                    };
                    results.Add(dry);
                    callbacks?.OnItemCompleted?.Invoke(dry);
                    continue;
                }

                var startedItem = DateTimeOffset.UtcNow;
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(item.DestinationPath) ?? ".");

                    long? bytes = null;

                    if (options.Mode == OrganizeMode.Copy)
                    {
                        bytes = CopyFile(item.SourcePath, item.DestinationPath);
                        completed++;

                        callbacks?.OnLog?.Invoke(new LogEntry
                        {
                            Timestamp = DateTimeOffset.UtcNow,
                            Level = LogLevel.Info,
                            Message = $"Copied: '{item.SourcePath}' -> '{item.DestinationPath}'",
                        });

                        if (options.RecordCopyOperationsForUndo)
                        {
                            await WriteTxAsync(txWriter, new TransactionLogEntry
                            {
                                TimestampUtc = DateTimeOffset.UtcNow,
                                Mode = OrganizeMode.Copy,
                                SourcePath = item.SourcePath,
                                DestinationPath = item.DestinationPath,
                            }, cancellationToken).ConfigureAwait(false);
                        }
                    }
                    else
                    {
                        bool moved = TryMove(item.SourcePath, item.DestinationPath, options, out bytes, out var moveMessage);
                        if (!moved)
                        {
                            throw new IOException(moveMessage ?? "Move failed.");
                        }

                        completed++;
                        callbacks?.OnLog?.Invoke(new LogEntry
                        {
                            Timestamp = DateTimeOffset.UtcNow,
                            Level = LogLevel.Info,
                            Message = $"Moved: '{item.SourcePath}' -> '{item.DestinationPath}'",
                        });

                        await WriteTxAsync(txWriter, new TransactionLogEntry
                        {
                            TimestampUtc = DateTimeOffset.UtcNow,
                            Mode = OrganizeMode.Move,
                            SourcePath = item.SourcePath,
                            DestinationPath = item.DestinationPath,
                        }, cancellationToken).ConfigureAwait(false);
                    }

                    var ok = new OrganizeItemResult
                    {
                        PlanItem = item,
                        Status = ItemResultStatus.Completed,
                        Message = "OK",
                        StartedUtc = startedItem,
                        EndedUtc = DateTimeOffset.UtcNow,
                        Bytes = bytes,
                        Simulated = false,
                    };
                    results.Add(ok);
                    callbacks?.OnItemCompleted?.Invoke(ok);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    errors++;
                    callbacks?.OnLog?.Invoke(new LogEntry
                    {
                        Timestamp = DateTimeOffset.UtcNow,
                        Level = LogLevel.Error,
                        Message = $"Error: '{item.SourcePath}' -> '{item.DestinationPath}': {ex.Message}",
                    });

                    var err = new OrganizeItemResult
                    {
                        PlanItem = item,
                        Status = ItemResultStatus.Error,
                        Message = ex.Message,
                        StartedUtc = startedItem,
                        EndedUtc = DateTimeOffset.UtcNow,
                        Simulated = false,
                        ErrorType = ex.GetType().Name,
                    };
                    results.Add(err);
                    callbacks?.OnItemCompleted?.Invoke(err);
                }
            }
        }
        catch (OperationCanceledException)
        {
            runStatus = RunStatus.Canceled;
            callbacks?.OnLog?.Invoke(new LogEntry
            {
                Timestamp = DateTimeOffset.UtcNow,
                Level = LogLevel.Warn,
                Message = "Execution canceled by user.",
            });

            // Mark remaining as skipped for reporting clarity.
            int processed = results.Count;
            for (int i = processed; i < plan.Count; i++)
            {
                var item = plan[i];
                var r = new OrganizeItemResult
                {
                    PlanItem = item,
                    Status = ItemResultStatus.Skipped,
                    Message = "Not processed (canceled).",
                    StartedUtc = DateTimeOffset.UtcNow,
                    EndedUtc = DateTimeOffset.UtcNow,
                    Simulated = options.DryRun,
                };
                results.Add(r);
                skipped++;
            }
        }
        finally
        {
            if (txWriter is not null)
            {
                await txWriter.FlushAsync(cancellationToken).ConfigureAwait(false);
                await txWriter.DisposeAsync().ConfigureAwait(false);
            }
        }

        DateTimeOffset ended = DateTimeOffset.UtcNow;
        var summary = new OrganizeSummary
        {
            Scanned = plan.Count,
            Planned = plan.Count(p => p.Status is PlanItemStatus.Planned or PlanItemStatus.DuplicateRenamed),
            Completed = completed,
            Skipped = skipped,
            DuplicatesRenamed = duplicates,
            Errors = errors,
            Elapsed = ended - started,
        };

        callbacks?.OnProgress?.Invoke(plan.Count, plan.Count);
        callbacks?.OnLog?.Invoke(new LogEntry
        {
            Timestamp = ended,
            Level = LogLevel.Info,
            Message = $"Execution finished. Status={runStatus}, Completed={completed}, Skipped={skipped}, Errors={errors}, Elapsed={summary.Elapsed}",
        });

        return new RunReport
        {
            TargetFolder = targetFolder,
            ConfigPath = configPath,
            Options = options,
            StartedUtc = started,
            EndedUtc = ended,
            Status = runStatus,
            Summary = summary,
            ItemResults = results,
            TransactionLogPath = options.DryRun ? null : transactionLogPath,
        };
    }

    private static long CopyFile(string source, string destination)
    {
        var fi = new FileInfo(source);
        File.Copy(source, destination);
        return fi.Exists ? fi.Length : 0;
    }

    private static bool TryMove(string source, string destination, OrganizeOptions options, out long? bytes, out string? message)
    {
        bytes = null;
        message = null;

        try
        {
            var fi = new FileInfo(source);
            File.Move(source, destination);
            bytes = fi.Exists ? fi.Length : null;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (!options.FallbackToCopyDeleteOnMoveFailure)
            {
                message = ex.Message;
                return false;
            }

            try
            {
                bytes = CopyFile(source, destination);
                File.Delete(source);
                message = "Move failed; performed Copy + Delete fallback.";
                return true;
            }
            catch (Exception fallbackEx)
            {
                message = $"Move failed ({ex.Message}); fallback Copy+Delete failed ({fallbackEx.Message}).";
                return false;
            }
        }
    }

    private static async Task WriteTxAsync(StreamWriter? writer, TransactionLogEntry entry, CancellationToken cancellationToken)
    {
        if (writer is null)
        {
            return;
        }

        string line = JsonSerializer.Serialize(entry, JsonOptions);
        await writer.WriteLineAsync(line.AsMemory(), cancellationToken).ConfigureAwait(false);
    }
}


