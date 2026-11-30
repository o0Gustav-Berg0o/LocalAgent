// Finished code (Course 2, Lesson 3, Exercise 6): Shared/Config/ConfigValidator.cs.
// The given validator, with the context-size rule from Exercise 6 at its marked place.
namespace LocalAgent.Shared.Config;

public static class ConfigValidator
{
    private static readonly string[] Purposes = ["coding", "writing", "mixed"];
    private static readonly string[] Patiences = ["fast", "balanced", "thorough"];

    // One rule per field, in the order of the record. Each rule accepts the value, or puts the
    // default in its place and adds a warning that names the field, the rejected value, and the
    // value used instead. It never throws, and never writes the file: the corrected config is
    // used in memory only, until the user saves.
    public static (AppConfig Config, IReadOnlyList<string> Warnings) Validate(AppConfig config)
    {
        var d = AppConfig.Defaults;
        var warnings = new List<string>();

        // A field missing from the file never gets here: ConfigStore gives it its default first.
        // So null here means the file said null.
        void Reject(string field, object? rejected, object? used) =>
            warnings.Add($"{field} '{rejected ?? "null"}' is not valid; using {used ?? "none"}.");

        // version: missing (0) means a file from before versions existed. A higher number means a
        // newer app wrote it; its unknown fields were already skipped when the file was read.
        if (config.Version <= 0)
            config = config with { Version = AppConfig.CurrentVersion };
        else if (config.Version > AppConfig.CurrentVersion)
            warnings.Add($"version {config.Version} is newer than this app (version {AppConfig.CurrentVersion}); fields it does not know are ignored.");

        if (!Purposes.Contains(config.Purpose))
        {
            Reject("purpose", config.Purpose, d.Purpose);
            config = config with { Purpose = d.Purpose };
        }

        if (!Patiences.Contains(config.Patience))
        {
            Reject("patience", config.Patience, d.Patience);
            config = config with { Patience = d.Patience };
        }

        if (!IsFullPath(config.MainFolder))
        {
            Reject("mainFolder", config.MainFolder, d.MainFolder);
            config = config with { MainFolder = d.MainFolder };
        }

        if (!IsMemoryGb(config.RamGb))
        {
            Reject("ramGb", config.RamGb, "unknown");
            config = config with { RamGb = null };
        }

        if (!IsMemoryGb(config.VramGb))
        {
            Reject("vramGb", config.VramGb, "unknown");
            config = config with { VramGb = null };
        }

        // Optional paths: null means "not known". Any other value must be a full path.
        if (config.LlamaServerPath is not null && !IsFullPath(config.LlamaServerPath))
        {
            Reject("llamaServerPath", config.LlamaServerPath, "none");
            config = config with { LlamaServerPath = null };
        }

        if (config.ChatModelFile is not null && !IsFullPath(config.ChatModelFile))
        {
            Reject("chatModelFile", config.ChatModelFile, "none");
            config = config with { ChatModelFile = null };
        }

        if (!IsHttpAddress(config.ChatEndpoint))
        {
            Reject("chatEndpoint", config.ChatEndpoint, d.ChatEndpoint);
            config = config with { ChatEndpoint = d.ChatEndpoint };
        }

        if (!IsModelName(config.ChatModel))
        {
            Reject("chatModel", config.ChatModel, d.ChatModel);
            config = config with { ChatModel = d.ChatModel };
        }

        if (!IsHttpAddress(config.EmbeddingEndpoint))
        {
            Reject("embeddingEndpoint", config.EmbeddingEndpoint, d.EmbeddingEndpoint);
            config = config with { EmbeddingEndpoint = d.EmbeddingEndpoint };
        }

        if (!IsModelName(config.EmbeddingModel))
        {
            Reject("embeddingModel", config.EmbeddingModel, d.EmbeddingModel);
            config = config with { EmbeddingModel = d.EmbeddingModel };
        }

        if (!IsTokenCount(config.ContextSize))
        {
            Reject("contextSize", config.ContextSize, d.ContextSize);
            config = config with { ContextSize = d.ContextSize };
        }

        // serverContextSize: missing (0) means "the same as contextSize" (Exercise 6, step 1).
        if (config.ServerContextSize == 0)
        {
            config = config with { ServerContextSize = config.ContextSize };
        }
        else if (!IsTokenCount(config.ServerContextSize))
        {
            Reject("serverContextSize", config.ServerContextSize, config.ContextSize);
            config = config with { ServerContextSize = config.ContextSize };
        }

        if (config.TimeoutSeconds is < 10 or > 3600)
        {
            Reject("timeoutSeconds", config.TimeoutSeconds, d.TimeoutSeconds);
            config = config with { TimeoutSeconds = d.TimeoutSeconds };
        }

        if (config.UserSetValues is null)
            config = config with { UserSetValues = [] };

        // ---- Exercise 6: the context-size rule. ----
        // The app plans for more tokens than the server accepts. The server cuts or refuses what does
        // not fit, so the user would see failures far into a long session, with no clear reason.
        // Both values stay as they are: only the user knows which one is wrong.
        if (config.ContextSize > config.ServerContextSize)
        {
            warnings.Add($"contextSize {config.ContextSize} is larger than serverContextSize {config.ServerContextSize}: " +
                $"the app plans for more tokens than llama-server accepts. Start llama-server with -c {config.ContextSize}, " +
                $"or set contextSize to {config.ServerContextSize}.");
        }

        return (config, warnings);
    }

    // An absolute http or https address, for example http://localhost:8080/v1.
    private static bool IsHttpAddress(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    // A model name as the server knows it: not empty, no spaces.
    private static bool IsModelName(string? value) =>
        !string.IsNullOrWhiteSpace(value) && !value.Contains(' ');

    // A full path such as C:\Users\you\LocalAgent, not a relative one.
    private static bool IsFullPath(string? value) =>
        !string.IsNullOrWhiteSpace(value) && Path.IsPathFullyQualified(value);

    // null means unknown, which is allowed. A known amount is between 0.5 and 4096 GB.
    private static bool IsMemoryGb(double? value) =>
        value is null || value is >= 0.5 and <= 4096;

    // A context size llama-server accepts in practice.
    private static bool IsTokenCount(int value) => value is >= 512 and <= 1_048_576;
}
