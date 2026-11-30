// Finished code (Course 2, Lesson 1, Exercise 4): Shared/Config/ConfigStore.cs.
// Lesson 3 gives a fuller version (an atomic write, a separate validator, and fields missing from
// older files); it replaces this one.
using System.Text.Json;

namespace LocalAgent.Shared.Config;

public static class ConfigStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
    };

    // Next to the executable, not in the current directory (step 4).
    public static string FilePath => Path.Combine(AppContext.BaseDirectory, "settings.json");

    // Missing file: the defaults, no warning. A file that cannot be parsed: the defaults and
    // a warning, and the file stays on disk untouched. Unknown fields are ignored.
    public static (AppConfig Config, IReadOnlyList<string> Warnings) Load()
    {
        if (!File.Exists(FilePath))
            return (AppConfig.Defaults, []);

        try
        {
            var loaded = JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(FilePath), JsonOptions);
            if (loaded is null)
                return (AppConfig.Defaults, ["settings.json is empty; using the defaults."]);

            var (config, warnings) = Validate(loaded);
            return (config, warnings);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return (AppConfig.Defaults, [$"settings.json could not be read ({ex.Message}); using the defaults. The file was not changed."]);
        }
    }

    // Indented JSON with camelCase names, so the file matches README section 3.5.
    public static void Save(AppConfig config) =>
        File.WriteAllText(FilePath, JsonSerializer.Serialize(config, JsonOptions));

    // One rule per field (step 3). Returns the fixed config and the warnings.
    private static (AppConfig Config, List<string> Warnings) Validate(AppConfig config)
    {
        var d = AppConfig.Defaults;
        var warnings = new List<string>();

        if (config.Purpose is not ("coding" or "writing" or "mixed"))
        {
            warnings.Add($"purpose '{config.Purpose}' is not coding, writing, or mixed; using {d.Purpose}.");
            config = config with { Purpose = d.Purpose };
        }

        if (config.Patience is not ("fast" or "balanced" or "thorough"))
        {
            warnings.Add($"patience '{config.Patience}' is not fast, balanced, or thorough; using {d.Patience}.");
            config = config with { Patience = d.Patience };
        }

        if (string.IsNullOrWhiteSpace(config.MainFolder) || !Path.IsPathFullyQualified(config.MainFolder))
        {
            warnings.Add($"mainFolder '{config.MainFolder}' is not a full path; using {d.MainFolder}.");
            config = config with { MainFolder = d.MainFolder };
        }

        if (!IsHttp(config.ChatEndpoint))
        {
            warnings.Add($"chatEndpoint '{config.ChatEndpoint}' is not a valid URL; using the default.");
            config = config with { ChatEndpoint = d.ChatEndpoint };
        }

        if (!IsHttp(config.EmbeddingEndpoint))
        {
            warnings.Add($"embeddingEndpoint '{config.EmbeddingEndpoint}' is not a valid URL; using the default.");
            config = config with { EmbeddingEndpoint = d.EmbeddingEndpoint };
        }

        if (string.IsNullOrWhiteSpace(config.ChatModel) || config.ChatModel.Contains(' '))
        {
            warnings.Add($"chatModel '{config.ChatModel}' is empty or has spaces; using {d.ChatModel}.");
            config = config with { ChatModel = d.ChatModel };
        }

        if (string.IsNullOrWhiteSpace(config.EmbeddingModel) || config.EmbeddingModel.Contains(' '))
        {
            warnings.Add($"embeddingModel '{config.EmbeddingModel}' is empty or has spaces; using {d.EmbeddingModel}.");
            config = config with { EmbeddingModel = d.EmbeddingModel };
        }

        if (config.ContextSize is < 512 or > 1_048_576)
        {
            warnings.Add($"contextSize {config.ContextSize} is outside 512 to 1048576; using {d.ContextSize}.");
            config = config with { ContextSize = d.ContextSize };
        }

        if (config.RamGb is <= 0 or > 4096)
            config = config with { RamGb = null };
        if (config.VramGb is <= 0 or > 4096)
            config = config with { VramGb = null };
        if (config.UserSetValues is null)
            config = config with { UserSetValues = [] };

        return (config, warnings);
    }

    private static bool IsHttp(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}
