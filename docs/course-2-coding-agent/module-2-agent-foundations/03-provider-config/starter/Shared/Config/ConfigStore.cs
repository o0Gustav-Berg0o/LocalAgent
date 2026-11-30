// Given code (Course 2, Lesson 3, Exercise 4). Copy to Shared/Config/ConfigStore.cs.
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using LocalAgent.Shared.Files;

namespace LocalAgent.Shared.Config;

// Reads and writes settings.json. Every value it reads goes through ConfigValidator.
public static class ConfigStore
{
    // Next to the executable, not in the current directory (Lesson 1, Exercise 4, step 4).
    public static string FilePath => Path.Combine(AppContext.BaseDirectory, "settings.json");

    // camelCase names, indented, so the file matches Lesson 1's README section 3.5. Reading
    // ignores the case of names and skips unknown fields, so a file from a newer app still loads.
    // Lesson 4's settings store uses the same options.
    public static JsonSerializerOptions JsonOptions { get; } = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,   // "8192" with quotes is read as 8192
    };

    // Each field's name in the file, and its type, from AppConfig's constructor.
    private static readonly Dictionary<string, Type> FieldTypes =
        typeof(AppConfig).GetConstructors()[0].GetParameters()
            .ToDictionary(p => JsonNamingPolicy.CamelCase.ConvertName(p.Name!), p => p.ParameterType, StringComparer.OrdinalIgnoreCase);

    // Missing file: the defaults, and no warning. A file that cannot be read: the defaults and a
    // warning, and the file stays on disk untouched. A field missing from the file takes its
    // default without a warning, because an older file simply did not have it. A field that is
    // in the file but invalid gets its default from the validator, with a warning.
    public static (AppConfig Config, IReadOnlyList<string> Warnings) Load() => Load(FilePath);

    // The same, for a file you name. The test files in Exercise 5 use it.
    public static (AppConfig Config, IReadOnlyList<string> Warnings) Load(string path)
    {
        if (!File.Exists(path))
            return (AppConfig.Defaults, []);

        var name = Path.GetFileName(path);

        // 1. Read the file as JSON. A missing brace stops here, with the file's own line number.
        JsonObject fromFile;
        try
        {
            var documentOptions = new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip };
            if (JsonNode.Parse(File.ReadAllText(path), documentOptions: documentOptions) is not JsonObject parsed)
                return (AppConfig.Defaults, [$"{name} does not hold a JSON object. Using the defaults; the file was not changed."]);
            fromFile = parsed;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            return (AppConfig.Defaults, [$"{name} could not be read ({ex.Message}). Using the defaults; the file was not changed."]);
        }

        // 2. Start from the defaults, and lay the file's fields over them. Names are matched
        //    without case. A field this version does not know is skipped. A field whose value
        //    has the wrong type, such as "contextSize": "big", keeps its default, with a warning.
        var typeWarnings = new List<string>();
        var merged = JsonSerializer.SerializeToNode(AppConfig.Defaults, JsonOptions)!.AsObject();
        foreach (var (field, value) in fromFile)
        {
            if (!FieldTypes.TryGetValue(field, out var type))
                continue;   // unknown field, for example from a newer version

            try
            {
                value.Deserialize(type, JsonOptions);   // only to check the type
            }
            catch (JsonException)
            {
                typeWarnings.Add($"{field} '{value?.ToJsonString()}' has the wrong type; using the default.");
                continue;
            }

            var key = merged.Select(f => f.Key).First(k => string.Equals(k, field, StringComparison.OrdinalIgnoreCase));
            merged[key] = value?.DeepClone();
        }

        // A missing serverContextSize means "the same as contextSize" (Exercise 6), not the
        // default number. 0 tells the validator so.
        if (!fromFile.Any(f => string.Equals(f.Key, "serverContextSize", StringComparison.OrdinalIgnoreCase)))
            merged["serverContextSize"] = 0;

        // 3. Turn the merged object into an AppConfig, and check every value.
        var loaded = merged.Deserialize<AppConfig>(JsonOptions)!;
        var (config, ruleWarnings) = ConfigValidator.Validate(loaded);
        return (config, [.. typeWarnings, .. ruleWarnings]);
    }

    // Writes indented JSON through AtomicFile, so a crash in the middle leaves the old file whole.
    public static void Save(AppConfig config) => Save(config, FilePath);

    public static void Save(AppConfig config, string path)
    {
        var json = JsonSerializer.Serialize(config, JsonOptions);
        AtomicFile.Write(path, Encoding.UTF8.GetBytes(json + Environment.NewLine));
    }
}
