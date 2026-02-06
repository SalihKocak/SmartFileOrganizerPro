using System.Text.Json;
using SmartFileOrganizer.Core.Models;
using SmartFileOrganizer.Core.Utils;

namespace SmartFileOrganizer.Core.Services;

public sealed class ConfigService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public async Task<ConfigLoadResult> TryLoadAsync(string configPath, CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(configPath))
            {
                return new ConfigLoadResult
                {
                    Success = false,
                    Categories = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase),
                    Errors = ["Config path is empty."],
                };
            }

            if (!File.Exists(configPath))
            {
                return new ConfigLoadResult
                {
                    Success = false,
                    Categories = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase),
                    Errors = [$"Config file not found: {configPath}"],
                };
            }

            string json = await File.ReadAllTextAsync(configPath, cancellationToken).ConfigureAwait(false);
            var raw = JsonSerializer.Deserialize<Dictionary<string, string[]>>(json, JsonOptions);

            if (raw is null)
            {
                return new ConfigLoadResult
                {
                    Success = false,
                    Categories = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase),
                    Errors = ["Config file is empty or invalid JSON."],
                };
            }

            var errors = new List<string>();
            var normalized = NormalizeAndValidate(raw, errors);

            return new ConfigLoadResult
            {
                Success = errors.Count == 0,
                Categories = normalized,
                Errors = errors,
            };
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return new ConfigLoadResult
            {
                Success = false,
                Categories = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase),
                Errors = [$"Failed to load config: {ex.Message}"],
            };
        }
    }

    public async Task SaveAsync(
        string configPath,
        IReadOnlyDictionary<string, IReadOnlyList<string>> categories,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(configPath))
        {
            throw new ArgumentException("Config path is required.", nameof(configPath));
        }

        var errors = new List<string>();
        var normalized = NormalizeAndValidate(categories, errors);
        if (errors.Count > 0)
        {
            throw new InvalidOperationException("Config is invalid: " + string.Join("; ", errors));
        }

        Directory.CreateDirectory(Path.GetDirectoryName(configPath) ?? ".");

        var sorted = normalized
            .OrderBy(kvp => kvp.Key, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value.ToArray(),
                StringComparer.OrdinalIgnoreCase);

        string json = JsonSerializer.Serialize(sorted, JsonOptions);
        await File.WriteAllTextAsync(configPath, json, cancellationToken).ConfigureAwait(false);
    }

    public static string NormalizeExtension(string extension) => ExtensionUtils.Normalize(extension);

    private static IReadOnlyDictionary<string, IReadOnlyList<string>> NormalizeAndValidate(
        IReadOnlyDictionary<string, string[]> raw,
        List<string> errors)
    {
        var tmp = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var (categoryRaw, extsRaw) in raw)
        {
            string category = (categoryRaw ?? string.Empty).Trim();
            if (category.Length == 0)
            {
                errors.Add("Category name cannot be empty.");
                continue;
            }

            if (extsRaw is null)
            {
                errors.Add($"Category '{category}' has null extensions array.");
                continue;
            }

            var list = new List<string>();
            foreach (var ext in extsRaw)
            {
                string n = ExtensionUtils.Normalize(ext ?? string.Empty);
                if (n.Length == 0)
                {
                    errors.Add($"Category '{category}' contains an empty extension.");
                    continue;
                }
                list.Add(n);
            }

            list = list.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
            if (list.Count == 0)
            {
                errors.Add($"Category '{category}' must contain at least one extension.");
                continue;
            }

            tmp[category] = list;
        }

        // Detect duplicates across categories.
        var extToCategory = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (category, exts) in tmp)
        {
            foreach (var ext in exts)
            {
                if (!extToCategory.TryAdd(ext, category))
                {
                    errors.Add($"Extension '{ext}' is listed in multiple categories ('{extToCategory[ext]}' and '{category}').");
                }
            }
        }

        return tmp.ToDictionary(kvp => kvp.Key, kvp => (IReadOnlyList<string>)kvp.Value, StringComparer.OrdinalIgnoreCase);
    }

    private static IReadOnlyDictionary<string, IReadOnlyList<string>> NormalizeAndValidate(
        IReadOnlyDictionary<string, IReadOnlyList<string>> raw,
        List<string> errors)
    {
        var converted = raw.ToDictionary(
            kvp => kvp.Key,
            kvp => kvp.Value.ToArray(),
            StringComparer.OrdinalIgnoreCase);

        return NormalizeAndValidate(converted, errors);
    }
}


