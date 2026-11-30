// Finished code (Course 2, Lesson 1, Exercise 7 step 6): Features/Workspace/RecentFolders.cs.
// Logic, no Console.
using System.Text.Json;

namespace LocalAgent.Features.Workspace;

public static class RecentFolders
{
    private const int Keep = 5;

    // recent.json in the main folder: a JSON array of full paths, newest first, at most five.
    // A missing or broken file gives an empty list, not an error.
    public static IReadOnlyList<string> Load(string mainFolder)
    {
        var path = FilePath(mainFolder);
        try
        {
            if (!File.Exists(path))
                return [];
            var folders = JsonSerializer.Deserialize<string[]>(File.ReadAllText(path)) ?? [];
            return folders.Where(f => !string.IsNullOrWhiteSpace(f)).Take(Keep).ToList();
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    // Puts the folder first, removes a duplicate (case-insensitive), and keeps five.
    public static void Remember(string mainFolder, string folder)
    {
        var list = new List<string> { folder };
        list.AddRange(Load(mainFolder).Where(f => !string.Equals(f, folder, StringComparison.OrdinalIgnoreCase)));

        Directory.CreateDirectory(mainFolder);
        File.WriteAllText(FilePath(mainFolder), JsonSerializer.Serialize(list.Take(Keep), new JsonSerializerOptions { WriteIndented = true }));
    }

    private static string FilePath(string mainFolder) => Path.Combine(mainFolder, "recent.json");
}
