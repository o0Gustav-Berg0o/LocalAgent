// Given code (Course 2, Lesson 1, Exercise 2 Part B). Copy to Features/FirstRun/MachineInfo.cs.
namespace LocalAgent.Features.FirstRun;

// Facts about the machine. Every field can be unknown, so most are nullable.
// "Unknown" is a valid answer and must not stop the wizard.
public record MachineInfo(
    string? OsName,                              // for example "Microsoft Windows 10.0.26100"
    string? CpuName,                             // from the registry
    int? CpuCores,                               // logical processors
    double? TotalRamGb,                          // null if the query failed
    string? GpuName,                             // null if no GPU was found
    double? VramGb,                              // null if unknown; may be a lower bound
    bool VramIsLowerBound,                       // true when the value may be capped (README section 5.1)
    IReadOnlyDictionary<string, double> FreeDiskGbByDrive, // drive root ("C:\") -> free GB, every ready fixed drive
    bool HasNvidiaSmi,                           // true if nvidia-smi ran successfully
    string? LlamaServerPath,                     // null if not on PATH, not running, and not in the main folder
    IReadOnlyList<int> PortsInUse,               // TCP ports with a listener
    IReadOnlyList<FoundModel> ModelFiles,        // models in the known model folders, Ollama's included
    string? OllamaFolder,                        // Ollama's model folder if it exists, even with no models in it
    IReadOnlyDictionary<string, string> Sources  // fact name -> where it was read, shown in the verify step
);

// One model file. Name is what the user sees: the file name, or Ollama's name ("qwen3:4b"),
// because an Ollama file is called sha256-... (README section 5.14). Path is the file itself,
// the one llama-server -m gets. Source is "this agent", "llama.cpp", "LM Studio", "Ollama",
// or "you" for a file the user typed. SizeGb is the real file's size, or null if it could not be read.
public record FoundModel(string Name, string Path, double? SizeGb, string Source);
