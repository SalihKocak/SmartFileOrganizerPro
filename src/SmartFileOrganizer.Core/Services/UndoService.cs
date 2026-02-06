using System.Text.Json;
using SmartFileOrganizer.Core.Models;
using SmartFileOrganizer.Core.Utils;

namespace SmartFileOrganizer.Core.Services;

public sealed class UndoService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public async Task<UndoResult> UndoAsync(
        string transactionLogPath,
        Action<LogEntry>? onLog,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(transactionLogPath))
        {
            throw new ArgumentException("Transaction log path is required.", nameof(transactionLogPath));
        }

        if (!File.Exists(transactionLogPath))
        {
            throw new FileNotFoundException("Transaction log not found.", transactionLogPath);
        }

        DateTimeOffset started = DateTimeOffset.UtcNow;
        onLog?.Invoke(new LogEntry
        {
            Timestamp = started,
            Level = LogLevel.Info,
            Message = $"Undo started. TransactionLog='{transactionLogPath}'",
        });

        string[] lines = await File.ReadAllLinesAsync(transactionLogPath, cancellationToken).ConfigureAwait(false);
        var entries = new List<TransactionLogEntry>(lines.Length);
        foreach (string line in lines)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            try
            {
                var entry = JsonSerializer.Deserialize<TransactionLogEntry>(line, JsonOptions);
                if (entry is not null)
                {
                    entries.Add(entry);
                }
            }
            catch
            {
                // Ignore malformed lines to keep undo resilient.
            }
        }

        entries.Reverse(); // undo in reverse order

        int revertedMoves = 0;
        int deletedCopies = 0;
        int errors = 0;

        foreach (var entry in entries)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                if (entry.Mode == OrganizeMode.Copy)
                {
                    if (File.Exists(entry.DestinationPath))
                    {
                        File.Delete(entry.DestinationPath);
                        deletedCopies++;
                        onLog?.Invoke(new LogEntry
                        {
                            Timestamp = DateTimeOffset.UtcNow,
                            Level = LogLevel.Info,
                            Message = $"Undo copy: deleted '{entry.DestinationPath}'",
                        });
                    }
                    else
                    {
                        onLog?.Invoke(new LogEntry
                        {
                            Timestamp = DateTimeOffset.UtcNow,
                            Level = LogLevel.Warn,
                            Message = $"Undo copy: destination missing, nothing to delete: '{entry.DestinationPath}'",
                        });
                    }

                    continue;
                }

                // Move undo: destination -> source
                if (!File.Exists(entry.DestinationPath))
                {
                    onLog?.Invoke(new LogEntry
                    {
                        Timestamp = DateTimeOffset.UtcNow,
                        Level = LogLevel.Warn,
                        Message = $"Undo move: destination missing, cannot revert: '{entry.DestinationPath}'",
                    });
                    continue;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(entry.SourcePath) ?? ".");

                // If something already exists at the original path, rename the undo target to avoid overwrite.
                string destSource = entry.SourcePath;
                if (File.Exists(destSource))
                {
                    var reserved = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    var resolution = DuplicateNameResolver.Resolve(destSource, File.Exists, reserved);
                    destSource = resolution.FinalPath;
                }

                File.Move(entry.DestinationPath, destSource);
                revertedMoves++;

                onLog?.Invoke(new LogEntry
                {
                    Timestamp = DateTimeOffset.UtcNow,
                    Level = LogLevel.Info,
                    Message = $"Undo move: '{entry.DestinationPath}' -> '{destSource}'",
                });
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                errors++;
                onLog?.Invoke(new LogEntry
                {
                    Timestamp = DateTimeOffset.UtcNow,
                    Level = LogLevel.Error,
                    Message = $"Undo error: {ex.Message}",
                });
            }
        }

        DateTimeOffset ended = DateTimeOffset.UtcNow;
        onLog?.Invoke(new LogEntry
        {
            Timestamp = ended,
            Level = LogLevel.Info,
            Message = $"Undo finished. RevertedMoves={revertedMoves}, DeletedCopies={deletedCopies}, Errors={errors}, Elapsed={ended - started}",
        });

        return new UndoResult
        {
            RevertedMoves = revertedMoves,
            DeletedCopies = deletedCopies,
            Errors = errors,
            Elapsed = ended - started,
        };
    }
}


