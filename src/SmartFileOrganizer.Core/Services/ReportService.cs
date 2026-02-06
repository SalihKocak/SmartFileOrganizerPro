using System.Text;
using System.Text.Json;
using SmartFileOrganizer.Core.Models;

namespace SmartFileOrganizer.Core.Services;

public sealed class ReportService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
    };

    public async Task ExportJsonAsync(RunReport report, string outputPath, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath) ?? ".");
        string json = JsonSerializer.Serialize(report, JsonOptions);
        await File.WriteAllTextAsync(outputPath, json, cancellationToken).ConfigureAwait(false);
    }

    public async Task ExportCsvAsync(RunReport report, string outputPath, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath) ?? ".");

        var sb = new StringBuilder();
        sb.AppendLine($"# TargetFolder,{Escape(report.TargetFolder)}");
        sb.AppendLine($"# ConfigPath,{Escape(report.ConfigPath)}");
        sb.AppendLine($"# StartedUtc,{report.StartedUtc:O}");
        sb.AppendLine($"# EndedUtc,{report.EndedUtc:O}");
        sb.AppendLine($"# Status,{report.Status}");
        sb.AppendLine($"# Mode,{report.Options.Mode}");
        sb.AppendLine($"# DryRun,{report.Options.DryRun}");
        sb.AppendLine($"# Recursive,{report.Options.Recursive}");
        sb.AppendLine($"# SkipHiddenOrSystem,{report.Options.SkipHiddenOrSystem}");
        sb.AppendLine($"# PreserveSubfolderStructure,{report.Options.PreserveSubfolderStructure}");
        sb.AppendLine();

        sb.AppendLine(string.Join(',',
            "SourcePath",
            "Extension",
            "Category",
            "DestinationPath",
            "PlanStatus",
            "ResultStatus",
            "Message",
            "StartedUtc",
            "EndedUtc",
            "Bytes",
            "Simulated",
            "ErrorType"));

        foreach (var item in report.ItemResults)
        {
            cancellationToken.ThrowIfCancellationRequested();

            sb.AppendLine(string.Join(',',
                Escape(item.PlanItem.SourcePath),
                Escape(item.PlanItem.Extension),
                Escape(item.PlanItem.Category),
                Escape(item.PlanItem.DestinationPath),
                Escape(item.PlanItem.Status.ToString()),
                Escape(item.Status.ToString()),
                Escape(item.Message ?? string.Empty),
                item.StartedUtc.ToString("O"),
                item.EndedUtc.ToString("O"),
                item.Bytes?.ToString() ?? string.Empty,
                item.Simulated ? "true" : "false",
                Escape(item.ErrorType ?? string.Empty)));
        }

        await File.WriteAllTextAsync(outputPath, sb.ToString(), cancellationToken).ConfigureAwait(false);
    }

    private static string Escape(string value)
    {
        if (value.Contains('"') || value.Contains(',') || value.Contains('\n') || value.Contains('\r'))
        {
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        return value;
    }
}


