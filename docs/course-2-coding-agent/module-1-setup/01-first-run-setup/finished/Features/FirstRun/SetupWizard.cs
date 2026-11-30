// Finished code (Course 2, Lesson 1, Exercise 7): Features/FirstRun/SetupWizard.cs.
// The wizard is a screen file: it asks and prints. The decisions are in the logic files it calls.
using System.Globalization;
using LocalAgent.Shared.Config;
using LocalAgent.Shared.Download;

namespace LocalAgent.Features.FirstRun;

// What a completed setup gives back. The caller saves both files.
public record SetupResult(AppConfig Config, LastScan Scan);

public static class SetupWizard
{
    // Returns the result, or null if the user cancels. The caller saves; this method writes
    // nothing except a main folder the user agreed to create, and a downloaded model after its own yes.
    public static Task<SetupResult?> RunAsync(AppConfig current) =>
        RunAsync(current, Console.In, Console.Out, CancellationToken.None);

    // The same, with the input and output given, so a test can drive it.
    public static async Task<SetupResult?> RunAsync(AppConfig current, TextReader input, TextWriter output, CancellationToken cancellationToken)
    {
        // 1. The earlier scan (README section 3.9).
        var (earlier, warning) = ScanStore.Load();
        if (warning is not null)
            output.WriteLine($"[setup] {warning}");
        if (earlier is not null)
            output.WriteLine($"Earlier scan from {earlier.ScannedAt:yyyy-MM-dd}, main folder {earlier.MainFolder}.");

        // 2. The main folder the scan may use: a real one, never a default (README section 5.13).
        string? knownFolder = null;
        if (current.SetupCompleted && Directory.Exists(current.MainFolder))
            knownFolder = current.MainFolder;
        else if (earlier is not null && Directory.Exists(earlier.MainFolder))
            knownFolder = earlier.MainFolder;
        else if (earlier is not null)
            output.WriteLine($"The earlier main folder, {earlier.MainFolder}, no longer exists.");

        // 3 to 6. Scan, carry over, verify, and ask what is installed.
        output.WriteLine("Scanning the machine (read-only)...");
        var scanned = MachineScanner.Scan(knownFolder, output.WriteLine);
        var start = ScanRows.CarryOver(scanned, earlier);

        var reviewed = ScanReviewScreen.Review(start, input, output);
        if (reviewed is null)
            return null;
        reviewed = InstalledPrompt.Ask(reviewed, knownFolder, input, output);
        if (reviewed is null)
            return null;
        var info = reviewed.Info;

        // 7. What the machine cannot answer. Each question shows the current value; Enter keeps it.
        var purpose = AskChoice("What will you mainly use the agent for? (coding, writing, mixed)", current.Purpose, ["coding", "writing", "mixed"], input, output);
        if (purpose is null)
            return null;
        var patience = AskChoice("How patient are you with slow answers? (fast, balanced, thorough)", current.Patience, ["fast", "balanced", "thorough"], input, output);
        if (patience is null)
            return null;
        var mainFolder = AskMainFolder(knownFolder ?? current.MainFolder, info, input, output);
        if (mainFolder is null)
            return null;

        // 8. A main folder the scan did not see: check only that folder, without a full scan.
        if (!string.Equals(mainFolder, knownFolder, StringComparison.OrdinalIgnoreCase))
        {
            var (checkedInfo, added) = MachineScanner.CheckMainFolder(info, mainFolder);
            foreach (var line in added)
                output.WriteLine($"Found {line}.");
            info = checkedInfo;
        }

        // 9 and 10. The suggestion and the install guide.
        var suggestion = ModelSuggester.Suggest(info);
        output.WriteLine();
        output.WriteLine($"Suggested: a model of {suggestion.ModelKind}, with a context of {suggestion.ContextSize}.");
        output.WriteLine(suggestion.Reason);
        output.WriteLine();
        output.WriteLine(InstallGuide.Build(info, suggestion, mainFolder));

        // A model the user already has, and that fits, is offered before any download.
        var chatModelFile = current.ChatModelFile is { } kept && File.Exists(kept) ? kept : null;
        var fitting = info.ModelFiles.Where(m => ModelSuggester.Fits(m, suggestion)).ToList();
        if (fitting.Count > 0)
        {
            output.WriteLine("These models fit the suggestion:");
            for (var i = 0; i < fitting.Count; i++)
                output.WriteLine($"  {i + 1}  {fitting[i].Name} ({fitting[i].Source})");
            output.Write("Type a number to use one, or press Enter to keep the current choice: ");
            var line = input.ReadLine();
            if (line is null)
                return null;
            if (int.TryParse(line.Trim(), out var number) && number >= 1 && number <= fitting.Count)
                chatModelFile = fitting[number - 1].Path;
        }

        // 11. No model chosen: offer the guarded download.
        if (chatModelFile is null)
        {
            var downloaded = await OfferDownloadAsync(Path.Combine(mainFolder, "models"), input, output, cancellationToken);
            if (downloaded is not null)
                chatModelFile = downloaded;
        }

        // 12. The new config and the scan to keep. The caller saves both.
        var userSet = reviewed.ChangedByUser.ToArray();
        var config = current with
        {
            Purpose = purpose,
            Patience = patience,
            MainFolder = mainFolder,
            RamGb = info.TotalRamGb,
            VramGb = info.VramGb,
            LlamaServerPath = info.LlamaServerPath,
            ChatModelFile = chatModelFile,
            SetupCompleted = true,
            UserSetValues = userSet,
        };
        var scan = new LastScan(1, DateTimeOffset.Now, mainFolder, info, userSet);
        return new SetupResult(config, scan);
    }

    // Asks until the answer is one of the choices. Enter keeps the current value. Null: cancelled.
    private static string? AskChoice(string question, string current, string[] choices, TextReader input, TextWriter output)
    {
        while (true)
        {
            output.Write($"{question} [{current}]: ");
            var line = input.ReadLine();
            if (line is null || line.Trim().Equals("cancel", StringComparison.OrdinalIgnoreCase))
                return null;
            var answer = line.Trim().Length == 0 ? current : line.Trim().ToLowerInvariant();
            if (choices.Contains(answer))
                return answer;
            output.WriteLine($"Type one of: {string.Join(", ", choices)}.");
        }
    }

    // The main folder, with its drive's free space. A folder that does not exist is created only
    // after a yes (Exercise 7 step 4). Null: cancelled.
    private static string? AskMainFolder(string fallback, MachineInfo info, TextReader input, TextWriter output)
    {
        while (true)
        {
            var free = MachineScanner.FreeDiskGbFor(info, fallback);
            var freeText = free is { } gb ? string.Create(CultureInfo.InvariantCulture, $", {gb:F0} GB free on its drive") : "";
            output.Write($"Main folder for the agent's own files{freeText} [{fallback}]: ");
            var line = input.ReadLine();
            if (line is null || line.Trim().Equals("cancel", StringComparison.OrdinalIgnoreCase))
                return null;

            var answer = line.Trim().Length == 0 ? fallback : line.Trim().Trim('"');
            if (!Path.IsPathFullyQualified(answer))
            {
                output.WriteLine("Type a full path, for example C:\\Users\\you\\LocalAgent.");
                continue;
            }

            if (!Directory.Exists(answer))
            {
                output.Write($"{answer} does not exist. Create it? Type 'yes' to create it: ");
                if (input.ReadLine()?.Trim() != "yes")
                    continue;
                Directory.CreateDirectory(answer);
            }

            return Path.GetFullPath(answer);
        }
    }

    // Asks for the address of a model file, then runs the guarded download. Returns the file's
    // path, or null if the user skipped it or it did not complete.
    private static async Task<string?> OfferDownloadAsync(string modelsFolder, TextReader input, TextWriter output, CancellationToken cancellationToken)
    {
        // The wizard does not keep a list of download links: they go stale, and the user should see
        // the page they download from. The user picks the file on the model's page, and pastes its address.
        output.Write("Paste the download address of a .gguf model file, or press Enter to skip: ");
        var line = input.ReadLine()?.Trim();
        if (string.IsNullOrEmpty(line))
            return null;
        if (!Uri.TryCreate(line, UriKind.Absolute, out var source) || source.Scheme != Uri.UriSchemeHttps)
        {
            output.WriteLine("That is not an https address. Skipped.");
            return null;
        }

        var fileName = Path.GetFileName(source.LocalPath);
        if (!fileName.EndsWith(".gguf", StringComparison.OrdinalIgnoreCase))
        {
            output.WriteLine("The address does not end in a .gguf file name. Skipped.");
            return null;
        }

        using var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };

        // The size, if the server says it, so the consent screen can show it.
        long? size = null;
        try
        {
            using var head = new HttpRequestMessage(HttpMethod.Head, source);
            using var response = await http.SendAsync(head, cancellationToken);
            size = response.Content.Headers.ContentLength;
        }
        catch (HttpRequestException)
        {
            // Unknown size; the consent screen says so.
        }

        var download = new GuardedDownload(source, fileName, size, modelsFolder);
        var outcome = await download.RunAsync(http,
            () => DownloadConsentPrompt.Ask(source, fileName, size, modelsFolder, input, output),
            cancellationToken,
            progress => output.WriteLine($"  {progress}"));

        output.WriteLine(outcome switch
        {
            DownloadOutcome.Completed => $"Downloaded {fileName}. No checksum was published with it; trust it as much as its page.",
            DownloadOutcome.Cancelled => "Download cancelled. Nothing was written.",
            _ => $"Download stopped: {download.LastError}",
        });

        return outcome == DownloadOutcome.Completed ? Path.Combine(modelsFolder, fileName) : null;
    }
}
