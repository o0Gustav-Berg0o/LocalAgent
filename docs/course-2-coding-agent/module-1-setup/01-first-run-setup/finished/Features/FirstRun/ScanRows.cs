// Finished code (Course 2, Lesson 1, Exercise 2 Parts E and F): Features/FirstRun/ScanRows.cs.
// Logic, no Console.
using System.Globalization;

namespace LocalAgent.Features.FirstRun;

// One row of the verify screen. Key is the config name ("ramGb"), Label is what the user sees ("RAM").
public record ScanRow(string Key, string Label, string Value, string Source, bool ChangedByUser);

// The facts after the user's corrections, and the keys of the rows the user changed.
public record ReviewResult(MachineInfo Info, IReadOnlyList<string> ChangedByUser);

public static class ScanRows
{
    // The rows the user can change in the table, by the name they type. The other rows are
    // information only; llama-server and the models are changed in Part F's questions.
    public static readonly IReadOnlyDictionary<string, string> EditableRows =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["ram"] = "ramGb", ["vram"] = "vramGb" };

    // Where the review starts (README section 3.9, "An earlier scan").
    public static ReviewResult CarryOver(MachineInfo scanned, LastScan? earlier)
    {
        if (earlier is null)
            return new ReviewResult(scanned, []);

        var info = scanned;
        var sources = new Dictionary<string, string>(scanned.Sources);
        var changed = new List<string>();

        // A value the user corrected last time is used again instead of the new scan's value.
        foreach (var key in earlier.UserSetValues)
        {
            switch (key)
            {
                case "ramGb":
                    info = info with { TotalRamGb = earlier.Info.TotalRamGb };
                    break;
                case "vramGb":
                    info = info with { VramGb = earlier.Info.VramGb, VramIsLowerBound = false };
                    break;
                case "llamaServerPath":
                    info = info with { LlamaServerPath = earlier.Info.LlamaServerPath };   // null: the user said none
                    break;
                case "modelFiles":
                    var typedEarlier = earlier.Info.ModelFiles
                        .Where(m => m.Source == "you" && File.Exists(m.Path) && !info.ModelFiles.Any(x => SamePath(x.Path, m.Path)));
                    info = info with { ModelFiles = [.. info.ModelFiles, .. typedEarlier] };
                    break;
                default:
                    continue;   // a key this version does not know
            }

            if (!changed.Contains(key))
                changed.Add(key);
        }

        // The scan found no llama-server, for example because the server ran during the last
        // setup but not now. The earlier path is used if the file is still there.
        if (info.LlamaServerPath is null && !earlier.UserSetValues.Contains("llamaServerPath")
            && earlier.Info.LlamaServerPath is { } earlierPath && File.Exists(earlierPath))
        {
            info = info with { LlamaServerPath = earlierPath };
            sources["llamaServerPath"] = "earlier scan";
        }

        return new ReviewResult(info with { Sources = sources }, changed);
    }

    // The rows in the order of the table in README section 3.4.
    // An unknown value is shown as "unknown", never as 0 or an empty string.
    public static IReadOnlyList<ScanRow> ToRows(MachineInfo info, IReadOnlyList<string> changedByUser)
    {
        string Source(string key, string sourceKey) =>
            changedByUser.Contains(key) ? "you" : info.Sources.GetValueOrDefault(sourceKey, "");

        var freeDisk = info.FreeDiskGbByDrive.Count == 0
            ? "unknown"
            : string.Join(", ", info.FreeDiskGbByDrive.Select(d => $"{d.Key.TrimEnd('\\')} {d.Value:F0} GB"));

        var models = info.ModelFiles.Count == 0
            ? "none found"
            : $"{info.ModelFiles.Count} {(info.ModelFiles.Count == 1 ? "file" : "files")}, {info.ModelFiles.Sum(m => m.SizeGb ?? 0):F1} GB";

        var endpointPorts = new[] { 8080, 8081 }.Where(info.PortsInUse.Contains).ToList();

        return
        [
            new("osName", "Windows", info.OsName ?? "unknown", Source("osName", "osName"), false),
            new("cpu", "CPU", $"{info.CpuName ?? "unknown"}, {(info.CpuCores?.ToString(CultureInfo.InvariantCulture) ?? "unknown")} cores", Source("cpu", "cpuName"), false),
            new("ramGb", "RAM", Gb(info.TotalRamGb), Source("ramGb", "totalRamGb"), changedByUser.Contains("ramGb")),
            new("gpu", "GPU", info.GpuName ?? "none found", Source("gpu", "gpu"), false),
            new("vramGb", "VRAM", info.VramIsLowerBound ? $"at least {Gb(info.VramGb)}" : Gb(info.VramGb), Source("vramGb", "gpu"), changedByUser.Contains("vramGb")),
            new("freeDisk", "Free disk", freeDisk, Source("freeDisk", "freeDiskGb"), false),
            new("llamaServerPath", "llama-server", info.LlamaServerPath ?? "not found", Source("llamaServerPath", "llamaServerPath"), changedByUser.Contains("llamaServerPath")),
            new("modelFiles", "Models", models, Source("modelFiles", "modelFiles"), changedByUser.Contains("modelFiles")),
            new("ports", "Ports in use", endpointPorts.Count == 0 ? "none of 8080, 8081" : string.Join(", ", endpointPorts), Source("ports", "portsInUse"), false),
        ];
    }

    // Checks one typed value for one row. Returns the updated facts, or an error to show.
    public static (MachineInfo Info, string? Error) Apply(MachineInfo info, string key, string typed)
    {
        typed = typed.Trim().Trim('"');

        switch (key)
        {
            case "ramGb":
                return ParseGb(typed) is { } ram
                    ? (info with { TotalRamGb = ram }, null)
                    : (info, $"'{typed}' is not a size. Type a number of GB, for example 16.");

            case "vramGb":
                // A typed value is the user's own: it is not capped, so it is not a lower bound.
                return ParseGb(typed) is { } vram
                    ? (info with { VramGb = vram, VramIsLowerBound = false }, null)
                    : (info, $"'{typed}' is not a size. Type a number of GB, for example 8.");

            case "llamaServerPath":
                if (typed.Equals("none", StringComparison.OrdinalIgnoreCase))
                    return (info with { LlamaServerPath = null }, null);
                if (!File.Exists(typed) || !Path.GetFileName(typed).Equals("llama-server.exe", StringComparison.OrdinalIgnoreCase))
                    return (info, $"No llama-server.exe at {typed}. Type the full path to the file, or 'none'.");
                return (info with { LlamaServerPath = Path.GetFullPath(typed) }, null);

            case "modelFiles":
                if (typed.Equals("none", StringComparison.OrdinalIgnoreCase))
                    return (info with { ModelFiles = [] }, null);

                IReadOnlyList<FoundModel> found;
                if (File.Exists(typed) && typed.EndsWith(".gguf", StringComparison.OrdinalIgnoreCase))
                {
                    var full = Path.GetFullPath(typed);
                    found = [new FoundModel(Path.GetFileName(full), full, MachineScanner.RealSizeGb(full), "you")];
                }
                else if (Directory.Exists(typed))
                {
                    // The scan's own rules: subfolders searched, mmproj files left out, real sizes.
                    found = MachineScanner.FindModels([("you", Path.GetFullPath(typed))]);
                }
                else
                {
                    return (info, $"{typed} does not exist. Type the path to a .gguf file or a folder, or 'none'.");
                }

                var added = found.Where(m => !info.ModelFiles.Any(x => SamePath(x.Path, m.Path))).ToList();
                if (found.Count == 0)
                    return (info, $"No .gguf file in {typed}.");
                return (info with { ModelFiles = [.. info.ModelFiles, .. added] }, null);

            default:
                return (info, "This row cannot be changed.");
        }
    }

    // "16", "16.5" or "16,5": a positive size up to 4096 GB, or null.
    private static double? ParseGb(string typed) =>
        double.TryParse(typed.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var gb) && gb is > 0 and <= 4096
            ? gb
            : null;

    private static string Gb(double? value) =>
        value is { } gb ? string.Create(CultureInfo.InvariantCulture, $"{gb:0.#} GB") : "unknown";

    private static bool SamePath(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
