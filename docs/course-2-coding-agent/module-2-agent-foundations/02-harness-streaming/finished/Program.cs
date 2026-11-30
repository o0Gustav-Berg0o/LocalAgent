// Finished code (Course 2, Lesson 2): Program.cs after all exercises.
// It is the RAG course's Program.cs, plus Lesson 1's minimum, with Lesson 2's changes marked.
// On Lesson 1's full track, keep your setup, working-folder question, and commands at the start;
// the Lesson 2 change is in the question loop only.
// For when you are stuck. Try the exercise first; then compare.
using LocalAgent.Agent;
using LocalAgent.Core.Helpers;
using LocalAgent.Features.FirstRun;
using LocalAgent.Features.Notes;
using LocalAgent.Features.Utility;
using LocalAgent.Helpers;
using LocalAgent.Shared.Commands;
using LocalAgent.Shared.Config;
using Microsoft.Extensions.AI;
using OpenAI;
using System.ClientModel;

internal class Program
{
    private static async Task Main(string[] args)
    {
        // Lesson 1, minimum: the working folder, and the main folder.
        var workingFolder = args.Length > 0 ? Path.GetFullPath(args[0]) : Environment.CurrentDirectory;
        if (!Directory.Exists(workingFolder))
        {
            Console.WriteLine($"Working folder not found: {workingFolder}");
            return;
        }
        Console.WriteLine($"Working folder: {workingFolder}");
        Console.WriteLine($"Main folder:    {AppSettings.MainFolder}");

        CommandHelper.Register(new ScanCommand());

        string embeddingModel = "qwen3-embedding-0.6b";
        string chatModel = "qwen3-vl-4b";

        var embeddingGenerator = new OpenAIClient(
                new ApiKeyCredential("not-needed"),
                new OpenAIClientOptions { Endpoint = new Uri("http://localhost:8081/v1") })
            .GetEmbeddingClient(embeddingModel)
            .AsIEmbeddingGenerator();

        var store = await SearchFactory.BuildStoreAsync(AppSettings.NotesFolder, embeddingGenerator);
        var context = new CommandContext { Store = store, Embeddings = embeddingGenerator, NotesFolder = AppSettings.NotesFolder };
        var noteTool = new NoteTool(() => context.Store, context.Embeddings);

        var username = Environment.UserName;
        var chatClient = new OpenAIClient(
                new ApiKeyCredential("not-needed-for-local-llama-server"),
                new OpenAIClientOptions { Endpoint = new Uri("http://localhost:8080/v1"), NetworkTimeout = TimeSpan.FromMinutes(5) })
            .GetChatClient(chatModel)
            .AsIChatClient();

        AIFunction[] tools =
        [
            AIFunctionFactory.Create(UtilityTools.GetDateTime),
            AIFunctionFactory.Create(UtilityTools.Calculate),
            AIFunctionFactory.Create(noteTool.SearchNotes),
            AIFunctionFactory.Create(noteTool.ProposeCreateNote),
        ];

        var loop = new AgentLoop(chatClient, tools);

        Console.WriteLine($"Indexed {store.All.Count} notes");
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
                {
                    // Lesson 2: the loop prints the answer while it streams, with the "Agent>"
                    // prefix, so it is not printed again here.
                    await loop.AskAsync(input);
                }
            }
            catch (Exception ex)
            {
                // Lesson 2, Exercise 9: a server that stops mid-stream gives a short message, and the
                // app keeps running. The loop has not stored a partial answer.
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
