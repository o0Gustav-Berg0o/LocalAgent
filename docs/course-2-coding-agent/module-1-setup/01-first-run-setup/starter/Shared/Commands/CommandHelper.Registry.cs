// Given code (Course 2, Lesson 1). Copy to Shared/Commands/CommandHelper.Registry.cs.
//
// The RAG course's CommandHelper is a static class, so this is the other half of it:
// 1. Add "partial" to its declaration:  public static partial class CommandHelper
// 2. In its HandleAsync switch, add a /help case and change the default branch:
//
//        case "/help":
//            PrintHelp();
//            break;
//        default:
//            if (!await TryRunRegisteredAsync(parsedInput.Command.TrimStart('/'), parsedInput.input, CancellationToken.None))
//                Console.WriteLine($"Unknown command: {parsedInput.Command}. Type /help for the list.");
//            break;
//
//    Use the names your ParsedCommand has; the RAG course's record has Command and input.
namespace LocalAgent.Shared.Commands;

public static partial class CommandHelper
{
    // Each new slash command is an ISlashCommand, registered once from Program.cs.
    private static readonly Dictionary<string, ISlashCommand> _commands = new(StringComparer.OrdinalIgnoreCase);

    // A duplicate name is a programming error, so it throws.
    public static void Register(ISlashCommand command) => _commands.Add(command.Name, command);

    // False when no registered command has this name (given without the slash).
    public static async Task<bool> TryRunRegisteredAsync(string name, string arguments, CancellationToken cancellationToken)
    {
        if (!_commands.TryGetValue(name, out var command)) return false;
        await command.RunAsync(arguments, cancellationToken);
        return true;
    }

    // The RAG course's commands, then every registered command with its description.
    private static void PrintHelp()
    {
        Console.WriteLine("/search /chunks /reindex /eval /search-bm25 /search-hybrid   (from the RAG course)");
        foreach (var command in _commands.Values.OrderBy(c => c.Name))
            Console.WriteLine($"/{command.Name,-14} {command.Description}");
    }
}
