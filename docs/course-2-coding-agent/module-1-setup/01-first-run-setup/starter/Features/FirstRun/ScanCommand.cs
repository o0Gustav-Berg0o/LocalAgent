// Given code (Course 2, Lesson 1). Copy to Features/FirstRun/ScanCommand.cs, and register it in
// Program.cs:  CommandHelper.Register(new ScanCommand());
using System.Globalization;
using LocalAgent.Shared.Commands;
using LocalAgent.Shared.Config;

namespace LocalAgent.Features.FirstRun;

// /scan: runs the machine scan when the user asks for it, and prints what it found.
public sealed class ScanCommand : ISlashCommand
{
    public string Name => "scan";
    public string Description => "Scan the machine and show what it found.";

    public Task RunAsync(string arguments, CancellationToken cancellationToken)
    {
        // The main folder is a fixed default on the fast track (AppSettings.Folders.cs).
        var info = MachineScanner.Scan(AppSettings.MainFolder, Console.WriteLine);

        Console.WriteLine();
        Console.WriteLine("Models found:");
        if (info.ModelFiles.Count == 0)
            Console.WriteLine("  none");

        foreach (var model in info.ModelFiles)
        {
            var size = model.SizeGb is { } gb ? string.Create(CultureInfo.InvariantCulture, $"{gb:F1} GB") : "size unknown";
            Console.WriteLine($"  {model.Name,-40} {size,10}  {model.Source}");
        }

        return Task.CompletedTask;
    }
}
