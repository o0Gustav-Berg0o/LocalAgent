// Finished code (Course 2, Lesson 3, Exercise 1): Shared/Providers/IChatProvider.cs.
using Microsoft.Extensions.AI;

namespace LocalAgent.Shared.Providers;

// The only thing the loop knows about a model server. It names what the loop needs, not what the
// server does: a server-specific option belongs in a provider's constructor, not here.
public interface IChatProvider
{
    // Streams the model's answer as updates. The history and tools come from the loop.
    IAsyncEnumerable<ChatResponseUpdate> StreamAsync(
        IEnumerable<ChatMessage> history,
        IList<AITool> tools,
        CancellationToken cancellationToken);
}
