using System.IO;

namespace SmartFileOrganizer.App.Infrastructure;

public static class AppPaths
{
    public static string AppDataRoot =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SmartFileOrganizerPro");

    public static string LogsDirectory => Path.Combine(AppDataRoot, "logs");

    public static string StateFilePath => Path.Combine(AppDataRoot, "last-run.json");

    public static void EnsureCreated()
    {
        Directory.CreateDirectory(AppDataRoot);
        Directory.CreateDirectory(LogsDirectory);
    }
}


