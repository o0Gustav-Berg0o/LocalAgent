// Finished code (Course 2, Lesson 1, Exercise 2 Part F): Features/FirstRun/InstalledPrompt.cs.
// The screen. The checks go through ScanRows.Apply, so this file only asks and prints.
using System.Globalization;

namespace LocalAgent.Features.FirstRun;

public static class InstalledPrompt
{
    // Takes the result of ScanReviewScreen.Review and returns it with these two answers added.
    // mainFolder is the one Scan was given: null on a first run.
    // Returns null if the user types "cancel" or the input is closed.
    public static ReviewResult? Ask(ReviewResult reviewed, string? mainFolder, TextReader input, TextWriter output)
    {
        var info = reviewed.Info;
        var changed = reviewed.ChangedByUser.ToList();

        // 1. llama-server.
        while (true)
        {
            if (info.LlamaServerPath is { } found)
            {
                output.Write($"llama-server [{found}]: ");
            }
            else
            {
                var places = mainFolder is null ? "on PATH or as a running program" : $"on PATH, as a running program, or in {Path.Combine(mainFolder, "llama.cpp")}";
                output.WriteLine($"llama-server was not found {places}.");
                output.Write("If it is installed, type the path to llama-server.exe, or start the server and type 'rescan'. Press Enter if it is not installed: ");
            }

            var line = input.ReadLine();
            if (line is null || line.Trim().Equals("cancel", StringComparison.OrdinalIgnoreCase))
                return null;
            line = line.Trim();

            if (line.Length == 0)
                break;   // keeps the scan's answer; with nothing found, that means not installed

            if (line.Equals("rescan", StringComparison.OrdinalIgnoreCase))
            {
                // Only this question, not a full scan.
                info = info with { LlamaServerPath = MachineScanner.FindLlamaServer(mainFolder) };
                continue;
            }

            var (updated, error) = ScanRows.Apply(info, "llamaServerPath", line);
            if (error is not null)
            {
                output.WriteLine(error);
                continue;
            }

            info = updated;
            AddOnce(changed, "llamaServerPath");
            break;
        }

        // 2. Models.
        while (true)
        {
            if (info.ModelFiles.Count > 0)
            {
                output.WriteLine("Models found:");
                var number = 1;
                foreach (var model in info.ModelFiles)
                {
                    var size = model.SizeGb is { } gb ? string.Create(CultureInfo.InvariantCulture, $"{gb:F1} GB") : "size unknown";
                    output.WriteLine($"  {number++,2}  {model.Name,-36} {size,10}   {model.Source}");
                }
                output.Write("Enter keeps this list. Type a path to add a .gguf file or a folder, or 'none': ");
            }
            else
            {
                // Where the scan looked, so the user knows why nothing was found, and what to type.
                output.WriteLine("No model files found. The scan looked in:");
                foreach (var (_, folder) in MachineScanner.ModelFolders(mainFolder))
                    output.WriteLine($"  {folder}");
                if (info.OllamaFolder is { } ollama)
                    output.WriteLine($"  {ollama} (Ollama is installed, but has no models)");
                output.Write("Type a path to a .gguf file or a folder, or press Enter if you have no model: ");
            }

            var line = input.ReadLine();
            if (line is null || line.Trim().Equals("cancel", StringComparison.OrdinalIgnoreCase))
                return null;
            line = line.Trim();

            if (line.Length == 0)
                break;

            var (updated, error) = ScanRows.Apply(info, "modelFiles", line);
            if (error is not null)
            {
                output.WriteLine(error);
                continue;
            }

            info = updated;
            AddOnce(changed, "modelFiles");

            if (line.Equals("none", StringComparison.OrdinalIgnoreCase))
                break;   // "none" also ends the question
        }

        return new ReviewResult(info, changed);
    }

    private static void AddOnce(List<string> list, string key)
    {
        if (!list.Contains(key))
            list.Add(key);
    }
}
