// Finished code (Course 2, Lesson 1, Exercise 4 step 6): Features/FirstRun/ScanStore.cs.
using System.Text.Json;

namespace LocalAgent.Features.FirstRun;

public static class ScanStore
{
    private const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
    };

    // The local AppData folder, not the roaming one: a hardware scan belongs to one machine.
    public static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LocalAgent", "last-scan.json");

    // Missing file: (null, null). A file that cannot be parsed, or has a version this app does not
    // know: (null, a warning), and the file stays on disk untouched. The wizard then runs as a first run.
    public static (LastScan? Scan, string? Warning) Load() => Load(FilePath);

    public static (LastScan? Scan, string? Warning) Load(string path)
    {
        if (!File.Exists(path))
            return (null, null);

        try
        {
            var scan = JsonSerializer.Deserialize<LastScan>(File.ReadAllText(path), JsonOptions);
            if (scan is null || scan.Info is null || string.IsNullOrWhiteSpace(scan.MainFolder))
                return (null, $"{path} is incomplete; setup runs as a first run. The file was not changed.");
            if (scan.Version != CurrentVersion)
                return (null, $"{path} has version {scan.Version}, which this app does not know; setup runs as a first run.");
            return (scan with { UserSetValues = scan.UserSetValues ?? [] }, null);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return (null, $"{path} could not be read ({ex.Message}); setup runs as a first run. The file was not changed.");
        }
    }

    // Indented JSON with camelCase names. Creates the LocalAgent folder in LocalAppData if it is
    // missing. Called only after a completed setup.
    public static void Save(LastScan scan) => Save(scan, FilePath);

    public static void Save(LastScan scan, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(scan with { Version = CurrentVersion }, JsonOptions));
    }
}
