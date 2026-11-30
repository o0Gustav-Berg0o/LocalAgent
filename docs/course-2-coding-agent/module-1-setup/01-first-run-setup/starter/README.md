# Lesson 1: given code

Copy each file into the same folder in your app. The paths below are relative to the app's folder (`LocalAgent/`).

## Minimum (fast track)

| File | Goes to | What it is |
|---|---|---|
| [ISlashCommand.cs](Shared/Commands/ISlashCommand.cs) | `Shared/Commands/` | the interface every new slash command implements |
| [CommandHelper.Registry.cs](Shared/Commands/CommandHelper.Registry.cs) | `Shared/Commands/` | the registry, `/help`, and the hand-over from `CommandHelper`. Read its first comment: `CommandHelper` needs `partial` and two small changes |
| [AppSettings.Folders.cs](Shared/Config/AppSettings.Folders.cs) | `Shared/Config/` | the main folder. `AppSettings` needs `partial` |

Then paste this at the start of `Main` in `Program.cs`. It sets the working folder, the "project root" that Lesson 5 onwards works in:

```csharp
// The working folder: the first command-line argument, or the folder the app was started from.
var workingFolder = args.Length > 0 ? Path.GetFullPath(args[0]) : Environment.CurrentDirectory;
if (!Directory.Exists(workingFolder))
{
    Console.WriteLine($"Working folder not found: {workingFolder}");
    return;
}
Console.WriteLine($"Working folder: {workingFolder}");
Console.WriteLine($"Main folder:    {AppSettings.MainFolder}");
```

In Visual Studio, set the argument under the project's Debug properties, "Command line arguments". From a terminal: `dotnet run -- C:\path\to\a\project`.

## The machine scanner (optional on the fast track)

| File | Goes to | What it is |
|---|---|---|
| [MachineInfo.cs](Features/FirstRun/MachineInfo.cs) | `Features/FirstRun/` | the facts, and `FoundModel` |
| [MachineScanner.cs](Features/FirstRun/MachineScanner.cs) | `Features/FirstRun/` | the scan and its building blocks (Exercise 2, Part C). Needs `dotnet add package System.Management` |
| [ScanCommand.cs](Features/FirstRun/ScanCommand.cs) | `Features/FirstRun/` | `/scan`. Register it in `Program.cs`: `CommandHelper.Register(new ScanCommand());` |

**Checkpoint:** the app builds; `/help` lists the RAG commands and `/scan`; `/scan` prints one tick line per probe and the models it found.

**Observe** (read the given code, then answer):
- In `MachineScanner.FindLlamaServer`, which three places are checked, and in what order? Why does reading a running program's path not break the rule that the scan never runs a program?
- In `FindOllamaModels`, why is the digest checked before it becomes part of a path?
- In `CommandHelper.Register`, why does a duplicate name throw instead of replacing the old command?
