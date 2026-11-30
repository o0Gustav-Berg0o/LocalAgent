// Finished code (Course 2, Lesson 3, Exercises 1 and 7): Shared/Providers/LocalLlamaProvider.cs.
using System.ClientModel;
using System.ClientModel.Primitives;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using OpenAI;

namespace LocalAgent.Shared.Providers;

// The only class that knows the server client library. llama-server speaks the OpenAI protocol,
// so the OpenAI client is used, pointed at the local endpoint.
public sealed class LocalLlamaProvider : IChatProvider
{
    private readonly IChatClient _client;
    private readonly string _endpoint;

    public LocalLlamaProvider(string endpoint, string model, TimeSpan timeout)
    {
        _endpoint = endpoint;

        var options = new OpenAIClientOptions
        {
            Endpoint = new Uri(endpoint),
            NetworkTimeout = timeout,
            // The client tries a failed request three more times by default. A local server that is
            // down stays down, so the user would wait for four failures. One is enough.
            RetryPolicy = new ClientRetryPolicy(maxRetries: 0),
        };

        // llama-server needs no key, but the client requires one.
        _client = new OpenAIClient(new ApiKeyCredential("not-needed-for-local-llama-server"), options)
            .GetChatClient(model)
            .AsIChatClient();
    }

    // Puts the tools in ChatOptions and passes the client's updates on. A failure becomes a
    // ProviderException with a message the user can act on (Exercise 7).
    public async IAsyncEnumerable<ChatResponseUpdate> StreamAsync(
        IEnumerable<ChatMessage> history,
        IList<AITool> tools,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var options = new ChatOptions { Tools = tools };
        await using var updates = _client.GetStreamingResponseAsync(history, options, cancellationToken)
            .GetAsyncEnumerator(cancellationToken);

        while (true)
        {
            // C# does not allow yield return inside a try that has a catch. So the next update is
            // fetched inside the try, and returned after it.
            bool hasNext;
            try
            {
                hasNext = await updates.MoveNextAsync();
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && cancellationToken.IsCancellationRequested))
            {
                // Everything except the user's own cancel (Esc): that one goes through unchanged.
                // A timeout also arrives as an OperationCanceledException, but the token is not
                // cancelled then, so it is described here.
                throw ProviderErrors.Describe(ex, _endpoint);
            }

            if (!hasNext)
                yield break;

            yield return updates.Current;
        }
    }
}
