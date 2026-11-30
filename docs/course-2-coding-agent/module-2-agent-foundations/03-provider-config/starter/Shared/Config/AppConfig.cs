// Given code (Course 2, Lesson 3, Exercise 4). Copy to Shared/Config/AppConfig.cs.
// If you wrote AppConfig in Lesson 1 (full track), keep one: this one has every field from
// Lesson 1, plus TimeoutSeconds and ServerContextSize from this lesson.
namespace LocalAgent.Shared.Config;

// The values in settings.json (Lesson 1, README section 3.5). Only non-secret values.
public record AppConfig(
    int Version,
    string Purpose,             // coding, writing, or mixed
    string Patience,            // fast, balanced, or thorough
    string MainFolder,          // the agent's own folder (Lesson 1, README section 3.8)
    double? RamGb,              // from the scan, or the user's correction
    double? VramGb,             // from the scan, or the user's correction
    string? LlamaServerPath,    // null: not installed, or not known
    string? ChatModelFile,      // the model file the chat server loads; null if not known
    string ChatEndpoint,
    string ChatModel,
    string EmbeddingEndpoint,
    string EmbeddingModel,
    int ContextSize,            // the tokens the app plans for
    int ServerContextSize,      // the tokens llama-server was started with (Exercise 6)
    int TimeoutSeconds,         // how long one model request may take
    bool SetupCompleted,
    string[] UserSetValues)     // config keys the user corrected in setup, for example "vramGb"
{
    // The file format this app writes. A file with a higher number comes from a newer app.
    public const int CurrentVersion = 1;

    // Used when the file is missing, and for every value the validator rejects.
    public static AppConfig Defaults => new(
        Version: CurrentVersion,
        Purpose: "coding",
        Patience: "balanced",
        MainFolder: AppSettings.MainFolder,
        RamGb: null,
        VramGb: null,
        LlamaServerPath: null,
        ChatModelFile: null,
        ChatEndpoint: "http://localhost:8080/v1",
        ChatModel: "qwen3-vl-4b",
        EmbeddingEndpoint: "http://localhost:8081/v1",
        EmbeddingModel: "qwen3-embedding-0.6b",
        ContextSize: 8192,
        ServerContextSize: 8192,
        TimeoutSeconds: 300,
        SetupCompleted: false,
        UserSetValues: []);
}
