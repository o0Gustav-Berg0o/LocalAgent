// Finished code (Course 2, Lesson 1, Exercise 3): Features/FirstRun/ModelSuggestion.cs.
namespace LocalAgent.Features.FirstRun;

public record ModelSuggestion(
    string HardwareClass,   // a label such as "gpu-6to8gb"
    string ModelKind,       // what kind of model, for example "about 4B"
    string ContextSize,     // for example "8192 tokens"
    string Reason,          // shown to the user
    bool IsEstimate         // always true in this course; the estimate is never presented as exact
);

public static class ModelSuggester
{
    public const string EstimateWarning = "This is an estimate. Test the model on your machine.";

    // The table from README section 3.3, highest class first. The first match wins, and the last
    // rule matches everything, so an unknown machine falls to the safe default. MaxModelGb is the
    // largest model file that fits the class, about half a GB per billion parameters at 4 bits,
    // with room for the cache.
    private static readonly (string Label, double MinVramGb, string Kind, string Context, double MaxModelGb)[] Rules =
    [
        ("gpu-24gb-plus", 24, "14B or larger", "16384 tokens", 20),
        ("gpu-12to16gb", 12, "about 8B", "8192 tokens", 9),
        ("gpu-6to8gb", 6, "about 4B", "8192 tokens", 5),
        ("cpu-only", 0, "1B to 3B", "4096 tokens", 2.5),
    ];

    // Pure: reads only its argument. No disk, no network, no console.
    public static ModelSuggestion Suggest(MachineInfo info)
    {
        var vram = info.VramGb ?? 0;
        var index = Array.FindIndex(Rules, r => r.MinVramGb == 0 || vram >= r.MinVramGb);

        var facts = new List<string>();
        if (info.VramGb is { } known)
            facts.Add($"{known:0.#} GB of VRAM{(info.VramIsLowerBound ? " or more" : "")}");
        if (info.TotalRamGb is { } ram)
            facts.Add($"{ram:0.#} GB of RAM");

        // A lower-bound VRAM value (README section 5.1) may hide a much bigger card, or a value that
        // is not real at all. The decision: one class lower than the number says, and the reason
        // tells the user how to get a better suggestion.
        var lowered = false;
        if (info.VramIsLowerBound && index < Rules.Length - 1)
        {
            index++;
            lowered = true;
        }

        var rule = Rules[index];
        var reason = facts.Count == 0
            ? "The machine could not be read, so the smallest class is suggested."
            : $"Based on {string.Join(" and ", facts)}.";
        if (lowered || info.VramIsLowerBound)
            reason += " Windows may cap the VRAM value, so this is one class lower to be safe; type the real VRAM in the verify step for a better suggestion.";

        return new ModelSuggestion(rule.Label, rule.Kind, rule.Context, $"{reason} {EstimateWarning}", IsEstimate: true);
    }

    // A model the user already has fits the suggestion when its file is not larger than the class
    // allows. Embedding models are left out: they cannot answer questions.
    public static bool Fits(FoundModel model, ModelSuggestion suggestion)
    {
        if (model.SizeGb is not { } size || model.Name.Contains("embed", StringComparison.OrdinalIgnoreCase))
            return false;

        var max = Rules.First(r => r.Label == suggestion.HardwareClass).MaxModelGb;
        return size <= max;
    }

    // The rough file size of the suggested kind, for the free-space check in the install guide.
    public static double RoughSizeGb(ModelSuggestion suggestion) =>
        Rules.First(r => r.Label == suggestion.HardwareClass).MaxModelGb;
}
