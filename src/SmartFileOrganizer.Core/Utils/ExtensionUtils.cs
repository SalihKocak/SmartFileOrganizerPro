namespace SmartFileOrganizer.Core.Utils;

public static class ExtensionUtils
{
    public static string Normalize(string extension)
    {
        extension = (extension ?? string.Empty).Trim();
        if (extension.Length == 0)
        {
            return string.Empty;
        }

        if (!extension.StartsWith('.'))
        {
            extension = "." + extension;
        }

        return extension.ToLowerInvariant();
    }
}


