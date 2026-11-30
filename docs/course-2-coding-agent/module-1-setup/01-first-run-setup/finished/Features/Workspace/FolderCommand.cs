// Finished code (Course 2, Lesson 1, Exercise 7 step 7): Features/Workspace/FolderCommand.cs.
using LocalAgent.Shared.Commands;

namespace LocalAgent.Features.Workspace;

public sealed class FolderCommand(string mainFolder, Action<string> startSessionIn) : ISlashCommand
{
    public string Name => "folder";
    public string Description => "Choose another working folder. Starts a new session there.";

    // The same question as at start-up. A session belongs to one folder (Module 4, Lesson 13), so a
    // new folder means a new session; the caller decides what that means today.
    public Task RunAsync(string arguments, CancellationToken cancellationToken)
    {
        var folder = WorkingFolderPrompt.Choose(mainFolder, Console.In, Console.Out);
        if (folder is not null)
            startSessionIn(folder);
        return Task.CompletedTask;
    }
}
