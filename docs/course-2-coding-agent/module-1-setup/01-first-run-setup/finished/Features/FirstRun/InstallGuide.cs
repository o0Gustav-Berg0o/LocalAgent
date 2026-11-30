// Finished code (Course 2, Lesson 1, Exercise 5): Features/FirstRun/InstallGuide.cs.
// Logic: it returns text. It starts no process and writes no file.
using System.Globalization;
using System.Text;

namespace LocalAgent.Features.FirstRun;

public static class InstallGuide
{
    // Four parts, in the order of Exercise 5 step 2. A part the scan already satisfied is left out.
    public static string Build(MachineInfo info, ModelSuggestion suggestion, string mainFolder)
    {
        var text = new StringBuilder();
        var modelsFolder = Path.Combine(mainFolder, "models");
        var llamaFolder = Path.Combine(mainFolder, "llama.cpp");
        var fitting = info.ModelFiles.Where(m => ModelSuggester.Fits(m, suggestion)).ToList();

        // Not enough space comes before anything else.
        var free = MachineScanner.FreeDiskGbFor(info, mainFolder);
        var needed = ModelSuggester.RoughSizeGb(suggestion);
        if (fitting.Count == 0 && free is { } freeGb && freeGb < needed)
            text.AppendLine(Invariant($"Not enough space: {Path.GetPathRoot(Path.GetFullPath(mainFolder))} has {freeGb:F1} GB free, and a model of this kind needs about {needed:F0} GB. Choose a main folder on another drive."))
                .AppendLine();

        text.AppendLine("What you need");
        text.AppendLine(info.LlamaServerPath is { } server
            ? $"  llama-server found at {Quote(server)}. Nothing to install."
            : $"  llama-server, the {BuildKind(info)} build.");
        text.AppendLine(fitting.Count > 0
            ? $"  A model: you already have {fitting.Count} that {(fitting.Count == 1 ? "fits" : "fit")}, for example {fitting[0].Name}."
            : "  One model file in GGUF format.");

        if (info.LlamaServerPath is null)
        {
            text.AppendLine();
            text.AppendLine("Which build");
            text.AppendLine($"  Your GPU: {info.GpuName ?? "none found"}. Pick the {BuildKind(info)} build yourself, from the");
            text.AppendLine("  official llama.cpp releases page on GitHub (ggml-org/llama.cpp, Releases). Choose it on the page,");
            text.AppendLine("  so you see what you download.");
        }

        text.AppendLine();
        text.AppendLine("Which model");
        text.AppendLine($"  {suggestion.ModelKind}, with a context of {suggestion.ContextSize}. {ModelSuggester.EstimateWarning}");

        text.AppendLine();
        text.AppendLine("Where to put files (PowerShell; each line can be copied on its own)");
        if (fitting.Count == 0)
            text.AppendLine($"  New-Item -ItemType Directory -Force -Path {Quote(modelsFolder)}");
        if (info.LlamaServerPath is null)
            text.AppendLine($"  New-Item -ItemType Directory -Force -Path {Quote(llamaFolder)}");
        if (fitting.Count == 0)
            text.AppendLine($"  Put the model file in {Quote(modelsFolder)}.");
        if (info.LlamaServerPath is null)
            text.AppendLine($"  Unzip llama-server into {Quote(llamaFolder)}. The next scan looks there.");

        text.AppendLine();
        text.AppendLine("Run /setup again after you have installed these, and the wizard will check the endpoints.");
        return text.ToString();
    }

    // "CUDA", "Vulkan", or "CPU", from GpuName and HasNvidiaSmi (README section 5.3).
    public static string BuildKind(MachineInfo info)
    {
        if (info.HasNvidiaSmi || info.GpuName?.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase) == true)
            return "CUDA";
        return info.GpuName is null ? "CPU" : "Vulkan";
    }

    // Every path in a printed command goes through this (README section 5.5).
    public static string Quote(string path) => $"\"{path}\"";

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
