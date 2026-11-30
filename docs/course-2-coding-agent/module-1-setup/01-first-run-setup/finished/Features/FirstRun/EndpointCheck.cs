// Finished code (Course 2, Lesson 1, Exercise 8): Features/FirstRun/EndpointCheck.cs.
// Logic, no Console: FormatTable returns text for the caller to print.
using System.Net;
using System.Net.Sockets;
using System.Text;
using LocalAgent.Shared.Config;

namespace LocalAgent.Features.FirstRun;

public record EndpointResult(string Name, string Address, bool Ok, string Reason, string? Fix);

public static class EndpointCheck
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    // GET {endpoint}/models with a 5-second timeout. llama-server answers this path, because it
    // speaks the OpenAI protocol. Never throws: each failure becomes a result with a fix.
    public static async Task<EndpointResult> CheckAsync(HttpClient http, string name, string endpoint)
    {
        var address = endpoint.TrimEnd('/') + "/models";
        using var timeout = new CancellationTokenSource(Timeout);
        try
        {
            using var response = await http.GetAsync(address, timeout.Token);
            if (response.IsSuccessStatusCode)
                return new EndpointResult(name, endpoint, true, "OK", null);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return new EndpointResult(name, endpoint, false, "not found (404)",
                    "The path is wrong. Check the endpoint in settings.json; it usually ends in /v1.");
            return new EndpointResult(name, endpoint, false, $"answered {(int)response.StatusCode} {response.ReasonPhrase}",
                "Check the llama-server window for its log.");
        }
        catch (HttpRequestException ex) when (ex.InnerException is SocketException { SocketErrorCode: SocketError.ConnectionRefused })
        {
            return new EndpointResult(name, endpoint, false, "not reachable (connection refused)",
                "Is llama-server running? Start it, or check the port in settings.json.");
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested)
        {
            return new EndpointResult(name, endpoint, false, "no answer within 5 seconds",
                "The server may still be starting, or the model is too big for this machine. Try again in a minute.");
        }
        catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or UriFormatException)
        {
            return new EndpointResult(name, endpoint, false, ex.Message, "Check the endpoint in settings.json.");
        }
    }

    // Checks the chat and embedding endpoints from the config, one result each, at the same time.
    public static async Task<IReadOnlyList<EndpointResult>> CheckAllAsync(HttpClient http, AppConfig config) =>
        await Task.WhenAll(
            CheckAsync(http, "chat", config.ChatEndpoint),
            CheckAsync(http, "embedding", config.EmbeddingEndpoint));

    // The table from Exercise 8 step 3, with the fix on its own line under a failed row.
    public static string FormatTable(IReadOnlyList<EndpointResult> results)
    {
        var text = new StringBuilder();
        text.AppendLine($"{"Endpoint",-17} {"Address",-29} Result");
        foreach (var result in results)
        {
            text.AppendLine($"{result.Name,-17} {result.Address,-29} {result.Reason}");
            if (result.Fix is not null)
                text.AppendLine($"{"",-17} {"",-29} {result.Fix}");
        }
        return text.ToString();
    }
}
