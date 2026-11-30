// Finished code (Course 2, Lesson 3): Program.cs after all exercises.
// Lesson 2's Program.cs, with the values from settings.json and a provider instead of a client.
// On Lesson 1's full track, keep your setup wizard and working-folder question after the config
// load; this file follows the minimum track.
// For when you are stuck. Try the exercise first; then compare.
using LocalAgent.Agent;
using LocalAgent.Core.Helpers;
using LocalAgent.Features.FirstRun;
using LocalAgent.Features.Notes;
using LocalAgent.Features.Utility;
using LocalAgent.Rag;
using LocalAgent.Shared.Commands;
using LocalAgent.Shared.Config;
using LocalAgent.Shared.Providers;
using Microsoft.Extensions.AI;
using OpenAI;
using System.ClientModel;

internal class Program
{
    private static async Task Main(string[] args)
    {
        // Exercise 4: the config first, before anything uses a value from it.
        var (config, warnings) = ConfigStore.Load();
        foreach (var warning in warnings)
            Console.WriteLine($"[config] {warning}");
        if (!File.Exists(ConfigStore.FilePath))
            ConfigStore.Save(config);   // a file to edit; the defaults, written once

        // Exercise 6: both values on one line, so a mismatch is visible at every start.
        Console.WriteLine($"context: app {config.ContextSize}, server {config.ServerContextSize}");

        // Exercise 2: --fake runs the loop with no server at all.
        var useFake = args.Contains("--fake");

        // Lesson 1, minimum: the working folder is the first argument that is not an option.
        var folderArgument = args.FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal));
        var workingFolder = folderArgument is not null ? Path.GetFullPath(folderArgument) : Environment.CurrentDirectory;
        if (!Directory.Exists(workingFolder))
        {
            Console.WriteLine($"Working folder not found: {workingFolder}");
            return;
        }
        Console.WriteLine($"Working folder: {workingFolder}");
        Console.WriteLine($"Main folder:    {AppSettings.MainFolder}");

        CommandHelper.Register(new ScanCommand());

        // Exercise 4: the embedding endpoint and model come from the config.
        var embeddingGenerator = new OpenAIClient(
                new ApiKeyCredential("not-needed"),
                new OpenAIClientOptions { Endpoint = new Uri(config.EmbeddingEndpoint) })
            .GetEmbeddingClient(config.EmbeddingModel)
            .AsIEmbeddingGenerator();

        // With --fake there is no notes index, because building it needs the embedding server.
        var store = useFake
            ? new VectorStore()
            : await SearchFactory.BuildStoreAsync(AppSettings.NotesFolder, embeddingGenerator);
        var context = new CommandContext { Store = store, Embeddings = embeddingGenerator, NotesFolder = AppSettings.NotesFolder };
        var noteTool = new NoteTool(() => context.Store, context.Embeddings);

        // Exercises 1 and 2: the loop gets a provider. Only the provider knows the client library.
        IChatProvider provider = useFake
            ? new FakeProvider()
            : new LocalLlamaProvider(config.ChatEndpoint, config.ChatModel, TimeSpan.FromSeconds(config.TimeoutSeconds));

        AIFunction[] tools =
        [
            AIFunctionFactory.Create(UtilityTools.GetDateTime),
            AIFunctionFactory.Create(UtilityTools.Calculate),
            AIFunctionFactory.Create(noteTool.SearchNotes),
            AIFunctionFactory.Create(noteTool.ProposeCreateNote),
        ];

        var loop = new AgentLoop(provider, tools);

        Console.WriteLine(useFake ? "Fake provider: no server is used." : $"Indexed {store.All.Count} notes");
        var username = Environment.UserName;
        while (true)
        {
            Console.ForegroundColor = ConsoleColor.DarkMagenta;
            Console.Write($"{username}> ");
            Console.ForegroundColor = ConsoleColor.Gray;

            var input = Console.ReadLine();
            if (input is null)
                break;
            if (string.IsNullOrWhiteSpace(input))
                continue;

            var wasCommand = false;
            try
            {
                wasCommand = await CommandHelper.HandleAsync(input, context);
                if (!wasCommand)
                    await loop.AskAsync(input);   // prints the answer while it streams
            }
            catch (Exception ex)
            {
                // The loop handles a failing model server itself (ProviderException). This is for
                // anything else, such as a failing slash command.
                Console.WriteLine();
                Console.WriteLine($"Error: {ex.Message}");
            }

            if (!wasCommand && noteTool.PendingNote is { } pending)
            {
                Console.WriteLine($"\n--- Confirm note creation ---\nTitle: {pending.Title}\n\n{pending.Content}\n-------------");
                Console.Write("Create this note? (yes/no) > ");
                var confirm = Console.ReadLine();
                noteTool.PendingNote = null;   // cleared either way, so a stale note cannot leak into a later turn

                try
                {
                    if (confirm?.Trim().ToLowerInvariant() == "yes")
                    {
                        var safeName = Path.GetFileName(pending.Title);
                        if (string.IsNullOrWhiteSpace(safeName) || safeName != pending.Title)
                        {
                            Console.WriteLine("Declined: the title must be a plain file name.");
                        }
                        else
                        {
                            var path = Path.Combine(AppSettings.NotesFolder, $"{safeName}.md");
                            await File.WriteAllTextAsync(path, pending.Content);
                            Console.WriteLine($"Created {path}. Run /reindex to make it searchable.");
                        }
                    }
                    else
                    {
                        Console.WriteLine("Declined: nothing was written.");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error: {ex.Message}");
                }
            }
        }
    }
}
