// Given code (Course 2, Lesson 1). Copy to Shared/Commands/ISlashCommand.cs.
namespace LocalAgent.Shared.Commands;

// Every new slash command in this course is a class that implements this, registered once
// with CommandHelper.Register in Program.cs (README section 3.10, rule 5).
public interface ISlashCommand
{
    string Name { get; }          // without the slash, for example "scan"
    string Description { get; }   // one line, shown in /help

    // arguments is the text after the name, or "".
    Task RunAsync(string arguments, CancellationToken cancellationToken);
}
