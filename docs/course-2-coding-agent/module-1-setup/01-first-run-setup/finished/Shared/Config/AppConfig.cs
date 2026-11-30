// Finished code (Course 2, Lesson 1, Exercise 4): Shared/Config/AppConfig.cs.
// Lesson 3 gives a version with two more fields (TimeoutSeconds, ServerContextSize); it replaces this one.
namespace LocalAgent.Shared.Config;

public record AppConfig(
    int Version,
    string Purpose,             // coding, writing, or mixed
    string Patience,            // fast, balanced, or thorough
    string MainFolder,
    double? RamGb,              // from the scan, or the user's correction
    double? VramGb,             // from the scan, or the user's correction
    string? LlamaServerPath,    // the path the user confirmed in Exercise 2, Part F; null means not installed
    string? ChatModelFile,      // the model file the wizard uses; null until one is chosen or downloaded
    string ChatEndpoint,
    string ChatModel,
    string EmbeddingEndpoint,
    string EmbeddingModel,
    int ContextSize,
    bool SetupCompleted,
    string[] UserSetValues)     // config keys the user corrected in the verify step, for example "vramGb"
{
    // Defaults used when the file is missing or a value is invalid.
    public static AppConfig Defaults => new(
        Version: 1,
        Purpose: "coding",
        Patience: "balanced",
        // The default answer to the main-folder question, not a folder the user chose.
        // On a first run the scan gets null, never this value (README section 5.13).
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
        SetupCompleted: false,
        UserSetValues: []);
}
