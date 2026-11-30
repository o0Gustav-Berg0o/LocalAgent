// Finished code (Course 2, Lesson 1, Exercise 7 step 6): Features/Workspace/WorkingFolderPrompt.cs.
// The screen.
namespace LocalAgent.Features.Workspace;

public static class WorkingFolderPrompt
{
    // Asks "Working folder [<default>]:" until WorkingFolder.Check accepts an answer (and the user
    // says yes to a NeedsYes folder), then calls RecentFolders.Remember. Returns the full path, or
    // null if the user cancels or the input is closed.
    public static string? Choose(string mainFolder, TextReader input, TextWriter output)
    {
        // The default: the most recent folder that still exists, or the folder the app started in.
        var recent = RecentFolders.Load(mainFolder);
        if (recent.Count > 0 && !Directory.Exists(recent[0]))
            output.WriteLine($"The last working folder, {recent[0]}, no longer exists.");
        var fallback = recent.FirstOrDefault(Directory.Exists) ?? Environment.CurrentDirectory;

        while (true)
        {
            output.Write($"Working folder [{fallback}]: ");
            var line = input.ReadLine();
            if (line is null || line.Trim().Equals("cancel", StringComparison.OrdinalIgnoreCase))
                return null;

            var answer = line.Trim().Length == 0 ? fallback : line.Trim();
            var check = WorkingFolder.Check(answer, mainFolder);

            if (check.Verdict == FolderVerdict.Refused)
            {
                output.WriteLine($"Refused: {check.Reason}");
                continue;
            }

            if (check.Verdict == FolderVerdict.NeedsYes)
            {
                output.Write($"{check.Reason} Work there anyway? Type 'yes' to continue: ");
                if (input.ReadLine()?.Trim() != "yes")
                    continue;
            }

            var full = Path.GetFullPath(answer.Trim('"'));
            RecentFolders.Remember(mainFolder, full);
            return full;
        }
    }
}
