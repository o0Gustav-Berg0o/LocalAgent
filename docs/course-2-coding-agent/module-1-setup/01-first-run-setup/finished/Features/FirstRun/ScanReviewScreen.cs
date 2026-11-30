// Finished code (Course 2, Lesson 1, Exercise 2 Part E): Features/FirstRun/ScanReviewScreen.cs.
// The screen: it prints the table and reads the answers, through a TextReader and a TextWriter,
// so a test can drive it with scripted input.
using System.Globalization;

namespace LocalAgent.Features.FirstRun;

public static class ScanReviewScreen
{
    // Returns the reviewed facts, or null if the user types "cancel" or the input is closed.
    public static ReviewResult? Review(ReviewResult start, TextReader input, TextWriter output)
    {
        var info = start.Info;
        var changed = start.ChangedByUser.ToList();

        // 0. Values carried over from the earlier scan are named before anything else.
        if (changed.Count > 0)
        {
            var rows = ScanRows.ToRows(info, changed);
            var carried = changed.Select(key => rows.FirstOrDefault(r => r.Key == key) is { } row ? $"{row.Label} {row.Value}" : key);
            output.WriteLine($"From your earlier scan: {string.Join(", ", carried)} (you set it).");
        }

        // 1. A capped VRAM value is asked for first (README section 3.9).
        if (info.VramIsLowerBound)
        {
            var shown = string.Create(CultureInfo.InvariantCulture, $"{info.VramGb ?? 0:0.#}");
            var answer = AskValue(info, "vramGb",
                $"VRAM: at least {shown} GB (Windows caps this value). Enter keeps {shown}, or type the value from your GPU's specification: ",
                input, output);
            if (answer is null)
                return null;
            if (answer.Value.Changed)
            {
                info = answer.Value.Info;
                AddOnce(changed, "vramGb");
            }
        }

        while (true)
        {
            // 2. The table, then the question.
            PrintTable(ScanRows.ToRows(info, changed), output);
            output.Write("Type a row name to change it, or press Enter to accept: ");
            var line = input.ReadLine();
            if (line is null || line.Trim().Equals("cancel", StringComparison.OrdinalIgnoreCase))
                return null;

            line = line.Trim();
            if (line.Length == 0)
                return new ReviewResult(info, changed);

            if (!ScanRows.EditableRows.TryGetValue(line, out var key))
            {
                output.WriteLine($"'{line}' cannot be changed here. You can change RAM and VRAM; llama-server and the models come next.");
                continue;
            }

            // 3. One row: "RAM [32 GB]:". Enter keeps the value; an error asks again.
            var label = ScanRows.ToRows(info, changed).First(r => r.Key == key);
            var result = AskValue(info, key, $"{label.Label} [{label.Value}]: ", input, output);
            if (result is null)
                return null;
            if (result.Value.Changed)
            {
                info = result.Value.Info;
                AddOnce(changed, key);
            }

            // 4. The loop prints the table again, with the changed row marked "(you)".
        }
    }

    // Asks for one value until it is valid. Null: cancelled or closed input.
    private static (MachineInfo Info, bool Changed)? AskValue(MachineInfo info, string key, string prompt, TextReader input, TextWriter output)
    {
        while (true)
        {
            output.Write(prompt);
            var typed = input.ReadLine();
            if (typed is null || typed.Trim().Equals("cancel", StringComparison.OrdinalIgnoreCase))
                return null;
            if (typed.Trim().Length == 0)
                return (info, false);

            var (updated, error) = ScanRows.Apply(info, key, typed);
            if (error is null)
                return (updated, true);

            output.WriteLine(error);
        }
    }

    private static void PrintTable(IReadOnlyList<ScanRow> rows, TextWriter output)
    {
        output.WriteLine();
        output.WriteLine($"{"Scan result",-48} Source");
        foreach (var row in rows)
        {
            var value = row.ChangedByUser ? $"{row.Value} (you)" : row.Value;
            output.WriteLine($"  {row.Label,-14} {value,-31} {row.Source}");
        }
        output.WriteLine();
    }

    private static void AddOnce(List<string> list, string key)
    {
        if (!list.Contains(key))
            list.Add(key);
    }
}
