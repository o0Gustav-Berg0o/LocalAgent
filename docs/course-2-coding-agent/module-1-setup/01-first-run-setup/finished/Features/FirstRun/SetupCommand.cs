// Finished code (Course 2, Lesson 1, Exercise 7 step 7): Features/FirstRun/SetupCommand.cs.
using LocalAgent.Shared.Commands;
using LocalAgent.Shared.Config;

namespace LocalAgent.Features.FirstRun;

public sealed class SetupCommand(Func<AppConfig> currentConfig, Action<SetupResult> save) : ISlashCommand
{
    public string Name => "setup";
    public string Description => "Scan the machine again, and review the setup answers.";

    // The wizard with the current config, so every question shows the saved value. save is called
    // only when the wizard completes: a cancel leaves both files as they were (step 5).
    public async Task RunAsync(string arguments, CancellationToken cancellationToken)
    {
        var result = await SetupWizard.RunAsync(currentConfig(), Console.In, Console.Out, cancellationToken);
        if (result is null)
        {
            Console.WriteLine("Setup cancelled. Nothing was saved.");
            return;
        }

        save(result);
        Console.WriteLine("Setup saved.");
    }
}
