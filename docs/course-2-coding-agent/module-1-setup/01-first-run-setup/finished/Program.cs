// Finished code (Course 2, Lesson 1, full track): Program.cs after all exercises.
// The RAG course's Program.cs, with setup, the working folder, and the slash commands at the start.
// For when you are stuck. Try the exercise first; then compare.
using LocalAgent.Agent;
using LocalAgent.Core.Helpers;
using LocalAgent.Features.FirstRun;
using LocalAgent.Features.Notes;
using LocalAgent.Features.Utility;
using LocalAgent.Features.Workspace;
using LocalAgent.Shared.Commands;
using LocalAgent.Shared.Config;
using Microsoft.Extensions.AI;
using OpenAI;
using System.ClientModel;

internal class Program
{
    private static async Task Main(string[] args)
    {
        // Exercise 7 step 1: the config first, before any client is created.
        var (config, warnings) = ConfigStore.Load();
        foreach (var warning in warnings)
            Console.WriteLine($"[config] {warning}");

        using var http = new HttpClient();
        if (!config.SetupCompleted)
        {
            var result = await SetupWizard.RunAsync(config);
            if (result is null)
            {
                Console.WriteLine("Setup cancelled. Nothing was saved.");
                return;
            }

            config = result.Config;
            ConfigStore.Save(config);
            ScanStore.Save(result.Scan);   // the earlier scan for the next setup

            // Exercise 8: a setup that never tests the endpoints has not finished.
            Console.WriteLine(EndpointCheck.FormatTable(await EndpointCheck.CheckAllAsync(http, config)));
        }

        // Exercise 7 step 6: the working folder, at every start. Never stored in settings.json.
        var workingFolder = WorkingFolderPrompt.Choose(config.MainFolder, Console.In, Console.Out);
        if (workingFolder is null)
            return;   // the user cancelled at the folder question
        Console.WriteLine($"Working folder: {workingFolder}");

        // Exercise 7 step 7: the slash commands this lesson adds.
        CommandHelper.Register(new ScanCommand());
        CommandHelper.Register(new SetupCommand(() => config, result =>
        {
            config = result.Config;
            ConfigStore.Save(config);
            ScanStore.Save(result.Scan);
        }));
        CommandHelper.Register(new FolderCommand(config.MainFolder, folder =>
        {
            // Lesson 13 starts a new session here. Until then, the folder changes for the next question.
            workingFolder = folder;
            Console.WriteLine($"Working folder: {folder}");
        }));

        // Exercise 7 step 2: the endpoints and model names come from the config.
        var embeddingGenerator = new OpenAIClient(
                new ApiKeyCredential("not-needed"),
                new OpenAIClientOptions { Endpoint = new Uri(config.EmbeddingEndpoint) })
            .GetEmbeddingClient(config.EmbeddingModel)
            .AsIEmbeddingGenerator();

        var store = await SearchFactory.BuildStoreAsync(AppSettings.NotesFolder, embeddingGenerator);
        var context = new CommandContext { Store = store, Embeddings = embeddingGenerator, NotesFolder = AppSettings.NotesFolder };
        var noteTool = new NoteTool(() => context.Store, context.Embeddings);

        var chatClient = new OpenAIClient(
                new ApiKeyCredential("not-needed-for-local-llama-server"),
                new OpenAIClientOptions { Endpoint = new Uri(config.ChatEndpoint), NetworkTimeout = TimeSpan.FromMinutes(5) })
            .GetChatClient(config.ChatModel)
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
            var answer = "";
            try
            {
                wasCommand = await CommandHelper.HandleAsync(input, context);
                if (!wasCommand)
                    answer = await loop.AskAsync(input);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }

            if (wasCommand)
                continue;

            if (noteTool.PendingNote is { } pending)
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

            Console.ForegroundColor = ConsoleColor.DarkGreen;
            Console.Write("Agent> ");
            Console.ForegroundColor = ConsoleColor.Gray;
            Console.WriteLine(answer);
        }
    }
}
