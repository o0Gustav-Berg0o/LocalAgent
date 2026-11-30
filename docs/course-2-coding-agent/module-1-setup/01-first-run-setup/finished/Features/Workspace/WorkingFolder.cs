// Finished code (Course 2, Lesson 1, Exercise 7 step 6): Features/Workspace/WorkingFolder.cs.
// Logic, no Console.
namespace LocalAgent.Features.Workspace;

public enum FolderVerdict { Accepted, NeedsYes, Refused }

public record FolderCheck(FolderVerdict Verdict, string Reason);

public static class WorkingFolder
{
    // The rules in README section 3.8. Reads the file system, never changes it.
    public static FolderCheck Check(string path, string mainFolder)
    {
        string full;
        try
        {
            full = Normalize(Path.GetFullPath(path.Trim().Trim('"')));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return new FolderCheck(FolderVerdict.Refused, $"'{path}' is not a valid folder path.");
        }

        if (!Directory.Exists(full))
            return new FolderCheck(FolderVerdict.Refused, $"{full} does not exist.");

        if (Path.GetPathRoot(full) is { } root && Same(full, Normalize(root)))
            return new FolderCheck(FolderVerdict.Refused, $"{full} is a drive root: the agent could read the whole drive.");

        var windows = Normalize(Environment.GetFolderPath(Environment.SpecialFolder.Windows));
        if (Same(full, windows) || IsInside(full, windows))
            return new FolderCheck(FolderVerdict.Refused, $"{full} is the Windows folder: the agent must not work on the system.");

        var main = Normalize(Path.GetFullPath(mainFolder));
        if (Same(full, main))
            return new FolderCheck(FolderVerdict.Refused, $"{full} is the agent's own main folder: it would read its own sessions and models as project files.");
        if (IsInside(full, main))
            return new FolderCheck(FolderVerdict.Refused, $"{full} is inside the agent's own main folder: it would read its own sessions and models as project files.");

        var profile = Normalize(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
        if (Same(full, profile))
            return new FolderCheck(FolderVerdict.NeedsYes, $"{full} is your user folder: the agent could read everything in it.");

        // A working folder that holds the main folder would also read the agent's own files.
        if (IsInside(main, full))
            return new FolderCheck(FolderVerdict.Refused, $"{full} contains the agent's main folder ({main}): it would read its own sessions and models as project files.");

        // A folder the app cannot write to is accepted: the read tools still work, and the write
        // tools in Module 3 fail with a clear message. Testing for it here would mean writing.
        return new FolderCheck(FolderVerdict.Accepted, "");
    }

    private static string Normalize(string path) =>
        path.Length > 3 ? path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) : path;

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private static bool IsInside(string path, string folder) =>
        path.StartsWith(folder.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
}
